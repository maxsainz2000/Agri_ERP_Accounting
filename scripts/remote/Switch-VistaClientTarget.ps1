param(
    [string]$HostIp = '',
    [int]$Port = 0,
    [switch]$SkipProbe
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$repoRoot = Get-VistaRepoRoot
$profile = Get-VistaHostProfile

$targetIp = if (-not [string]::IsNullOrWhiteSpace($HostIp)) { $HostIp.Trim() } else { [string]$profile.hostIp }
$targetPort = if ($Port -gt 0) { $Port } else { [int]$profile.dbPort }

if ($targetIp -notmatch '^[A-Za-z0-9]([A-Za-z0-9\.\-]{0,62})$') {
    Write-Error "Invalid -HostIp '$targetIp'."
    exit 1
}

$profileChanged = $false
if ($targetIp -ne [string]$profile.hostIp) {
    $profile.hostIp = $targetIp
    $profileChanged = $true
}
if ($targetPort -ne [int]$profile.dbPort) {
    $profile.dbPort = $targetPort
    $profileChanged = $true
}
if ($profileChanged) {
    Save-VistaHostProfile -Profile $profile
    Update-ClientSshConfig -HostAlias ([string]$profile.hostAlias) -HostIp $targetIp -HostUser ([string]$profile.hostUser) -SshKeyPath ([string]$profile.sshKeyPath)
    Write-Output "PASS: Updated host_profile.local.json and ~/.ssh/config -> ${targetIp}:${targetPort}."
}

$modules = @('VISTA.Procurement', 'VISTA.Inventory', 'VISTA.PointOfSale', 'VISTA.Accounting')
foreach ($mod in $modules) {
    $cfgPath = Join-Path $repoRoot "src\$mod\$mod\appsettings.json"
    if (-not (Test-Path $cfgPath)) {
        Write-Warning "Skipping missing $cfgPath"
        continue
    }
    $text = [System.IO.File]::ReadAllText($cfgPath, $utf8NoBom)
    if ($text -notmatch 'Server=[^;]+;') {
        Write-Error "No Server= token found in $cfgPath."
        exit 1
    }
    $updated = ([regex]'Server=[^;]+;').Replace($text, "Server=$targetIp;", 1)
    if ($updated -match 'Port=\d+;') {
        $updated = ([regex]'Port=\d+;').Replace($updated, "Port=$targetPort;", 1)
    }
    $null = $updated | ConvertFrom-Json
    [System.IO.File]::WriteAllText($cfgPath, $updated, $utf8NoBom)
    Write-Output "PASS: $mod appsettings.json -> ${targetIp}:${targetPort}"
}

if (-not $SkipProbe) {
    $tcp = [System.Net.Sockets.TcpClient]::new()
    $reachable = $false
    try {
        $iar = $tcp.BeginConnect($targetIp, $targetPort, $null, $null)
        if ($iar.AsyncWaitHandle.WaitOne(4000)) {
            $tcp.EndConnect($iar)
            $reachable = $true
        }
    } catch {
        $reachable = $false
    } finally {
        $tcp.Close()
    }
    if (-not $reachable) {
        Write-Warning "TCP ${targetIp}:${targetPort} is not reachable. Verify LAPTOP-329J1C6D is awake, on the same Wi-Fi/hotspot, and firewall allows port $targetPort."
        exit 1
    }
    Write-Output "PASS: TCP ${targetIp}:${targetPort} is reachable."
}

exit 0
