param(
    [string]$HostIp = '192.168.100.14',
    [string]$HostUser = 'DepEd',
    [string]$HostName = 'LAPTOP-329J1C6D',
    [string]$HostAlias = 'vista-host',
    [string]$HostRepoPath = 'C:\dev\Agri_ERP_Accounting',
    [string]$HostWorkRoot = 'C:\VISTA_Host',
    [int]$DbPort = 3306,
    [string]$QaAdminPwd = '',
    [switch]$KeepLocalXampp
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$repoRoot = Get-VistaRepoRoot
$profilePath = Get-VistaHostProfilePath

# 1. Generate dedicated Ed25519 SSH key pair if missing
$sshDir = Join-Path $env:USERPROFILE '.ssh'
if (-not (Test-Path $sshDir)) {
    New-Item -ItemType Directory -Path $sshDir -Force | Out-Null
}
$keyPath = Join-Path $sshDir 'vista_host_ed25519'
$pubKeyPath = "$keyPath.pub"

if (-not (Test-Path $keyPath)) {
    $sshKeygen = Resolve-SshExecutable -Name 'ssh-keygen'
    Write-Output "Generating dedicated Ed25519 SSH key at $keyPath..."
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $sshKeygen
    $psi.Arguments = Format-ProcessArguments -ArgList @('-t', 'ed25519', '-N', '', '-C', 'vista-antigravity-client', '-f', $keyPath)
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $proc = [System.Diagnostics.Process]::Start($psi)
    $proc.WaitForExit()
    if ($proc.ExitCode -ne 0) {
        throw "ssh-keygen failed with exit code $($proc.ExitCode)"
    }
} else {
    Write-Output "Reusing existing SSH key at $keyPath."
}
if (-not (Test-Path $pubKeyPath)) {
    throw "Missing public key at $pubKeyPath"
}
$pubKey = ([System.IO.File]::ReadAllText($pubKeyPath, $utf8NoBom)).Trim()

# 2. Resolve or generate vista_qa_admin password
if ([string]::IsNullOrWhiteSpace($QaAdminPwd)) {
    if (Test-Path $profilePath) {
        $existingProfile = ([System.IO.File]::ReadAllText($profilePath, $utf8NoBom)) | ConvertFrom-Json
        if ($null -ne $existingProfile.qaAdminPwd -and -not [string]::IsNullOrWhiteSpace([string]$existingProfile.qaAdminPwd)) {
            $QaAdminPwd = [string]$existingProfile.qaAdminPwd
        }
    }
}
if ([string]::IsNullOrWhiteSpace($QaAdminPwd)) {
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes = New-Object byte[] 24
    $rng.GetBytes($bytes)
    $alphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#%^*'
    $chars = for ($i = 0; $i -lt $bytes.Length; $i++) {
        $alphabet[$bytes[$i] % $alphabet.Length]
    }
    $QaAdminPwd = -join $chars
}

# 3. Write gitignored host_profile.local.json
$profileObj = [ordered]@{
    hostAlias    = $HostAlias
    hostIp       = $HostIp
    hostName     = $HostName
    hostUser     = $HostUser
    sshKeyPath   = $keyPath
    hostRepoPath = $HostRepoPath
    hostWorkRoot = $HostWorkRoot
    dbPort       = $DbPort
    qaAdminUser  = 'vista_qa_admin'
    qaAdminPwd   = $QaAdminPwd
}
Save-VistaHostProfile -Profile $profileObj -ProfilePath $profilePath
Write-Output "PASS: Saved gitignored host profile to $profilePath."

# 4. Update ~/.ssh/config
Update-ClientSshConfig -HostAlias $HostAlias -HostIp $HostIp -HostUser $HostUser -SshKeyPath $keyPath
Write-Output "PASS: Updated $sshDir\config with Host '$HostAlias' -> ${HostUser}@${HostIp}."

# 5. Configure Git remote 'host' using SCP-style SSH path (avoids leading slash on Windows drive letters)
$repoUriPath = $HostRepoPath.Replace('\', '/')
$gitRemoteUrl = "${HostAlias}:$repoUriPath"
$existingRemotes = @(& git -C $repoRoot remote)
if ($existingRemotes -contains 'host') {
    & git -C $repoRoot remote set-url host $gitRemoteUrl
} else {
    & git -C $repoRoot remote add host $gitRemoteUrl
}
Write-Output "PASS: Git remote 'host' configured -> $gitRemoteUrl"

# 6. Stop & disable local XAMPP/MariaDB on this client laptop
if (-not $KeepLocalXampp) {
    $mysqldProcs = @(Get-Process -Name 'mysqld' -ErrorAction SilentlyContinue)
    foreach ($p in $mysqldProcs) {
        Write-Output "Stopping local mysqld.exe (PID=$($p.Id))..."
        Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
    }
    $localDbSvcs = @(Get-Service *mysql*,*maria* -ErrorAction SilentlyContinue)
    foreach ($svc in $localDbSvcs) {
        if ($svc.Status -eq 'Running') {
            Stop-Service -Name $svc.Name -Force -ErrorAction SilentlyContinue
        }
        try {
            Set-Service -Name $svc.Name -StartupType Disabled -ErrorAction Stop
        } catch {
            Write-Warning "Could not set service '$($svc.Name)' StartupType to Disabled (non-elevated shell). Stop-Process completed."
        }
    }
    $stillListening = Get-NetTCPConnection -LocalPort $DbPort -State Listen -ErrorAction SilentlyContinue
    if ($null -eq $stillListening) {
        Write-Output "PASS: Local port $DbPort is stopped/closed on this client laptop."
    } else {
        Write-Warning "Port $DbPort is still listening locally on this client laptop."
    }
}

# 7. Print compact Step 0 OpenSSH enablement snippet for LAPTOP-329J1C6D
Write-Output ''
Write-Output '=== STEP 0: Paste this ONCE in an Elevated PowerShell (Run as Administrator) on LAPTOP-329J1C6D ==='
Write-Output ''
$snippet = @"
winget install --id Microsoft.OpenSSH.Preview --source winget --exact --silent --accept-package-agreements --accept-source-agreements
Set-Service sshd -StartupType Automatic; Start-Service sshd
New-Item -Path 'HKLM:\SOFTWARE\OpenSSH' -Force | Out-Null
New-ItemProperty -Path 'HKLM:\SOFTWARE\OpenSSH' -Name DefaultShell -Value 'C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe' -PropertyType String -Force | Out-Null
New-Item -ItemType Directory -Path 'C:\ProgramData\ssh' -Force | Out-Null
[System.IO.File]::WriteAllText('C:\ProgramData\ssh\administrators_authorized_keys', "$pubKey`n", [System.Text.UTF8Encoding]::new(`$false))
icacls 'C:\ProgramData\ssh\administrators_authorized_keys' /inheritance:r /grant 'Administrators:F' /grant 'SYSTEM:F' | Out-Null
if (-not (Get-NetFirewallRule -DisplayName 'VISTA OpenSSH 22' -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -DisplayName 'VISTA OpenSSH 22' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 22 -Profile Private,Public | Out-Null
}
Restart-Service sshd; Write-Output 'READY: OpenSSH enabled for Antigravity!'
"@
Write-Output $snippet
Write-Output ''
Write-Output 'Once LAPTOP-329J1C6D prints READY, Antigravity can push and run bootstrap_host.ps1 remotely over SSH.'
exit 0
