param(
    [string]$Command = '',
    [string]$ScriptFile = '',
    [switch]$HealthCheck,
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$profile = Get-VistaHostProfile

if ($HealthCheck) {
    $hostRepo = [string]$profile.hostRepoPath
    $dbPort = [int]$profile.dbPort
    $healthScript = @"
`$ErrorActionPreference = 'Continue'
`$os = Get-CimInstance Win32_OperatingSystem
`$cs = Get-CimInstance Win32_ComputerSystem
Write-Output "Host: `$env:COMPUTERNAME | User: `$env:USERNAME | FreeRAM: `$([math]::Round(`$os.FreePhysicalMemory/1024,0)) MB / `$([math]::Round(`$cs.TotalPhysicalMemory/1MB,0)) MB"
`$ips = @(Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { `$_.IPAddress -notlike '127.*' -and `$_.IPAddress -notlike '169.254.*' } | ForEach-Object { "`$(`$_.InterfaceAlias)=`$(`$_.IPAddress)" })
Write-Output "IPv4: `$(`$ips -join '; ')"

`$mysqlSvc = Get-Service 'mysql' -ErrorAction SilentlyContinue
`$portListen = Get-NetTCPConnection -LocalPort $dbPort -State Listen -ErrorAction SilentlyContinue
Write-Output "MariaDB Service: `$(if(`$mysqlSvc){"`$(`$mysqlSvc.Status)/`$(`$mysqlSvc.StartType)"}else{'Missing'}) | Port $dbPort Listening: `$(if(`$portListen){(`$portListen.LocalAddress -join ', ')}else{'No'})"

`$mysqlExe = 'C:\xampp\mysql\bin\mysql.exe'
if (Test-Path `$mysqlExe) {
    `$vars = & `$mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --batch --skip-column-names --execute="SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.sql_mode, @@GLOBAL.time_zone;" 2>&1
    Write-Output "MariaDB Globals: `$(`$vars | Out-String)".Trim()
}

`$fw = @(Get-NetFirewallRule -DisplayName 'VISTA *' -ErrorAction SilentlyContinue | ForEach-Object { "`$(`$_.DisplayName)=`$(`$_.Enabled)" })
Write-Output "Firewall Rules: `$(if(`$fw.Count -gt 0){`$fw -join '; '}else{'None'})"

if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    `$sdks = (& dotnet --list-sdks 2>`$null) -join '; '
    `$desk = (& dotnet --list-runtimes 2>`$null | Where-Object { `$_ -match 'WindowsDesktop\.App' }) -join '; '
    Write-Output "DotNet SDKs: `$sdks"
    Write-Output "Desktop Runtimes: `$desk"
} else {
    Write-Output "DotNet: Missing"
}

if ((Get-Command git -ErrorAction SilentlyContinue) -and (Test-Path "$hostRepo\.git")) {
    `$branch = (& git -C '$hostRepo' rev-parse --abbrev-ref HEAD 2>`$null)
    `$sha = (& git -C '$hostRepo' rev-parse --short HEAD 2>`$null)
    `$dirty = @(& git -C '$hostRepo' status --short 2>`$null).Count
    Write-Output "Git Repo ($hostRepo): branch=`$branch sha=`$sha dirtyFiles=`$dirty"
} else {
    Write-Output "Git Repo ($hostRepo): Not initialized"
}

`$sessions = (& query user 2>&1 | Out-String).Trim()
Write-Output "User Sessions:`n`$sessions"

`$task = Get-ScheduledTask -TaskName 'VISTA_GuiBridge' -ErrorAction SilentlyContinue
Write-Output "GUI Bridge Task: `$(if(`$task){`$task.State}else{'Not registered'})"

`$errLog = 'C:\xampp\mysql\data\mysql_error.log'
if (Test-Path `$errLog) {
    Write-Output "mysql_error.log (tail 15):"
    Get-Content -Path `$errLog -Tail 15
}
"@
    $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $healthScript -TimeoutSeconds $TimeoutSeconds -ThrowOnError
    Write-Output $res.StdOut.TrimEnd()
    exit 0
}

if (-not [string]::IsNullOrWhiteSpace($ScriptFile)) {
    if (-not (Test-Path $ScriptFile)) {
        Write-Error "ScriptFile not found: $ScriptFile"
        exit 1
    }
    $Command = [System.IO.File]::ReadAllText($ScriptFile, $utf8NoBom)
}

if ([string]::IsNullOrWhiteSpace($Command)) {
    Write-Error "Specify -HealthCheck, -Command, or -ScriptFile."
    exit 1
}

$res = Invoke-VistaHostSsh -Profile $profile -ScriptText $Command -TimeoutSeconds $TimeoutSeconds
if (-not [string]::IsNullOrWhiteSpace($res.StdOut)) {
    Write-Output $res.StdOut.TrimEnd()
}
if (-not [string]::IsNullOrWhiteSpace($res.StdErr)) {
    if ($res.ExitCode -ne 0) {
        Write-Error $res.StdErr.TrimEnd()
    } else {
        $filteredErr = ($res.StdErr -split "`r?`n" | Where-Object {
            -not [string]::IsNullOrWhiteSpace($_) -and
            $_ -notmatch '^#< CLIXML' -and
            $_ -notmatch '^<Objs ' -and
            $_ -notmatch '^Warning: Permanently added '
        }) -join "`n"
        if (-not [string]::IsNullOrWhiteSpace($filteredErr)) {
            Write-Warning $filteredErr.TrimEnd()
        }
    }
}
exit $res.ExitCode
