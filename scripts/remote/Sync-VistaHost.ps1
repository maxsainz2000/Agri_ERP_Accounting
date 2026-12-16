param(
    [string]$Branch = '',
    [switch]$SyncHostAppSettings,
    [switch]$BuildHost,
    [switch]$DeployUiaCli,
    [switch]$ForcePush
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$repoRoot = Get-VistaRepoRoot
$profile = Get-VistaHostProfile
$hostRepo = [string]$profile.hostRepoPath
$hostWorkRoot = [string]$profile.hostWorkRoot

if ([string]::IsNullOrWhiteSpace($Branch)) {
    $Branch = (& git -C $repoRoot rev-parse --abbrev-ref HEAD).Trim()
}
if ([string]::IsNullOrWhiteSpace($Branch) -or $Branch -eq 'HEAD') {
    Write-Error 'Detached HEAD detected. Specify -Branch explicitly or checkout a branch.'
    exit 1
}

$localHead = (& git -C $repoRoot rev-parse HEAD).Trim()
$pushArgs = @('-C', $repoRoot, 'push')
if ($ForcePush) {
    $pushArgs += '--force'
}
$pushArgs += @('host', $Branch)

Write-Output "Pushing branch '$Branch' ($($localHead.Substring(0, 7))) to remote 'host'..."
& git @pushArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "git push host $Branch failed with exit code $LASTEXITCODE."
    exit 1
}

$verifyScript = @"
`$ErrorActionPreference = 'Continue'
`$curBranch = (git -C '$hostRepo' rev-parse --abbrev-ref HEAD 2>`$null).Trim()
if (`$curBranch -ne '$Branch') {
    git -C '$hostRepo' checkout '$Branch' --quiet
    if (`$LASTEXITCODE -ne 0) { exit `$LASTEXITCODE }
}
`$remoteHead = (git -C '$hostRepo' rev-parse HEAD).Trim()
if (`$LASTEXITCODE -ne 0) { exit `$LASTEXITCODE }
Write-Output `$remoteHead
"@
$res = Invoke-VistaHostSsh -Profile $profile -ScriptText $verifyScript -ThrowOnError
$remoteHead = $res.StdOut.Trim()
if ($remoteHead -ne $localHead) {
    Write-Error "Host HEAD ($remoteHead) does not match local HEAD ($localHead) after push."
    exit 1
}
Write-Output "PASS: Host repo '$hostRepo' synced at $remoteHead ($Branch)."

if ($SyncHostAppSettings) {
    $modules = @('VISTA.Procurement', 'VISTA.Inventory', 'VISTA.PointOfSale', 'VISTA.Accounting')
    $tmpDir = Join-Path $env:TEMP 'vista_host_appsettings'
    if (Test-Path $tmpDir) {
        Remove-Item -Path $tmpDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $tmpDir -Force | Out-Null

    try {
        foreach ($mod in $modules) {
            $localCfg = Join-Path $repoRoot "src\$mod\$mod\appsettings.json"
            if (-not (Test-Path $localCfg)) {
                Write-Warning "Skipping missing local config: $localCfg"
                continue
            }
            $text = [System.IO.File]::ReadAllText($localCfg, $utf8NoBom)
            $hostText = ([regex]'Server=[^;]+;').Replace($text, 'Server=127.0.0.1;', 1)
            $null = $hostText | ConvertFrom-Json
            $stagedCfg = Join-Path $tmpDir "$mod.appsettings.json"
            [System.IO.File]::WriteAllText($stagedCfg, $hostText, $utf8NoBom)

            $remoteCfg = "$hostRepo/src/$mod/$mod/appsettings.json"
            Copy-ToVistaHost -Profile $profile -LocalPath $stagedCfg -RemotePath $remoteCfg
            Write-Output "PASS: Synced 127.0.0.1 F5 config -> $remoteCfg"
        }
    } finally {
        if (Test-Path $tmpDir) {
            Remove-Item -Path $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
}

if ($BuildHost) {
    Write-Output 'Running Release build_all.ps1 on host...'
    $buildScript = "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$hostRepo\scripts\build_all.ps1`"; exit `$LASTEXITCODE"
    $buildRes = Invoke-VistaHostSsh -Profile $profile -ScriptText $buildScript -TimeoutSeconds 300 -ThrowOnError
    Write-Output $buildRes.StdOut.TrimEnd()
}

if ($DeployUiaCli) {
    $uiaProj = Join-Path $repoRoot 'tools\vista-uia-cli\VistaUiaCli.csproj'
    if (-not (Test-Path $uiaProj)) {
        Write-Error "Missing tools/vista-uia-cli/VistaUiaCli.csproj"
        exit 1
    }
    Write-Output 'Building vista-uia-cli (Release) locally...'
    & dotnet build $uiaProj -c Release --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Error 'Failed to build vista-uia-cli.'
        exit 1
    }
    $localBin = Join-Path $repoRoot 'tools\vista-uia-cli\bin\Release\net10.0-windows'
    $remoteTools = "$hostWorkRoot/tools/vista-uia-cli"
    $prepCmd = "New-Item -ItemType Directory -Path '$hostWorkRoot\tools\vista-uia-cli' -Force | Out-Null"
    [void](Invoke-VistaHostSsh -Profile $profile -ScriptText $prepCmd -ThrowOnError)

    $archivePath = Join-Path $env:TEMP 'vista-uia-cli.tar'
    if (Test-Path $archivePath) { Remove-Item $archivePath -Force }
    & tar -cf $archivePath -C $localBin .
    if ($LASTEXITCODE -ne 0) {
        Write-Error 'Failed to archive vista-uia-cli.'
        exit 1
    }
    try {
        Copy-ToVistaHost -Profile $profile -LocalPath $archivePath -RemotePath "$hostWorkRoot/tools/vista-uia-cli.tar"
        $extractCmd = @"
`$ErrorActionPreference = 'Stop'
& tar -xf '$hostWorkRoot\tools\vista-uia-cli.tar' -C '$hostWorkRoot\tools\vista-uia-cli'
Remove-Item -Path '$hostWorkRoot\tools\vista-uia-cli.tar' -Force -ErrorAction SilentlyContinue
Write-Output 'PASS: Deployed vista-uia-cli to $remoteTools'
"@
        $extRes = Invoke-VistaHostSsh -Profile $profile -ScriptText $extractCmd -ThrowOnError
        Write-Output $extRes.StdOut.Trim()
    } finally {
        if (Test-Path $archivePath) { Remove-Item $archivePath -Force -ErrorAction SilentlyContinue }
    }
}

exit 0
