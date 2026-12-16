Set-StrictMode -Version Latest

function Get-VistaRepoRoot {
    return (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
}

function Get-VistaHostProfilePath {
    return (Join-Path $PSScriptRoot 'host_profile.local.json')
}

function Get-VistaHostProfile {
    param(
        [string]$ProfilePath = ''
    )

    if ([string]::IsNullOrWhiteSpace($ProfilePath)) {
        $ProfilePath = Get-VistaHostProfilePath
    }
    if (-not (Test-Path $ProfilePath)) {
        throw "Missing host profile at '$ProfilePath'. Run 'powershell -File scripts/remote/init_client_remote.ps1' first."
    }

    $utf8NoBom = [System.Text.UTF8Encoding]::new($false)
    $raw = [System.IO.File]::ReadAllText($ProfilePath, $utf8NoBom)
    $profile = $raw | ConvertFrom-Json

    $requiredKeys = @(
        'hostAlias',
        'hostIp',
        'hostName',
        'hostUser',
        'sshKeyPath',
        'hostRepoPath',
        'hostWorkRoot',
        'dbPort',
        'qaAdminUser',
        'qaAdminPwd'
    )
    foreach ($key in $requiredKeys) {
        $prop = $profile.PSObject.Properties[$key]
        if ($null -eq $prop -or [string]::IsNullOrWhiteSpace([string]$prop.Value)) {
            throw "Host profile '$ProfilePath' is missing required key '$key'."
        }
    }

    return $profile
}

function Save-VistaHostProfile {
    param(
        [Parameter(Mandatory = $true)]
        $Profile,
        [string]$ProfilePath = ''
    )

    if ([string]::IsNullOrWhiteSpace($ProfilePath)) {
        $ProfilePath = Get-VistaHostProfilePath
    }
    $utf8NoBom = [System.Text.UTF8Encoding]::new($false)
    $json = $Profile | ConvertTo-Json -Depth 5
    [System.IO.File]::WriteAllText($ProfilePath, $json, $utf8NoBom)
}

function ConvertTo-EncodedPsCommand {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ScriptText
    )

    $bytes = [System.Text.Encoding]::Unicode.GetBytes($ScriptText)
    return [Convert]::ToBase64String($bytes)
}

function Resolve-SshExecutable {
    param(
        [ValidateSet('ssh', 'scp', 'ssh-keygen')]
        [string]$Name = 'ssh'
    )

    $cmd = Get-Command $Name -ErrorAction SilentlyContinue
    if ($null -ne $cmd) {
        return $cmd.Source
    }
    $winSsh = Join-Path $env:WINDIR "System32\OpenSSH\$Name.exe"
    if (Test-Path $winSsh) {
        return $winSsh
    }
    throw "Required OpenSSH binary '$Name.exe' was not found."
}

function Format-ProcessArguments {
    param(
        [string[]]$ArgList
    )

    $escaped = foreach ($arg in $ArgList) {
        if ($arg -match '[\s"]') {
            '"' + ($arg -replace '(\\*)"', '$1$1\"' -replace '(\\+)$', '$1$1') + '"'
        } elseif ([string]::IsNullOrEmpty($arg)) {
            '""'
        } else {
            $arg
        }
    }
    return ($escaped -join ' ')
}

function Invoke-VistaHostSsh {
    param(
        [Parameter(Mandatory = $true)]
        $Profile,
        [Parameter(Mandatory = $true)]
        [string]$ScriptText,
        [int]$TimeoutSeconds = 120,
        [switch]$UseDirectEndpoint,
        [switch]$ThrowOnError
    )

    $sshExe = Resolve-SshExecutable -Name 'ssh'
    $encoded = ConvertTo-EncodedPsCommand -ScriptText $ScriptText
    $remoteCmd = "powershell.exe -NoProfile -NonInteractive -OutputFormat Text -ExecutionPolicy Bypass -EncodedCommand $encoded"

    $target = [string]$Profile.hostAlias
    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add('-o')
    $argList.Add('BatchMode=yes')
    $argList.Add('-o')
    $argList.Add('ConnectTimeout=8')
    $argList.Add('-o')
    $argList.Add('StrictHostKeyChecking=accept-new')
    if ($UseDirectEndpoint -or [string]::IsNullOrWhiteSpace($target)) {
        $argList.Add('-i')
        $argList.Add([string]$Profile.sshKeyPath)
        $target = "$($Profile.hostUser)@$($Profile.hostIp)"
    }
    $argList.Add($target)
    $argList.Add($remoteCmd)

    $utf8NoBom = [System.Text.UTF8Encoding]::new($false)
    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $sshExe
    $psi.Arguments = Format-ProcessArguments -ArgList $argList.ToArray()
    $psi.UseShellExecute = $false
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

    if (-not $proc.WaitForExit($TimeoutSeconds * 1000)) {
        try { $proc.Kill() } catch { }
        throw "SSH command timed out after ${TimeoutSeconds}s on target '$target'."
    }

    $stdout = $stdoutTask.Result
    $stderr = $stderrTask.Result

    $result = [pscustomobject]@{
        ExitCode = $proc.ExitCode
        StdOut   = $stdout
        StdErr   = $stderr
        Target   = $target
    }

    if ($ThrowOnError -and $proc.ExitCode -ne 0) {
        $errDetail = if (-not [string]::IsNullOrWhiteSpace($stderr)) { $stderr.Trim() } else { $stdout.Trim() }
        throw "SSH command failed on '$target' (exit $($proc.ExitCode)): $errDetail"
    }

    return $result
}

function Copy-ToVistaHost {
    param(
        [Parameter(Mandatory = $true)]
        $Profile,
        [Parameter(Mandatory = $true)]
        [string]$LocalPath,
        [Parameter(Mandatory = $true)]
        [string]$RemotePath,
        [switch]$Recurse,
        [switch]$UseDirectEndpoint
    )

    if (-not (Test-Path $LocalPath)) {
        throw "Local path not found for SCP upload: $LocalPath"
    }

    $scpExe = Resolve-SshExecutable -Name 'scp'
    $targetHost = [string]$Profile.hostAlias
    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add('-o')
    $argList.Add('BatchMode=yes')
    $argList.Add('-o')
    $argList.Add('ConnectTimeout=8')
    $argList.Add('-o')
    $argList.Add('StrictHostKeyChecking=accept-new')
    if ($Recurse) {
        $argList.Add('-r')
    }
    if ($UseDirectEndpoint -or [string]::IsNullOrWhiteSpace($targetHost)) {
        $argList.Add('-i')
        $argList.Add([string]$Profile.sshKeyPath)
        $targetHost = "$($Profile.hostUser)@$($Profile.hostIp)"
    }
    $normalizedRemote = $RemotePath.Replace('\', '/')
    $argList.Add($LocalPath)
    $argList.Add("${targetHost}:${normalizedRemote}")

    $output = & $scpExe @argList 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "SCP upload failed ('$LocalPath' -> '${targetHost}:${normalizedRemote}'): $($output | Out-String)"
    }
}

function Copy-FromVistaHost {
    param(
        [Parameter(Mandatory = $true)]
        $Profile,
        [Parameter(Mandatory = $true)]
        [string]$RemotePath,
        [Parameter(Mandatory = $true)]
        [string]$LocalPath,
        [switch]$Recurse,
        [switch]$UseDirectEndpoint
    )

    $scpExe = Resolve-SshExecutable -Name 'scp'
    $targetHost = [string]$Profile.hostAlias
    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add('-o')
    $argList.Add('BatchMode=yes')
    $argList.Add('-o')
    $argList.Add('ConnectTimeout=8')
    $argList.Add('-o')
    $argList.Add('StrictHostKeyChecking=accept-new')
    if ($Recurse) {
        $argList.Add('-r')
    }
    if ($UseDirectEndpoint -or [string]::IsNullOrWhiteSpace($targetHost)) {
        $argList.Add('-i')
        $argList.Add([string]$Profile.sshKeyPath)
        $targetHost = "$($Profile.hostUser)@$($Profile.hostIp)"
    }
    $normalizedRemote = $RemotePath.Replace('\', '/')
    $argList.Add("${targetHost}:${normalizedRemote}")
    $argList.Add($LocalPath)

    $output = & $scpExe @argList 2>&1
    if ($LASTEXITCODE -ne 0) {
        throw "SCP download failed ('${targetHost}:${normalizedRemote}' -> '$LocalPath'): $($output | Out-String)"
    }
}

function Update-ClientSshConfig {
    param(
        [Parameter(Mandatory = $true)]
        [string]$HostAlias,
        [Parameter(Mandatory = $true)]
        [string]$HostIp,
        [Parameter(Mandatory = $true)]
        [string]$HostUser,
        [Parameter(Mandatory = $true)]
        [string]$SshKeyPath
    )

    $sshDir = Join-Path $env:USERPROFILE '.ssh'
    if (-not (Test-Path $sshDir)) {
        New-Item -ItemType Directory -Path $sshDir -Force | Out-Null
    }
    $configPath = Join-Path $sshDir 'config'
    $utf8NoBom = [System.Text.UTF8Encoding]::new($false)

    $block = @"
# BEGIN VISTA-HOST
Host $HostAlias
    HostName $HostIp
    User $HostUser
    IdentityFile "$($SshKeyPath.Replace('\', '/'))"
    IdentitiesOnly yes
    StrictHostKeyChecking accept-new
    ServerAliveInterval 30
    ServerAliveCountMax 3
# END VISTA-HOST
"@.Trim()

    if (Test-Path $configPath) {
        $existing = [System.IO.File]::ReadAllText($configPath, $utf8NoBom)
        $pattern = '(?s)# BEGIN VISTA-HOST.*?# END VISTA-HOST'
        if ($existing -match $pattern) {
            $updated = [regex]::Replace($existing, $pattern, $block)
        } elseif ([string]::IsNullOrWhiteSpace($existing)) {
            $updated = $block + "`n"
        } else {
            $updated = $existing.TrimEnd() + "`n`n" + $block + "`n"
        }
    } else {
        $updated = $block + "`n"
    }

    [System.IO.File]::WriteAllText($configPath, $updated, $utf8NoBom)
}
