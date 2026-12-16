[CmdletBinding()]
param(
    [string[]]$UiaArgs = @(),
    [ValidateSet('', 'VISTA.Procurement', 'VISTA.Inventory', 'VISTA.PointOfSale', 'VISTA.Accounting')]
    [string]$LaunchApp = '',
    [string]$LaunchExePath = '',
    [string]$Command = '',
    [string]$PullScreenshot = '',
    [int]$TimeoutSeconds = 45
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$repoRoot = Get-VistaRepoRoot
$profile = Get-VistaHostProfile
$hostWorkRoot = [string]$profile.hostWorkRoot
$hostRepo = [string]$profile.hostRepoPath

# 1. Verify an active interactive desktop session exists on the host
$sessCheck = Invoke-VistaHostSsh -Profile $profile -ScriptText "query user 2>&1"
if ($sessCheck.StdOut -notmatch 'Active') {
    Write-Warning "No active desktop session detected on $($profile.hostName). Interactive GUI automation requires $($profile.hostUser) to be logged in and unlocked."
    Write-Output $sessCheck.StdOut
    exit 1
}

# 2. Build job payload
$jobId = [guid]::NewGuid().ToString('N')
$jobObj = $null
if ($UiaArgs.Count -gt 0) {
    $jobObj = [ordered]@{
        jobId   = $jobId
        kind    = 'uia'
        cliPath = "$hostWorkRoot\tools\vista-uia-cli\vista-uia-cli.exe"
        args    = $UiaArgs
    }
} elseif (-not [string]::IsNullOrWhiteSpace($LaunchExePath)) {
    $jobObj = [ordered]@{
        jobId   = $jobId
        kind    = 'launch'
        exePath = $LaunchExePath
    }
} elseif (-not [string]::IsNullOrWhiteSpace($LaunchApp)) {
    $stagedExe = "$hostWorkRoot\stage\$LaunchApp\$LaunchApp.exe"
    $releaseExe = "$hostRepo\src\$LaunchApp\$LaunchApp\bin\Release\net10.0-windows\$LaunchApp.exe"
    $resolveExeScript = @"
if (Test-Path '$stagedExe') { Write-Output '$stagedExe' }
elseif (Test-Path '$releaseExe') { Write-Output '$releaseExe' }
else { throw 'No built executable found in stage or Release bin for $LaunchApp.' }
"@
    $exeRes = Invoke-VistaHostSsh -Profile $profile -ScriptText $resolveExeScript -ThrowOnError
    $exePath = $exeRes.StdOut.Trim()
    $jobObj = [ordered]@{
        jobId   = $jobId
        kind    = 'launch'
        exePath = $exePath
    }
} elseif (-not [string]::IsNullOrWhiteSpace($Command)) {
    $jobObj = [ordered]@{
        jobId   = $jobId
        kind    = 'command'
        command = $Command
    }
} else {
    Write-Error 'Specify -UiaArgs, -LaunchApp, or -Command.'
    exit 1
}

$jobJson = $jobObj | ConvertTo-Json -Depth 5
$b64Job = [Convert]::ToBase64String($utf8NoBom.GetBytes($jobJson))

$dispatchScript = @"
`$ErrorActionPreference = 'Stop'
`$bridgeDir = '$hostWorkRoot\bridge'
`$jobPath = Join-Path `$bridgeDir 'job.json'
`$resultPath = Join-Path `$bridgeDir 'result.json'
if (Test-Path `$resultPath) { Remove-Item -Path `$resultPath -Force }
Stop-ScheduledTask -TaskName 'VISTA_GuiBridge' -ErrorAction SilentlyContinue
`$jsonText = [System.Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('$b64Job'))
[System.IO.File]::WriteAllText(`$jobPath, `$jsonText, [System.Text.UTF8Encoding]::new(`$false))
& schtasks /run /tn 'VISTA_GuiBridge' | Out-Null
if (`$LASTEXITCODE -ne 0) { throw "Failed to trigger VISTA_GuiBridge (exit `$LASTEXITCODE)." }
"@
[void](Invoke-VistaHostSsh -Profile $profile -ScriptText $dispatchScript -ThrowOnError)

# 3. Poll for matching jobId result
$pollScript = @"
`$ErrorActionPreference = 'Stop'
`$resultPath = '$hostWorkRoot\bridge\result.json'
`$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
while ((Get-Date) -lt `$deadline) {
    if (Test-Path `$resultPath) {
        try {
            `$raw = [System.IO.File]::ReadAllText(`$resultPath, [System.Text.UTF8Encoding]::new(`$false))
            `$parsed = `$raw | ConvertFrom-Json
            if (`$parsed.jobId -eq '$jobId') {
                Write-Output `$raw
                exit 0
            }
        } catch {
            # Retry if still flushing
        }
    }
    Start-Sleep -Milliseconds 300
}
Write-Error "Timed out waiting for VISTA_GuiBridge result (jobId=$jobId)."
exit 1
"@
$pollRes = Invoke-VistaHostSsh -Profile $profile -ScriptText $pollScript -TimeoutSeconds ($TimeoutSeconds + 15) -ThrowOnError
$resultObj = $pollRes.StdOut | ConvertFrom-Json

if (-not [string]::IsNullOrWhiteSpace([string]$resultObj.stdout)) {
    Write-Output ([string]$resultObj.stdout).TrimEnd()
}
if (-not [string]::IsNullOrWhiteSpace([string]$resultObj.stderr)) {
    Write-Error ([string]$resultObj.stderr).TrimEnd()
}

if (-not [string]::IsNullOrWhiteSpace($PullScreenshot)) {
    $capDir = Join-Path $repoRoot 'artifacts\remote-captures'
    if (-not (Test-Path $capDir)) {
        New-Item -ItemType Directory -Path $capDir -Force | Out-Null
    }
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $fileName = [System.IO.Path]::GetFileName($PullScreenshot)
    $localOut = Join-Path $capDir "${stamp}_${fileName}"
    Copy-FromVistaHost -Profile $profile -RemotePath $PullScreenshot -LocalPath $localOut
    Write-Output "PASS: Pulled screenshot -> $localOut"
}

exit ([int]$resultObj.exitCode)
