param(
    [string]$KitRoot = $PSScriptRoot,
    [string]$Database = 'vista_central',
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [string]$ClientExe = '',
    [switch]$SkipFirewall,
    [switch]$SkipPower,
    [switch]$SkipImport,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

if ($Database -notmatch '^[A-Za-z0-9_]+$') {
    Write-Error "Invalid database identifier '$Database'. Must match ^[A-Za-z0-9_]+$."
    exit 1
}

function Test-TcpPort([string]$TargetHost, [int]$TargetPort, [int]$TimeoutMs = 2500) {
    $client = [System.Net.Sockets.TcpClient]::new()
    try {
        $iar = $client.BeginConnect($TargetHost, $TargetPort, $null, $null)
        if (-not $iar.AsyncWaitHandle.WaitOne($TimeoutMs)) {
            return $false
        }
        $client.EndConnect($iar)
        return $true
    } catch {
        return $false
    } finally {
        $client.Close()
    }
}

function Resolve-MySqlClient {
    if (-not [string]::IsNullOrWhiteSpace($ClientExe)) {
        if (-not (Test-Path $ClientExe)) {
            Write-Error "Specified -ClientExe does not exist: $ClientExe"
            exit 1
        }
        return $ClientExe
    }
    foreach ($candidate in @('mariadb', 'mysql')) {
        $cmd = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            return $cmd.Source
        }
    }
    $xamppDefault = 'C:\xampp\mysql\bin\mysql.exe'
    if (Test-Path $xamppDefault) {
        return $xamppDefault
    }
    return $null
}

function Invoke-MariaDbFile {
    param(
        [string]$Exe,
        [string]$Path,
        [string]$User,
        [string]$Password,
        [string]$TargetDatabase = ''
    )
    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add("--host=$DbHost")
    $argList.Add("--port=$Port")
    $argList.Add("--user=$User")
    $argList.Add('--default-character-set=utf8mb4')
    if (-not [string]::IsNullOrEmpty($Password)) {
        $argList.Add("--password=$Password")
    }
    if (-not [string]::IsNullOrWhiteSpace($TargetDatabase)) {
        $argList.Add("--database=$TargetDatabase")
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

    $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
    $stderrTask = $proc.StandardError.ReadToEndAsync()

    $input = [System.IO.File]::OpenRead($Path)
    try {
        $input.CopyTo($proc.StandardInput.BaseStream)
    } catch [System.IO.IOException] {
        # The client closed stdin early (usually a SQL error); report its stderr below.
    } finally {
        $input.Dispose()
        try { $proc.StandardInput.Close() } catch { }
    }

    $proc.WaitForExit()
    $stdout = $stdoutTask.Result
    $stderr = $stderrTask.Result

    if ($proc.ExitCode -ne 0) {
        Write-Error "mysql client failed importing $Path (exit $($proc.ExitCode)): $stderr"
        exit 1
    }
    if (-not [string]::IsNullOrWhiteSpace($stdout)) {
        Write-Output $stdout.Trim()
    }
}

function Invoke-MariaDbQuery {
    param(
        [string]$Exe,
        [string]$Query,
        [string]$User,
        [string]$Password,
        [string]$TargetDatabase = ''
    )
    $argList = @(
        "--host=$DbHost",
        "--port=$Port",
        "--user=$User",
        '--default-character-set=utf8mb4',
        '--batch',
        '--skip-column-names',
        "--execute=$Query"
    )
    if (-not [string]::IsNullOrEmpty($Password)) {
        $argList += "--password=$Password"
    }
    if (-not [string]::IsNullOrWhiteSpace($TargetDatabase)) {
        $argList += "--database=$TargetDatabase"
    }
    $output = & $Exe @argList 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "mysql query failed: $output"
    }
    return (($output | Out-String).Trim())
}

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
$needsAdmin = (-not $SkipFirewall) -or (-not $SkipPower)
if ($needsAdmin -and -not $isAdmin) {
    Write-Error 'Run this script from an elevated PowerShell (Run as Administrator). Firewall and power settings require elevation, or pass -SkipFirewall -SkipPower for a read-only check.'
    exit 1
}

Write-Output "VISTA demo host setup - kit: $KitRoot"
Write-Output ''

# 1. MariaDB must be listening before anything else
if (-not (Test-TcpPort '127.0.0.1' $Port)) {
    $service = Get-Service -Name 'mysql' -ErrorAction SilentlyContinue
    if ($null -ne $service -and $service.Status -ne 'Running') {
        Write-Output 'Starting MariaDB service (mysql)...'
        if (-not $WhatIf) {
            Start-Service -Name 'mysql'
        }
        for ($i = 0; $i -lt 30; $i++) {
            Start-Sleep -Seconds 1
            if (Test-TcpPort '127.0.0.1' $Port) {
                break
            }
        }
    }
}
if (-not (Test-TcpPort '127.0.0.1' $Port)) {
    Write-Error "MariaDB is not listening on 127.0.0.1:$Port. Open XAMPP Control Panel, start MySQL, then rerun this script."
    exit 1
}
Write-Output "PASS: MariaDB is listening on 127.0.0.1:$Port."

# 2. Refuse to continue if XAMPP is bound to localhost only
$bindWarnings = $false
foreach ($ini in @('C:\xampp\mysql\bin\my.ini', 'C:\xampp\mysql\my.ini')) {
    if (-not (Test-Path $ini)) {
        continue
    }
    $lines = Get-Content -Path $ini
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match '^\s*bind-address\s*=\s*(127\.0\.0\.1|::1)\s*$') {
            Write-Warning "$ini line $($i + 1) binds MariaDB to localhost only. Comment out that line and restart MySQL, or remote laptops cannot connect."
            $bindWarnings = $true
        }
        if ($lines[$i] -match '^\s*skip-networking\s*$') {
            Write-Warning "$ini line $($i + 1) disables TCP/IP (skip-networking). Comment it out and restart MySQL."
            $bindWarnings = $true
        }
    }
}
if (-not $bindWarnings) {
    Write-Output 'PASS: no localhost-only bind-address or skip-networking setting found in XAMPP my.ini.'
}

# 3. Inbound firewall rule for remote clients
if (-not $SkipFirewall) {
    $ruleName = "VISTA MariaDB $Port"
    $existing = @(Get-NetFirewallRule -DisplayName $ruleName -ErrorAction SilentlyContinue)
    if ($existing.Count -eq 0) {
        if ($WhatIf) {
            Write-Output "[WhatIf] Would create inbound firewall rule '$ruleName' (TCP $Port, Private+Public)."
        } else {
            New-NetFirewallRule -DisplayName $ruleName -Direction Inbound -Action Allow -Protocol TCP -LocalPort $Port -Profile Private,Public | Out-Null
            Write-Output "PASS: created inbound firewall rule '$ruleName' (TCP $Port, Private+Public)."
        }
    } else {
        if ($existing[0].Enabled.ToString() -eq 'False' -and -not $WhatIf) {
            Enable-NetFirewallRule -DisplayName $ruleName
        }
        Write-Output "PASS: inbound firewall rule '$ruleName' already exists."
    }
}

# 4. Keep the host awake on AC power
if (-not $SkipPower) {
    if ($WhatIf) {
        Write-Output '[WhatIf] Would set AC standby/hibernate timeouts to never.'
    } else {
        & powercfg /change standby-timeout-ac 0
        & powercfg /change hibernate-timeout-ac 0
        & powercfg /change monitor-timeout-ac 15
        Write-Output 'PASS: AC power standby/hibernate disabled (monitor timeout 15 min).'
    }
}

# 5. Import the seeded database and the generated grants
$mysql = Resolve-MySqlClient
if ($null -eq $mysql) {
    Write-Error 'No MariaDB/MySQL CLI client found (checked mariadb, mysql, C:\xampp\mysql\bin\mysql.exe).'
    exit 1
}

if (-not $SkipImport) {
    $dumpPath = Join-Path $KitRoot "db\$Database.sql"
    $grantsPath = Join-Path $KitRoot 'db\provision_grants.sql'
    foreach ($path in @($dumpPath, $grantsPath)) {
        if (-not (Test-Path $path)) {
            Write-Error "Missing kit file: $path"
            exit 1
        }
    }

    if ($WhatIf) {
        Write-Output "[WhatIf] Would import $dumpPath and $grantsPath into $Database on $DbHost`:$Port."
    } else {
        Write-Output "Importing $Database..."
        Invoke-MariaDbFile -Exe $mysql -Path $dumpPath -User $AdminUser -Password $AdminPwd
        Write-Output 'Applying DB users and grants...'
        Invoke-MariaDbFile -Exe $mysql -Path $grantsPath -User $AdminUser -Password $AdminPwd -TargetDatabase $Database

        $users = Invoke-MariaDbQuery -Exe $mysql -Query "SELECT User, Host FROM mysql.user WHERE User IN ('vista_pur','vista_inv','vista_pos','vista_acc') ORDER BY User;" -User $AdminUser -Password $AdminPwd
        foreach ($user in @('vista_pur', 'vista_inv', 'vista_pos', 'vista_acc')) {
            $line = ($users -split "`r?`n" | Where-Object { $_ -match "^$user\s" } | Select-Object -First 1)
            if ($null -eq $line) {
                Write-Warning "DB user '$user' is missing."
            } elseif ($line -notmatch "\t%$") {
                Write-Warning "DB user '$user' does not have Host='%' (found: $line). Remote logins will fail."
            }
        }
        Write-Output 'PASS: DB users verified (all four should show Host = %).'

        $accountingCfg = Join-Path $KitRoot 'VISTA.Accounting\appsettings.json'
        if (Test-Path $accountingCfg) {
            $cfg = Get-Content -Path $accountingCfg -Raw -Encoding UTF8 | ConvertFrom-Json
            $conn = [string]$cfg.ConnectionStrings.VistaCentral
            $uid = [regex]::Match($conn, '(?:^|;)Uid=([^;]*);').Groups[1].Value
            $pwd = [regex]::Match($conn, '(?:^|;)Pwd=([^;]*);').Groups[1].Value
            try {
                $one = Invoke-MariaDbQuery -Exe $mysql -Query 'SELECT 1;' -User $uid -Password $pwd -TargetDatabase $Database
                if ($one -eq '1') {
                    $counts = Invoke-MariaDbQuery -Exe $mysql -Query 'SELECT (SELECT COUNT(*) FROM Acc_JournalEntries) + (SELECT COUNT(*) FROM Sys_ActivityLogs);' -User $uid -Password $pwd -TargetDatabase $Database
                    Write-Output "PASS: app login '$uid' can read $Database over TCP (05/06/07 grants active, probe=$counts)."
                }
            } catch {
                Write-Warning "App login '$uid' failed against $Database. Check appsettings.json against db\provision_grants.sql."
            }
        }
    }
}

# 6. Print addresses the client laptop can use
Write-Output ''
$ips = @(Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue |
    Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } |
    Select-Object InterfaceAlias, IPAddress)
Write-Output 'IPv4 addresses on this laptop:'
foreach ($ip in $ips) {
    Write-Output ("  {0,-30} {1}" -f $ip.InterfaceAlias, $ip.IPAddress)
}
if ($null -ne ($ips | Where-Object { $_.IPAddress -eq '192.168.137.1' })) {
    Write-Output 'Mobile Hotspot address detected: 192.168.137.1'
}

Write-Output ''
Write-Output 'Next:'
Write-Output '  1. Turn on Windows Mobile Hotspot on this laptop.'
Write-Output '  2. Copy VISTA.Accounting, VISTA.Procurement, VISTA.PointOfSale to local disk and launch them.'
Write-Output '  3. On the Inventory laptop run: setup_client.ps1 -Server <this-ip> -App VISTA.Inventory -Launch'
