param(
    [string]$ClientPublicKey = '',
    [string]$ClientPublicKeyPath = '',
    [string]$HostRepoPath = 'C:\dev\Agri_ERP_Accounting',
    [string]$HostWorkRoot = 'C:\VISTA_Host',
    [string]$QaAdminPwd = '',
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [int]$DbPort = 3306,
    [switch]$SkipWinget,
    [switch]$SkipMariaDbConfig,
    [switch]$SkipFirewall,
    [switch]$SkipPower,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Error 'bootstrap_host.ps1 must run from an elevated PowerShell (Run as Administrator).'
    exit 1
}

function Refresh-SessionPath {
    $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User')
    $extraPaths = @('C:\Program Files\Git\cmd', 'C:\Program Files\dotnet', 'C:\Program Files\OpenSSH') | Where-Object { Test-Path $_ }
    $parts = @($machinePath, $userPath) + $extraPaths | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    $env:Path = ($parts -join ';')
}

function Resolve-Winget {
    $cmd = Get-Command 'winget' -ErrorAction SilentlyContinue
    if ($null -ne $cmd) {
        return $cmd.Source
    }
    $appAlias = Join-Path $env:LOCALAPPDATA 'Microsoft\WindowsApps\winget.exe'
    if (Test-Path $appAlias) {
        return $appAlias
    }
    return $null
}

function Escape-MySqlLiteral([string]$val) {
    return $val.Replace('\', '\\').Replace("'", "''")
}

function Invoke-LocalMySql {
    param(
        [string]$Exe,
        [string]$SqlContent,
        [switch]$QueryMode
    )

    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add('--host=127.0.0.1')
    $argList.Add("--port=$DbPort")
    $argList.Add("--user=$AdminUser")
    $argList.Add('--default-character-set=utf8mb4')
    $argList.Add('--batch')
    if ($QueryMode) {
        $argList.Add('--skip-column-names')
    } else {
        $argList.Add('--raw')
    }
    if (-not [string]::IsNullOrEmpty($AdminPwd)) {
        $argList.Add("--password=$AdminPwd")
    }

    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $Exe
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
    $writer.Write($SqlContent)
    $writer.Flush()
    $writer.Close()

    $stdout = $proc.StandardOutput.ReadToEnd()
    $stderr = $proc.StandardError.ReadToEnd()
    $proc.WaitForExit()

    if ($proc.ExitCode -ne 0) {
        throw "MySQL exited with code $($proc.ExitCode): $stderr"
    }
    return $stdout
}

Write-Output "=== VISTA Host Bootstrap ($env:COMPUTERNAME / $env:USERNAME) ==="

# 1. OpenSSH Server + Key Auth + Firewall
$sshdSvc = Get-Service -Name 'sshd' -ErrorAction SilentlyContinue
if ($null -eq $sshdSvc) {
    Write-Output 'Installing Windows OpenSSH Server...'
    if (-not $WhatIf) {
        $capInstalled = $false
        try {
            Add-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0 -ErrorAction Stop | Out-Null
            $capInstalled = $true
        } catch {
            Write-Warning "Add-WindowsCapability failed ($($_.Exception.Message)); falling back to winget Microsoft.OpenSSH.Preview..."
        }
        if (-not $capInstalled) {
            $wingetExe = Resolve-Winget
            if ([string]::IsNullOrWhiteSpace($wingetExe)) {
                throw 'Cannot install OpenSSH Server: Add-WindowsCapability failed and winget was not found.'
            }
            & $wingetExe install --id Microsoft.OpenSSH.Preview --source winget --exact --silent --accept-package-agreements --accept-source-agreements
            if ($LASTEXITCODE -ne 0) {
                throw "winget install Microsoft.OpenSSH.Preview failed with exit code $LASTEXITCODE."
            }
            Refresh-SessionPath
        }
    }
}
if (-not $WhatIf) {
    Set-Service -Name 'sshd' -StartupType Automatic
    $sshAgent = Get-Service -Name 'ssh-agent' -ErrorAction SilentlyContinue
    if ($null -ne $sshAgent) {
        Set-Service -Name 'ssh-agent' -StartupType Automatic
    }
    if ((Get-Service -Name 'sshd').Status -ne 'Running') {
        Start-Service -Name 'sshd'
    }

    $openSshReg = 'HKLM:\SOFTWARE\OpenSSH'
    if (-not (Test-Path $openSshReg)) {
        New-Item -Path $openSshReg -Force | Out-Null
    }
    $psExe = 'C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe'
    New-ItemProperty -Path $openSshReg -Name 'DefaultShell' -Value $psExe -PropertyType String -Force | Out-Null

    $sshDataDir = 'C:\ProgramData\ssh'
    if (-not (Test-Path $sshDataDir)) {
        New-Item -ItemType Directory -Path $sshDataDir -Force | Out-Null
    }
    $sshdConfigPath = Join-Path $sshDataDir 'sshd_config'
    $sshdRestartNeeded = $false
    if (Test-Path $sshdConfigPath) {
        $cfgText = [System.IO.File]::ReadAllText($sshdConfigPath, $utf8NoBom)
        if ($cfgText -match '(?m)^\s*#?\s*PubkeyAuthentication\s+no\s*$') {
            $cfgText = [regex]::Replace($cfgText, '(?m)^\s*#?\s*PubkeyAuthentication\s+no\s*$', 'PubkeyAuthentication yes')
            [System.IO.File]::WriteAllText($sshdConfigPath, $cfgText, $utf8NoBom)
            $sshdRestartNeeded = $true
        } elseif ($cfgText -notmatch '(?m)^\s*PubkeyAuthentication\s+yes\s*$') {
            $cfgText = $cfgText.TrimEnd() + "`nPubkeyAuthentication yes`n"
            [System.IO.File]::WriteAllText($sshdConfigPath, $cfgText, $utf8NoBom)
            $sshdRestartNeeded = $true
        }
    }

    $pubKeyToAdd = $ClientPublicKey.Trim()
    if ([string]::IsNullOrWhiteSpace($pubKeyToAdd) -and -not [string]::IsNullOrWhiteSpace($ClientPublicKeyPath)) {
        if (-not (Test-Path $ClientPublicKeyPath)) {
            throw "ClientPublicKeyPath not found: $ClientPublicKeyPath"
        }
        $pubKeyToAdd = ([System.IO.File]::ReadAllText($ClientPublicKeyPath, $utf8NoBom)).Trim()
    }
    if (-not [string]::IsNullOrWhiteSpace($pubKeyToAdd)) {
        $adminAuthKeys = Join-Path $sshDataDir 'administrators_authorized_keys'
        $existingLines = if (Test-Path $adminAuthKeys) { @(Get-Content -Path $adminAuthKeys) } else { @() }
        if ($existingLines -notcontains $pubKeyToAdd) {
            $updatedLines = @($existingLines | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }) + $pubKeyToAdd
            [System.IO.File]::WriteAllText($adminAuthKeys, (($updatedLines -join "`n") + "`n"), $utf8NoBom)
        }
        & icacls $adminAuthKeys /inheritance:r /grant "Administrators:F" /grant "SYSTEM:F" | Out-Null
    }

    if ($sshdRestartNeeded) {
        Restart-Service -Name 'sshd'
    }
}
Write-Output 'PASS: OpenSSH Server (sshd) active with PowerShell default shell and key-based auth.'

# 2. Firewall rules
if (-not $SkipFirewall) {
    $rules = @(
        @{ Name = 'VISTA OpenSSH 22'; Port = 22 },
        @{ Name = "VISTA MariaDB $DbPort"; Port = $DbPort }
    )
    foreach ($r in $rules) {
        $existing = @(Get-NetFirewallRule -DisplayName $r.Name -ErrorAction SilentlyContinue)
        if ($existing.Count -eq 0) {
            if (-not $WhatIf) {
                New-NetFirewallRule -DisplayName $r.Name -Direction Inbound -Action Allow -Protocol TCP -LocalPort $r.Port -Profile Private,Public | Out-Null
            }
            Write-Output "PASS: Created firewall rule '$($r.Name)' (TCP $($r.Port), Private+Public)."
        } else {
            if (-not $WhatIf -and $existing[0].Enabled.ToString() -eq 'False') {
                Enable-NetFirewallRule -DisplayName $r.Name
            }
            Write-Output "PASS: Firewall rule '$($r.Name)' already present."
        }
    }
}

# 3. Git & .NET 10 SDK (includes Windows Desktop Runtime for WinForms & vista-uia-cli)
if (-not $SkipWinget) {
    $wingetExe = Resolve-Winget
    if ([string]::IsNullOrWhiteSpace($wingetExe)) {
        Write-Warning 'winget was not found. Install Git for Windows and .NET 10 SDK manually if missing.'
    } else {
        if ($null -eq (Get-Command 'git' -ErrorAction SilentlyContinue)) {
            Write-Output 'Installing Git.Git via winget...'
            if (-not $WhatIf) {
                & $wingetExe install --id Git.Git --source winget --exact --silent --accept-package-agreements --accept-source-agreements
                Refresh-SessionPath
            }
        }
        $needDotNet10Sdk = $true
        $dotnetCmd = Get-Command 'dotnet' -ErrorAction SilentlyContinue
        if ($null -ne $dotnetCmd) {
            $sdks = (& $dotnetCmd.Source --list-sdks 2>$null | Out-String)
            $runtimes = (& $dotnetCmd.Source --list-runtimes 2>$null | Out-String)
            if ($sdks -match '(?m)^10\.' -and $runtimes -match 'Microsoft\.WindowsDesktop\.App 10\.') {
                $needDotNet10Sdk = $false
            }
        }
        if ($needDotNet10Sdk) {
            Write-Output 'Installing Microsoft.DotNet.SDK.10 via winget...'
            if (-not $WhatIf) {
                & $wingetExe install --id Microsoft.DotNet.SDK.10 --source winget --exact --silent --accept-package-agreements --accept-source-agreements
                Refresh-SessionPath
            }
        }
    }
}
$gitCheck = Get-Command 'git' -ErrorAction SilentlyContinue
$dotnetCheck = Get-Command 'dotnet' -ErrorAction SilentlyContinue
Write-Output ("PASS: Tooling check - git={0}, dotnet={1}" -f ($(if ($gitCheck) { $gitCheck.Source } else { 'MISSING' }), $(if ($dotnetCheck) { $dotnetCheck.Source } else { 'MISSING' })))

# 4. XAMPP MariaDB my.ini hardening, anonymous user cleanup & vista_qa_admin
if (-not $SkipMariaDbConfig) {
    $mysqlExe = 'C:\xampp\mysql\bin\mysql.exe'
    if (-not (Test-Path $mysqlExe)) {
        throw "Expected XAMPP mysql.exe at '$mysqlExe'."
    }

    $myIniCandidates = @('C:\xampp\mysql\bin\my.ini', 'C:\xampp\mysql\my.ini')
    $myIni = $myIniCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($null -eq $myIni) {
        throw 'Could not locate XAMPP my.ini in C:\xampp\mysql\bin\my.ini or C:\xampp\mysql\my.ini.'
    }

    $iniLines = [System.Collections.Generic.List[string]]::new()
    foreach ($line in (Get-Content -Path $myIni)) {
        $iniLines.Add([string]$line)
    }

    $desired = [ordered]@{
        'bind-address'             = '0.0.0.0'
        'port'                     = [string]$DbPort
        'skip_name_resolve'        = '1'
        'max_connect_errors'       = '10000'
        'max_connections'          = '300'
        'max_allowed_packet'       = '16M'
        'innodb_lock_wait_timeout' = '5'
        'transaction-isolation'    = 'READ-COMMITTED'
        'sql_mode'                 = 'STRICT_TRANS_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_AUTO_CREATE_USER,NO_ENGINE_SUBSTITUTION'
        'default_time_zone'        = "'+00:00'"
        'character-set-server'     = 'utf8mb4'
        'collation-server'         = 'utf8mb4_unicode_ci'
    }

    $iniChanged = $false
    $inMysqld = $false
    $mysqldEndIdx = $iniLines.Count
    $seenKeys = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

    for ($i = 0; $i -lt $iniLines.Count; $i++) {
        $trimmed = $iniLines[$i].Trim()
        if ($trimmed -match '^\[([^\]]+)\]$') {
            if ($inMysqld) {
                $mysqldEndIdx = $i
                $inMysqld = $false
            } elseif ($Matches[1].Equals('mysqld', [System.StringComparison]::OrdinalIgnoreCase)) {
                $inMysqld = $true
            }
            continue
        }
        if (-not $inMysqld -or $trimmed.StartsWith('#') -or $trimmed.StartsWith(';')) {
            continue
        }
        if ($trimmed -match '^skip-networking\b') {
            $iniLines[$i] = "# $($iniLines[$i]) # disabled by VISTA bootstrap"
            $iniChanged = $true
            continue
        }
        if ($trimmed -match '^([A-Za-z0-9_-]+)\s*=\s*(.*)$') {
            $k = $Matches[1]
            if ($desired.Contains($k)) {
                [void]$seenKeys.Add($k)
                $expectedLine = "$k = $($desired[$k])"
                if ($Matches[2].Trim() -ne $desired[$k]) {
                    $iniLines[$i] = $expectedLine
                    $iniChanged = $true
                }
            }
        }
    }

    $missingDirectives = [System.Collections.Generic.List[string]]::new()
    foreach ($k in $desired.Keys) {
        if (-not $seenKeys.Contains($k)) {
            $missingDirectives.Add("$k = $($desired[$k])")
        }
    }
    if ($missingDirectives.Count -gt 0) {
        $insertLines = @('', '# VISTA Host Configuration') + $missingDirectives.ToArray()
        for ($j = 0; $j -lt $insertLines.Count; $j++) {
            $iniLines.Insert($mysqldEndIdx + $j, $insertLines[$j])
        }
        $iniChanged = $true
    }

    if ($iniChanged -and -not $WhatIf) {
        $bakPath = "$myIni.vista.bak"
        if (-not (Test-Path $bakPath)) {
            Copy-Item -Path $myIni -Destination $bakPath
        }
        [System.IO.File]::WriteAllText($myIni, (($iniLines -join "`r`n") + "`r`n"), $utf8NoBom)
        Write-Output "Updated $myIni; restarting mysql service..."
        Restart-Service -Name 'mysql' -Force
    } elseif (-not $WhatIf) {
        $mysqlSvc = Get-Service -Name 'mysql' -ErrorAction SilentlyContinue
        if ($null -ne $mysqlSvc -and $mysqlSvc.Status -ne 'Running') {
            Start-Service -Name 'mysql'
        }
    }

    if (-not $WhatIf) {
        $varsOut = (Invoke-LocalMySql -Exe $mysqlExe -SqlContent "SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.sql_mode, @@GLOBAL.time_zone;" -QueryMode).Trim()
        Write-Output "PASS: MariaDB globals verified ($varsOut)."

        # Remove XAMPP default anonymous users so AccountingDbContractTests passes
        $cleanupSql = @"
DELETE FROM mysql.user WHERE User = '' AND Host IN ('localhost', '127.0.0.1');
FLUSH PRIVILEGES;
"@
        [void](Invoke-LocalMySql -Exe $mysqlExe -SqlContent $cleanupSql)

        if (-not [string]::IsNullOrWhiteSpace($QaAdminPwd)) {
            $escapedPwd = Escape-MySqlLiteral $QaAdminPwd
            $qaSql = @"
CREATE USER IF NOT EXISTS 'vista_qa_admin'@'%' IDENTIFIED BY '$escapedPwd';
ALTER USER 'vista_qa_admin'@'%' IDENTIFIED BY '$escapedPwd';
REVOKE ALL PRIVILEGES, GRANT OPTION FROM 'vista_qa_admin'@'%';
GRANT ALL PRIVILEGES ON vista_test.* TO 'vista_qa_admin'@'%';
GRANT ALL PRIVILEGES ON vista_restore_test.* TO 'vista_qa_admin'@'%';
GRANT SELECT ON mysql.user TO 'vista_qa_admin'@'%';
FLUSH PRIVILEGES;
"@
            [void](Invoke-LocalMySql -Exe $mysqlExe -SqlContent $qaSql)
            Write-Output "PASS: Scoped 'vista_qa_admin'@'%' configured (vista_test.* + SELECT mysql.user)."
        }
    }
}

# 5. AC Power Policy & Wi-Fi Maximum Performance
if (-not $SkipPower -and -not $WhatIf) {
    & powercfg /change standby-timeout-ac 0
    & powercfg /change hibernate-timeout-ac 0
    & powercfg /change monitor-timeout-ac 15
    & powercfg /setacvalueindex SCHEME_CURRENT 19cbb8fa-5279-450e-9fac-8a3d5fedd0c1 12bbebe6-58d6-4636-95bb-3217ef867c1a 0
    & powercfg /setdcvalueindex SCHEME_CURRENT 19cbb8fa-5279-450e-9fac-8a3d5fedd0c1 12bbebe6-58d6-4636-95bb-3217ef867c1a 0
    & powercfg /setactive SCHEME_CURRENT
    Write-Output 'PASS: AC standby/hibernate disabled and Wi-Fi Power Saving set to Maximum Performance (AC+DC).'
}

# 6. Host directories & Git sync target
if (-not $WhatIf) {
    foreach ($dir in @(
        $HostRepoPath,
        $HostWorkRoot,
        (Join-Path $HostWorkRoot 'stage'),
        (Join-Path $HostWorkRoot 'logs'),
        (Join-Path $HostWorkRoot 'bridge'),
        (Join-Path $HostWorkRoot 'tools')
    )) {
        if (-not (Test-Path $dir)) {
            New-Item -ItemType Directory -Path $dir -Force | Out-Null
        }
    }

    $gitExe = (Get-Command 'git' -ErrorAction SilentlyContinue)
    if ($null -ne $gitExe) {
        $gitDir = Join-Path $HostRepoPath '.git'
        if (-not (Test-Path $gitDir)) {
            & $gitExe.Source -C $HostRepoPath init | Out-Null
        }
        & $gitExe.Source -C $HostRepoPath config receive.denyCurrentBranch updateInstead
        & $gitExe.Source config --global --add safe.directory '*'
        Write-Output "PASS: Git target repo ready at '$HostRepoPath' (receive.denyCurrentBranch=updateInstead)."
    }
}

# 7. Interactive GUI Bridge Scheduled Task (Session 0 -> Session 1)
$bridgeDir = Join-Path $HostWorkRoot 'bridge'
$bridgeRunnerPath = Join-Path $bridgeDir 'run_gui_job.ps1'
$bridgeRunnerScript = @'
$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$bridgeDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$jobPath = Join-Path $bridgeDir 'job.json'
$resultPath = Join-Path $bridgeDir 'result.json'
$tmpResultPath = Join-Path $bridgeDir 'result.json.tmp'

if (-not (Test-Path $jobPath)) {
    exit 0
}

$job = ([System.IO.File]::ReadAllText($jobPath, $utf8NoBom)) | ConvertFrom-Json
$exitCode = 0
$stdout = ''
$stderr = ''

try {
    switch ([string]$job.kind) {
        'uia' {
            $cli = [string]$job.cliPath
            if (-not (Test-Path $cli)) {
                throw "vista-uia-cli not found at '$cli'"
            }
            $uiaArgs = @($job.args)
            $escapedArgs = foreach ($a in $uiaArgs) {
                $s = [string]$a
                if ($s -match '[\s"]') {
                    '"' + ($s -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
                } elseif ([string]::IsNullOrEmpty($s)) {
                    '""'
                } else {
                    $s
                }
            }
            $argString = ($escapedArgs -join ' ')
            $outFile = Join-Path $bridgeDir "$($job.jobId).out.txt"
            $errFile = Join-Path $bridgeDir "$($job.jobId).err.txt"
            $spArgs = @{
                FilePath               = $cli
                NoNewWindow            = $true
                PassThru               = $true
                RedirectStandardOutput = $outFile
                RedirectStandardError  = $errFile
            }
            if (-not [string]::IsNullOrWhiteSpace($argString)) {
                $spArgs['ArgumentList'] = $argString
            }
            $proc = Start-Process @spArgs
            $proc.WaitForExit()
            $exitCode = [int]$proc.ExitCode
            if (Test-Path $outFile) {
                $fs = [System.IO.FileStream]::new($outFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                try {
                    $sr = [System.IO.StreamReader]::new($fs, [System.Text.Encoding]::UTF8)
                    try { $stdout = $sr.ReadToEnd() } finally { $sr.Dispose() }
                } finally { $fs.Dispose() }
                Remove-Item -Path $outFile -Force -ErrorAction SilentlyContinue
            }
            if (Test-Path $errFile) {
                $fs = [System.IO.FileStream]::new($errFile, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
                try {
                    $sr = [System.IO.StreamReader]::new($fs, [System.Text.Encoding]::UTF8)
                    try { $stderr = $sr.ReadToEnd() } finally { $sr.Dispose() }
                } finally { $fs.Dispose() }
                Remove-Item -Path $errFile -Force -ErrorAction SilentlyContinue
            }
        }
        'launch' {
            $exe = [string]$job.exePath
            if (-not (Test-Path $exe)) {
                throw "App executable not found at '$exe'"
            }
            $workDir = Split-Path -Parent $exe
            $proc = Start-Process -FilePath $exe -WorkingDirectory $workDir -PassThru
            $stdout = (@{ pid = $proc.Id; exe = $exe } | ConvertTo-Json -Compress)
            $exitCode = 0
        }
        'command' {
            $cmdText = [string]$job.command
            $sb = [scriptblock]::Create($cmdText)
            $outLines = & $sb 2>&1
            $exitCode = if ($null -ne $LASTEXITCODE) { [int]$LASTEXITCODE } else { 0 }
            $stdout = ($outLines | Out-String)
        }
        default {
            throw "Unsupported job kind: $($job.kind)"
        }
    }
} catch {
    $exitCode = 1
    $stderr = $_.Exception.Message
}

$resultObj = [ordered]@{
    jobId       = [string]$job.jobId
    completedAt = [DateTime]::UtcNow.ToString('o')
    exitCode    = $exitCode
    stdout      = $stdout
    stderr      = $stderr
}
[System.IO.File]::WriteAllText($tmpResultPath, ($resultObj | ConvertTo-Json -Depth 5), $utf8NoBom)
Move-Item -Path $tmpResultPath -Destination $resultPath -Force
'@

if (-not $WhatIf) {
    [System.IO.File]::WriteAllText($bridgeRunnerPath, $bridgeRunnerScript, $utf8NoBom)

    $taskName = 'VISTA_GuiBridge'
    $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$bridgeRunnerPath`""
    $trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddYears(-1)
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit (New-TimeSpan -Minutes 5)
    $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Highest
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Force | Out-Null
    Write-Output "PASS: Interactive GUI bridge task '$taskName' registered for user '$env:USERNAME'."
}

# 8. Summary & VS 2026 reminder
Write-Output ''
Write-Output 'Active IPv4 addresses:'
Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
    Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } |
    ForEach-Object { Write-Output ("  {0,-24} {1}" -f $_.InterfaceAlias, $_.IPAddress) }

Write-Output ''
Write-Output 'NOTE: For standalone school defense F5 debugging on .NET 10 (.slnx), ensure Visual Studio 2026 Community (v18.0+) with the ".NET desktop development" workload is installed on this host.'
Write-Output 'PASS: Host bootstrap complete.'
exit 0
