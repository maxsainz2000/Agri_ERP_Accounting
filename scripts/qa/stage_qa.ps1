param(
    [switch]$Build,
    [ValidateSet('clean', 'inv_ready', 'pos_ready_nonvat', 'pos_ready_vat', 'acc_ready')]
    [string]$Fixture = 'clean',
    [switch]$SkipPasswordRotation,
    [switch]$SkipProvision,
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [string]$ClientExe = ''
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

# Hardcoded fail-closed target database (never accepts vista_central)
$Database = 'vista_test'

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$stageRoot = Join-Path $repoRoot 'artifacts\qa-stage'

# 1. Resolve MariaDB/MySQL CLI client
$resolvedExe = $null
if (-not [string]::IsNullOrWhiteSpace($ClientExe)) {
    if (-not (Test-Path $ClientExe)) {
        Write-Error "Specified -ClientExe does not exist: $ClientExe"
        exit 1
    }
    $resolvedExe = $ClientExe
} else {
    foreach ($candidate in @('mariadb', 'mysql')) {
        $cmd = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            $resolvedExe = $cmd.Source
            break
        }
    }
    if ($null -eq $resolvedExe) {
        $xamppDefault = 'C:\xampp\mysql\bin\mysql.exe'
        if (Test-Path $xamppDefault) {
            $resolvedExe = $xamppDefault
        }
    }
}
if ([string]::IsNullOrWhiteSpace($resolvedExe)) {
    Write-Error "No MariaDB/MySQL CLI client found (checked mariadb, mysql, C:\xampp\mysql\bin\mysql.exe)."
    exit 1
}

function Invoke-VistaTestSql([string]$SqlText) {
    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add("--host=$DbHost")
    $argList.Add("--port=$Port")
    $argList.Add("--user=$AdminUser")
    $argList.Add("--default-character-set=utf8mb4")
    $argList.Add("--batch")
    $argList.Add("--raw")
    if (-not [string]::IsNullOrEmpty($AdminPwd)) {
        $argList.Add("--password=$AdminPwd")
    }
    $argList.Add("--database=$Database")

    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $resolvedExe
    $psi.Arguments = (($argList | ForEach-Object {
        if ($_ -match '[\s"]') { '"' + $_.Replace('"', '\"') + '"' } else { $_ }
    }) -join ' ')
    $psi.UseShellExecute = $false
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = $utf8NoBom
    $psi.StandardErrorEncoding = $utf8NoBom
    $psi.CreateNoWindow = $true

    $proc = [System.Diagnostics.Process]::new()
    $proc.StartInfo = $psi
    [void]$proc.Start()

    $writer = [System.IO.StreamWriter]::new($proc.StandardInput.BaseStream, $utf8NoBom)
    $writer.Write($SqlText)
    $writer.Flush()
    $writer.Close()

    $stdout = $proc.StandardOutput.ReadToEnd()
    $stderr = $proc.StandardError.ReadToEnd()
    $proc.WaitForExit()

    if ($proc.ExitCode -ne 0) {
        Write-Error "MariaDB exited with code $($proc.ExitCode): $stderr"
        exit 1
    }
    return $stdout
}

# 2. Terminate any lingering processes launched from artifacts\qa-stage\
$stagePrefix = ($stageRoot.TrimEnd('\') + '\').ToLowerInvariant()
$runningProcs = @(Get-CimInstance -ClassName Win32_Process | Where-Object {
    -not [string]::IsNullOrWhiteSpace($_.ExecutablePath) -and
    $_.ExecutablePath.ToLowerInvariant().StartsWith($stagePrefix)
})
foreach ($rp in $runningProcs) {
    Write-Output "Terminating lingering staged process PID=$($rp.ProcessId) ($($rp.Name))..."
    Stop-Process -Id $rp.ProcessId -Force -ErrorAction SilentlyContinue
}
if ($runningProcs.Count -gt 0) {
    Start-Sleep -Milliseconds 300
}

# 3. Log host RAM and DPI scaling telemetry
$osInfo = Get-CimInstance -ClassName Win32_OperatingSystem
$freeRamMb = [int][math]::Round($osInfo.FreePhysicalMemory / 1024.0)
$totalRamMb = [int][math]::Round($osInfo.TotalVisibleMemorySize / 1024.0)

$appliedDpi = 96
$physW = 1280
$physH = 720
try {
    if (-not ('VistaStageDpiHelper' -as [type])) {
        Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
public static class VistaStageDpiHelper {
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int nIndex);
}
"@
    }
    [void][VistaStageDpiHelper]::SetProcessDpiAwarenessContext([IntPtr](-4))
    $sysDpi = [int][VistaStageDpiHelper]::GetDpiForSystem()
    if ($sysDpi -gt 0) {
        $appliedDpi = $sysDpi
    }
    $w = [int][VistaStageDpiHelper]::GetSystemMetrics(0)
    $h = [int][VistaStageDpiHelper]::GetSystemMetrics(1)
    if ($w -gt 0 -and $h -gt 0) {
        $physW = $w
        $physH = $h
    }
} catch {
    try {
        $regDpi = (Get-ItemProperty -Path 'HKCU:\Control Panel\Desktop\WindowMetrics' -Name 'AppliedDPI' -ErrorAction SilentlyContinue).AppliedDPI
        if ($null -ne $regDpi -and [int]$regDpi -gt 0) {
            $appliedDpi = [int]$regDpi
        }
    } catch {
        $appliedDpi = 96
    }
}
$dpiPercent = [int][math]::Round(($appliedDpi / 96.0) * 100.0)
$logW = [int][math]::Round($physW * 96.0 / $appliedDpi)
$logH = [int][math]::Round($physH * 96.0 / $appliedDpi)
Write-Output "Host Telemetry: FreeRAM=${freeRamMb}MB / ${totalRamMb}MB, DisplayScaling=${dpiPercent}% (${appliedDpi} DPI, ${physW}x${physH} physical / ${logW}x${logH} logical)"
if ($freeRamMb -lt 450) {
    Write-Warning "Host free RAM (${freeRamMb} MB) is below 450 MB; close unnecessary apps before launching GUI charters."
}

# 4. Module definitions & Release binary verification
$moduleSpecs = @(
    @{ Name = 'VISTA.Procurement'; Uid = 'vista_test_pur'; Pwd = 'VistaTestPur!2026'; HasTerminalId = $false },
    @{ Name = 'VISTA.Inventory';   Uid = 'vista_test_inv'; Pwd = 'VistaTestInv!2026'; HasTerminalId = $false },
    @{ Name = 'VISTA.PointOfSale'; Uid = 'vista_test_pos'; Pwd = 'VistaTestPos!2026'; HasTerminalId = $true  },
    @{ Name = 'VISTA.Accounting';  Uid = 'vista_test_acc'; Pwd = 'VistaTestAcc!2026'; HasTerminalId = $false }
)

$missingRelease = $false
foreach ($m in $moduleSpecs) {
    $exePath = Join-Path $repoRoot "src\$($m.Name)\$($m.Name)\bin\Release\net10.0-windows\$($m.Name).exe"
    if (-not (Test-Path $exePath)) {
        $missingRelease = $true
        break
    }
}

if ($Build -or $missingRelease) {
    Write-Output "Building Release solutions via scripts/build_all.ps1..."
    & (Join-Path $repoRoot 'scripts\build_all.ps1')
    if ($LASTEXITCODE -ne 0) {
        Write-Error "scripts/build_all.ps1 failed with exit code $LASTEXITCODE."
        exit 1
    }
    Write-Output "Shutting down .NET build servers to reclaim RAM..."
    & dotnet build-server shutdown | Out-Null
}

# 5. Clean stage & purge all inherited appsettings*.json
if (-not (Test-Path $stageRoot)) {
    New-Item -ItemType Directory -Path $stageRoot -Force | Out-Null
}

$stagedModulesMap = [ordered]@{}
foreach ($m in $moduleSpecs) {
    $modName = $m.Name
    $srcBinDir = Join-Path $repoRoot "src\$modName\$modName\bin\Release\net10.0-windows"
    $dstDir = Join-Path $stageRoot $modName
    if (Test-Path $dstDir) {
        Remove-Item -Path $dstDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $dstDir -Force | Out-Null

    Copy-Item -Path (Join-Path $srcBinDir '*') -Destination $dstDir -Recurse -Force

    # Purge every inherited appsettings*.json copied from build output
    Get-ChildItem -Path $dstDir -Filter 'appsettings*.json' -Recurse -File | ForEach-Object {
        Remove-Item -Path $_.FullName -Force
    }

    $connStr = "Server=$DbHost;Port=$Port;Database=$Database;Uid=$($m.Uid);Pwd=$($m.Pwd);SslMode=Preferred;AllowZeroDateTime=True;ConvertZeroDateTime=True;UseAffectedRows=True;DefaultCommandTimeout=10;MaximumPoolSize=5;"
    $vistaApp = [ordered]@{ AppName = $modName }
    if ($m.HasTerminalId) {
        $vistaApp['TerminalId'] = 'POS-01'
    }
    $cfgObj = [ordered]@{
        ConnectionStrings = [ordered]@{
            VistaCentral = $connStr
        }
        VistaApp = $vistaApp
    }
    $cfgJson = $cfgObj | ConvertTo-Json -Depth 4
    $cfgPath = Join-Path $dstDir 'appsettings.json'
    [System.IO.File]::WriteAllText($cfgPath, $cfgJson, $utf8NoBom)

    $stagedExe = Join-Path $dstDir "$modName.exe"
    if (-not (Test-Path $stagedExe)) {
        Write-Error "Staged executable missing: $stagedExe"
        exit 1
    }
    $stagedModulesMap[$modName] = $stagedExe
}

# 6. Fail-closed config validation
foreach ($m in $moduleSpecs) {
    $modName = $m.Name
    $dstDir = Join-Path $stageRoot $modName
    $allSettings = @(Get-ChildItem -Path $dstDir -Filter 'appsettings*.json' -Recurse -File)
    if ($allSettings.Count -ne 1 -or $allSettings[0].Name -ne 'appsettings.json') {
        Write-Error "Fail-closed validation failed: unexpected appsettings files in $dstDir."
        exit 1
    }

    $rawText = [System.IO.File]::ReadAllText($allSettings[0].FullName, $utf8NoBom)
    if ($rawText -match 'vista_central' -or $rawText -match 'CHANGE_ME') {
        Write-Error "Fail-closed validation failed: prohibited string in $($allSettings[0].FullName)."
        exit 1
    }

    $parsed = $rawText | ConvertFrom-Json
    $cs = [string]$parsed.ConnectionStrings.VistaCentral
    if ($cs -notmatch 'Database=vista_test;' -or $cs -notmatch 'MaximumPoolSize=5;') {
        Write-Error "Fail-closed validation failed: ConnectionString in $($allSettings[0].FullName) does not enforce vista_test and MaximumPoolSize=5."
        exit 1
    }
    if ($m.HasTerminalId -and [string]$parsed.VistaApp.TerminalId -ne 'POS-01') {
        Write-Error "Fail-closed validation failed: VISTA.PointOfSale missing TerminalId=POS-01."
        exit 1
    }
}

# 7. Provision isolated vista_test database
if (-not $SkipProvision) {
    Write-Output "Provisioning isolated '$Database' database..."
    $provArgs = @{
        Database  = $Database
        DbHost    = $DbHost
        Port      = $Port
        AdminUser = $AdminUser
        AdminPwd  = $AdminPwd
        Recreate  = $true
    }
    if (-not [string]::IsNullOrWhiteSpace($ClientExe)) {
        $provArgs['ClientExe'] = $ClientExe
    }
    & (Join-Path $repoRoot 'scripts\provision_db.ps1') @provArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "scripts/provision_db.ps1 failed for '$Database'."
        exit 1
    }
} else {
    Write-Output "Skipping local provision_db.ps1 (-SkipProvision); assuming '$Database' is already provisioned on ${DbHost}:${Port}."
}

# 8. Optional password rotation bypass for non-auth charters
if ($SkipPasswordRotation) {
    Write-Output "Stamping LastPasswordChangeAt and clearing lockouts across Sys_UserAccounts in '$Database'..."
    $rotSql = @'
DELIMITER $$
BEGIN NOT ATOMIC
    IF DATABASE() <> 'vista_test' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Refused: target database must be vista_test.';
    END IF;
END$$
DELIMITER ;
UPDATE Sys_UserAccounts
SET LastPasswordChangeAt = UTC_TIMESTAMP(6),
    FailedLoginAttempts = 0,
    LockedUntil = NULL;
'@
    [void](Invoke-VistaTestSql $rotSql)
}

# 9. Apply requested SQL fixture
if ($Fixture -ne 'clean') {
    $fixturePath = Join-Path $PSScriptRoot "fixtures\$Fixture.sql"
    if (-not (Test-Path $fixturePath)) {
        Write-Error "Missing SQL fixture: $fixturePath"
        exit 1
    }
    Write-Output "Applying SQL fixture '$Fixture' to '$Database'..."
    $fixtureSql = [System.IO.File]::ReadAllText($fixturePath, $utf8NoBom)
    [void](Invoke-VistaTestSql $fixtureSql)
}

# 10. Emit password-free stage manifest
$gitSha = (& git -C $repoRoot rev-parse --short HEAD 2>$null)
if ([string]::IsNullOrWhiteSpace($gitSha)) { $gitSha = 'unknown' }

$manifest = [ordered]@{
    gitShortSha          = $gitSha.Trim()
    stagedAtUtc          = [DateTime]::UtcNow.ToString('o')
    database             = $Database
    fixture              = $Fixture
    skipPasswordRotation = [bool]$SkipPasswordRotation
    hostRamFreeMb        = $freeRamMb
    hostRamTotalMb       = $totalRamMb
    hostDpiPercent         = $dpiPercent
    hostAppliedDpi         = $appliedDpi
    hostPhysicalResolution = "${physW}x${physH}"
    hostLogicalResolution  = "${logW}x${logH}"
    modules                = $stagedModulesMap
}
$manifestPath = Join-Path $stageRoot 'stage-manifest.json'
[System.IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 5), $utf8NoBom)

Write-Output "PASS: Staged 4 Release binaries against '$Database' (fixture='$Fixture', skipRotation=$($SkipPasswordRotation.IsPresent)). Manifest: $manifestPath"
exit 0
