param(
    [Parameter(Mandatory = $true)]
    [string]$Server,
    [ValidateSet('VISTA.Procurement', 'VISTA.Inventory', 'VISTA.PointOfSale', 'VISTA.Accounting')]
    [string]$App = 'VISTA.Inventory',
    [string]$KitRoot = '',
    [int]$Port = 3306,
    [switch]$Launch,
    [switch]$WhatIf
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

if ([string]::IsNullOrWhiteSpace($KitRoot)) {
    $KitRoot = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($KitRoot)) {
        $KitRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
    }
}

if ($Server -notmatch '^[A-Za-z0-9]([A-Za-z0-9\.\-]{0,62})$') {
    Write-Error "Invalid -Server value '$Server'. Use the host laptop's IPv4 address (for example 192.168.137.1)."
    exit 1
}

$appDir = Join-Path $KitRoot $App
$cfgPath = Join-Path $appDir 'appsettings.json'
if (-not (Test-Path $cfgPath)) {
    Write-Error "Missing $cfgPath. Pass -KitRoot pointing at the folder that contains the VISTA.* app folders."
    exit 1
}

$text = [System.IO.File]::ReadAllText($cfgPath, $utf8NoBom)
if ($text -notmatch 'Server=[^;]+;') {
    Write-Error "No Server= token found in $cfgPath."
    exit 1
}

$updated = ([regex]'Server=[^;]+;').Replace($text, "Server=$Server;", 1)
try {
    $null = $updated | ConvertFrom-Json
} catch {
    Write-Error "The edited appsettings.json would not be valid JSON: $_"
    exit 1
}

if ($WhatIf) {
    Write-Output "[WhatIf] Would set Server=$Server in $cfgPath"
} else {
    $backupPath = "$cfgPath.bak"
    if (-not (Test-Path $backupPath)) {
        Copy-Item -Path $cfgPath -Destination $backupPath
    }
    [System.IO.File]::WriteAllText($cfgPath, $updated, $utf8NoBom)
    Write-Output "PASS: $cfgPath now points at ${Server}:$Port."
}

$reachable = $false
$tcp = [System.Net.Sockets.TcpClient]::new()
try {
    $iar = $tcp.BeginConnect($Server, $Port, $null, $null)
    if ($iar.AsyncWaitHandle.WaitOne(4000)) {
        $tcp.EndConnect($iar)
        $reachable = $true
    }
} catch {
    $reachable = $false
} finally {
    $tcp.Close()
}

if ($reachable) {
    Write-Output "PASS: TCP ${Server}:$Port is reachable."
} else {
    Write-Warning "Cannot reach ${Server}:$Port. Check that both laptops are on the same hotspot, that setup_host.ps1 opened TCP $Port, and that -Server matches the host's current ipconfig address."
    exit 1
}

if ($Launch) {
    $exePath = Join-Path $appDir "$App.exe"
    if (-not (Test-Path $exePath)) {
        Write-Error "Missing executable: $exePath"
        exit 1
    }
    if (-not $WhatIf) {
        Start-Process -FilePath $exePath
        Write-Output "Launched $exePath"
    }
}
