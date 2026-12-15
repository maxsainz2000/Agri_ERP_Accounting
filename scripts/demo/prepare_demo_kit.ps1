param(
    [string]$StageRoot = 'C:\VISTA_Demo_Kit_Stage',
    [string]$OutputRoot = 'D:\VISTA_Demo_Kit',
    [string]$Database = 'vista_central',
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [string]$ClientExe = '',
    [switch]$SkipPublish,
    [switch]$SkipDb,
    [switch]$NoCopy
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

if ($Database -notmatch '^[A-Za-z0-9_]+$') {
    Write-Error "Invalid database identifier '$Database'. Must match ^[A-Za-z0-9_]+$."
    exit 1
}

function Assert-NotDriveRoot([string]$Path, [string]$Label) {
    $full = [System.IO.Path]::GetFullPath($Path)
    $root = [System.IO.Path]::GetPathRoot($full)
    if ($full.TrimEnd('\') -eq $root.TrimEnd('\')) {
        Write-Error "$Label must not be a drive root: $full"
        exit 1
    }
}

function Escape-MySqlLiteral([string]$val) {
    return $val.Replace('\', '\\').Replace("'", "''")
}

function Resolve-DumpExe {
    foreach ($candidate in @('mariadb-dump', 'mysqldump')) {
        $cmd = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            return $cmd.Source
        }
    }
    foreach ($path in @('C:\xampp\mysql\bin\mariadb-dump.exe', 'C:\xampp\mysql\bin\mysqldump.exe')) {
        if (Test-Path $path) {
            return $path
        }
    }
    return $null
}

function Get-SqlSection([string]$SqlText, [string]$StartMarker, [string]$EndMarker) {
    $startIdx = $SqlText.IndexOf($StartMarker, [System.StringComparison]::Ordinal)
    if ($startIdx -lt 0) {
        throw "Missing section start marker: $StartMarker"
    }
    $endIdx = $SqlText.IndexOf($EndMarker, $startIdx, [System.StringComparison]::Ordinal)
    if ($endIdx -lt 0) {
        throw "Missing section end marker: $EndMarker"
    }
    return $SqlText.Substring($startIdx, ($endIdx + $EndMarker.Length) - $startIdx)
}

Assert-NotDriveRoot $StageRoot 'StageRoot'
if (-not $NoCopy) {
    Assert-NotDriveRoot $OutputRoot 'OutputRoot'
}

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
foreach ($reqSql in @('db\05_grants.sql', 'db\06_gl_and_shifts.sql', 'db\07_activity_logs.sql', 'db\08_procurement_closed_loop.sql')) {
    if (-not (Test-Path (Join-Path $repoRoot $reqSql))) {
        Write-Error "Cannot locate required SQL file $reqSql under $repoRoot. Run this script from <repo>\scripts\demo."
        exit 1
    }
}

$apps = [ordered]@{
    'VISTA.Procurement' = 'src\VISTA.Procurement\VISTA.Procurement\VISTA.Procurement.vbproj'
    'VISTA.Inventory'   = 'src\VISTA.Inventory\VISTA.Inventory\VISTA.Inventory.vbproj'
    'VISTA.PointOfSale' = 'src\VISTA.PointOfSale\VISTA.PointOfSale\VISTA.PointOfSale.vbproj'
    'VISTA.Accounting'  = 'src\VISTA.Accounting\VISTA.Accounting\VISTA.Accounting.vbproj'
}

$appUserKeys = [ordered]@{
    'VISTA.Procurement' = 'vista_pur'
    'VISTA.Inventory'   = 'vista_inv'
    'VISTA.PointOfSale' = 'vista_pos'
    'VISTA.Accounting'  = 'vista_acc'
}

New-Item -ItemType Directory -Path $StageRoot -Force | Out-Null

# 1. Publish all four apps self-contained so target laptops need no .NET runtime install
if (-not $SkipPublish) {
    if ($null -eq (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Write-Error 'dotnet is not on PATH. Install the .NET SDK or run with -SkipPublish.'
        exit 1
    }
    foreach ($appName in $apps.Keys) {
        $projPath = Join-Path $repoRoot $apps[$appName]
        $outPath = Join-Path $StageRoot $appName
        if (-not (Test-Path $projPath)) {
            Write-Error "Missing project: $projPath"
            exit 1
        }
        if (Test-Path $outPath) {
            Remove-Item -Path $outPath -Recurse -Force
        }
        Write-Output "Publishing $appName (Release, self-contained win-x64)..."
        & dotnet publish $projPath -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=false -o $outPath
        if ($LASTEXITCODE -ne 0) {
            Write-Error "dotnet publish failed for $appName (exit $LASTEXITCODE)."
            exit 1
        }
    }
}

$dbDir = Join-Path $StageRoot 'db'
New-Item -ItemType Directory -Path $dbDir -Force | Out-Null

# 2. Dump the seeded central database
if (-not $SkipDb) {
    $dumpExe = Resolve-DumpExe
    if ($null -eq $dumpExe) {
        Write-Error 'No MariaDB/MySQL dump client found (checked mariadb-dump, mysqldump, C:\xampp\mysql\bin).'
        exit 1
    }
    $dumpPath = Join-Path $dbDir "$Database.sql"
    $dumpArgs = @(
        "--host=$DbHost",
        "--port=$Port",
        "--user=$AdminUser",
        '--default-character-set=utf8mb4',
        '--single-transaction',
        '--routines',
        '--triggers',
        '--databases',
        $Database,
        "--result-file=$dumpPath"
    )
    if (-not [string]::IsNullOrEmpty($AdminPwd)) {
        $dumpArgs += "--password=$AdminPwd"
    }
    Write-Output "Dumping $Database from $DbHost`:$Port..."
    & $dumpExe @dumpArgs
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dumpPath)) {
        Write-Error "Database dump failed (exit $LASTEXITCODE). Is MariaDB running and the admin password correct?"
        exit 1
    }
}

# 3. Generate remote-safe grants SQL from db/05_grants.sql using the app passwords
$creds = @{}
foreach ($appName in $appUserKeys.Keys) {
    $key = $appUserKeys[$appName]
    $cfgPath = Join-Path $repoRoot ("src\$appName\$appName\appsettings.json")
    if (-not (Test-Path $cfgPath)) {
        Write-Error "Missing configuration file: $cfgPath"
        exit 1
    }
    $json = Get-Content -Path $cfgPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $conn = [string]$json.ConnectionStrings.VistaCentral
    if ([string]::IsNullOrWhiteSpace($conn)) {
        Write-Error "ConnectionStrings:VistaCentral is empty in $cfgPath"
        exit 1
    }
    $uidMatch = [regex]::Match($conn, '(?:^|;)Uid=([^;]*);')
    $pwdMatch = [regex]::Match($conn, '(?:^|;)Pwd=([^;]*);')
    if (-not $uidMatch.Success -or -not $pwdMatch.Success) {
        Write-Error "Could not read Uid/Pwd from $cfgPath"
        exit 1
    }
    $uid = $uidMatch.Groups[1].Value
    $pwd = $pwdMatch.Groups[1].Value
    if ([string]::IsNullOrWhiteSpace($pwd) -or $pwd -match 'CHANGE_ME') {
        Write-Error "Placeholder password in $cfgPath; configure appsettings.json first."
        exit 1
    }
    if ($uid -ne $key) {
        Write-Warning "$appName uses Uid '$uid' (expected '$key'). The grants file will use '$uid'."
    }
    $creds[$key] = @{ Uid = $uid; Pwd = $pwd }
}

$grantsSrc = Join-Path $repoRoot 'db\05_grants.sql'
$glShiftsSrc = Join-Path $repoRoot 'db\06_gl_and_shifts.sql'
$activitySrc = Join-Path $repoRoot 'db\07_activity_logs.sql'
$wave1Src = Join-Path $repoRoot 'db\08_procurement_closed_loop.sql'

$baseGrants = [System.IO.File]::ReadAllText($grantsSrc, $utf8NoBom)
$glGrants = Get-SqlSection -SqlText ([System.IO.File]::ReadAllText($glShiftsSrc, $utf8NoBom)) -StartMarker '-- 5. Least-Privilege MariaDB Grants for New Tables' -EndMarker 'FLUSH PRIVILEGES;'
$activityGrants = Get-SqlSection -SqlText ([System.IO.File]::ReadAllText($activitySrc, $utf8NoBom)) -StartMarker '-- === GRANTS START ===' -EndMarker '-- === GRANTS END ==='
$wave1Grants = Get-SqlSection -SqlText ([System.IO.File]::ReadAllText($wave1Src, $utf8NoBom)) -StartMarker '-- === GRANTS START ===' -EndMarker '-- === GRANTS END ==='

$grants = $baseGrants.TrimEnd() + "`n`n" + $glGrants.TrimEnd() + "`n`n" + $activityGrants.TrimEnd() + "`n`n" + $wave1Grants.TrimEnd() + "`nFLUSH PRIVILEGES;`n"
foreach ($key in $creds.Keys) {
    $suffix = $key.ToUpperInvariant().Replace('VISTA_', '')
    $grants = $grants.Replace("__VISTA_${suffix}_USER__", $creds[$key].Uid)
    $grants = $grants.Replace("__VISTA_${suffix}_PWD__", (Escape-MySqlLiteral $creds[$key].Pwd))
}
if ($grants -match '__VISTA_[A-Z]+_(USER|PWD)__') {
    Write-Error 'Unreplaced __VISTA_*_USER__/__VISTA_*_PWD__ token remains in the generated grants SQL.'
    exit 1
}
$grantsOut = Join-Path $dbDir 'provision_grants.sql'
[System.IO.File]::WriteAllText($grantsOut, $grants, $utf8NoBom)
Write-Output "Generated $grantsOut (05_grants + 06_gl_and_shifts + 07_activity_logs + 08_procurement_closed_loop)"

# 4. Copy helper scripts and write the one-page checklist
foreach ($helper in @('setup_host.ps1', 'setup_client.ps1')) {
    $helperSrc = Join-Path $PSScriptRoot $helper
    if (-not (Test-Path $helperSrc)) {
        Write-Error "Missing helper script: $helperSrc"
        exit 1
    }
    Copy-Item -Path $helperSrc -Destination (Join-Path $StageRoot $helper) -Force
}

$checklist = @'
# VISTA Two-Laptop Defense Demo Kit

## Machines
- HOST: extra laptop -> MariaDB (vista_central) + VISTA.Accounting + VISTA.Procurement + VISTA.PointOfSale
- CLIENT: Inventory group's laptop -> VISTA.Inventory
- Network: HOST creates a Windows Mobile Hotspot; CLIENT joins it. Host IP is usually 192.168.137.1.

## Before leaving home
1. Create a user-writable local folder (for example C:\VISTA_Demo) on the target laptop and copy the CONTENTS of this kit folder into it, so that C:\VISTA_Demo\setup_host.ps1 exists (do not nest VISTA_Demo_Kit inside VISTA_Demo). Run the scripts from that local copy, not from the external drive.
2. On HOST: open XAMPP Control Panel -> Start MySQL.
3. On HOST: run PowerShell as Administrator:
   powershell -ExecutionPolicy Bypass -File .\setup_host.ps1
   Omit -AdminPwd if the XAMPP root account has no password. Wait for the PASS lines.
4. On HOST: Settings -> Network & internet -> Mobile hotspot -> On.
5. On HOST: run ipconfig and note the hotspot IPv4 address.
6. On CLIENT: join the hotspot, then run:
   powershell -ExecutionPolicy Bypass -File .\setup_client.ps1 -Server <host-ip> -App VISTA.Inventory -Launch
   If PowerShell is blocked on the CLIENT, open VISTA.Inventory\appsettings.json in Notepad and change Server=127.0.0.1 to Server=<host-ip>.
7. Log in on both sides. Run one throwaway cross-machine transaction before the professor arrives.

## Demo order
Accounting -> Procurement PO -> Inventory receipt on CLIENT -> POS sale on HOST -> Accounting GL/AR/AP.

## If something fails
- Cannot reach port 3306: rerun setup_host.ps1 as Administrator; confirm both laptops are on the hotspot; confirm the host IP with ipconfig.
- Login failed: on HOST run SELECT User,Host FROM mysql.user WHERE User LIKE 'vista_%'; every user must have Host = %.
- MySQL not running: XAMPP Control Panel -> Start MySQL.
- CLIENT laptop fails: run VISTA.Inventory on HOST; the demo is still complete.
- HOST fails: install XAMPP on CLIENT from the installer you keep on this drive, restore db\vista_central.sql, then run db\provision_grants.sql.
- Reset demo data: rerun setup_host.ps1 with -SkipFirewall -SkipPower (re-imports the dump).

## Notes
- appsettings.json is read from the app folder at startup; no rebuild is needed to change the server IP.
- Keep the HOST plugged in.
- This kit contains database passwords in plain text. Delete it after the defense.
'@
[System.IO.File]::WriteAllText((Join-Path $StageRoot 'CHECKLIST.md'), $checklist, $utf8NoBom)

# 5. Mirror the staging folder to the target drive without deleting anything there
if (-not $NoCopy) {
    $qualifier = Split-Path -Qualifier $OutputRoot
    if (-not (Test-Path $qualifier)) {
        Write-Error "Drive $qualifier is not available. Connect the external drive or pass -OutputRoot."
        exit 1
    }
    New-Item -ItemType Directory -Path $OutputRoot -Force | Out-Null
    Write-Output "Copying kit to $OutputRoot..."
    & robocopy $StageRoot $OutputRoot /E /R:2 /W:2 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -ge 8) {
        Write-Error "robocopy failed with exit code $LASTEXITCODE."
        exit 1
    }
}

$totalBytes = (Get-ChildItem -Path $StageRoot -Recurse -File | Measure-Object -Property Length -Sum).Sum
Write-Output ''
Write-Output ("Kit staged at {0} ({1:N0} MB)" -f $StageRoot, ($totalBytes / 1MB))
if (-not $NoCopy) {
    Write-Output "Kit copied to $OutputRoot"
}
Write-Output 'Next: run setup_host.ps1 on the host laptop, then setup_client.ps1 on the client laptop.'
