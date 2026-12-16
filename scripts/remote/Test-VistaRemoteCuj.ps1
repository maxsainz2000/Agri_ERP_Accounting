param(
    [ValidateSet('Cuj', 'StageQa')]
    [string]$Mode = 'Cuj',
    [switch]$Sync,
    [ValidateSet('clean', 'inv_ready', 'pos_ready_nonvat', 'pos_ready_vat', 'acc_ready')]
    [string]$Fixture = 'clean',
    [switch]$Build,
    [switch]$SkipPasswordRotation
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$repoRoot = Get-VistaRepoRoot
$profile = Get-VistaHostProfile

if ($Sync) {
    & (Join-Path $PSScriptRoot 'Sync-VistaHost.ps1')
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

Write-Output "Provisioning isolated vista_test on $($profile.hostName) ($($profile.hostIp):$($profile.dbPort)) via SSH..."
& (Join-Path $PSScriptRoot 'Invoke-VistaHostDb.ps1') -Action Provision -Database 'vista_test' -Recreate
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

if ($Mode -eq 'Cuj') {
    Write-Output "Running scripts/test_all.ps1 -IncludeCuj -SkipProvision against $($profile.hostIp):$($profile.dbPort)..."
    & (Join-Path $repoRoot 'scripts\test_all.ps1') `
        -IncludeCuj `
        -SkipProvision `
        -DbHost ([string]$profile.hostIp) `
        -Port ([int]$profile.dbPort) `
        -AdminUser ([string]$profile.qaAdminUser) `
        -AdminPwd ([string]$profile.qaAdminPwd)
    exit $LASTEXITCODE
}

$stageArgs = @{
    Fixture       = $Fixture
    SkipProvision = $true
    DbHost        = [string]$profile.hostIp
    Port          = [int]$profile.dbPort
    AdminUser     = [string]$profile.qaAdminUser
    AdminPwd      = [string]$profile.qaAdminPwd
}
if ($Build) { $stageArgs['Build'] = $true }
if ($SkipPasswordRotation) { $stageArgs['SkipPasswordRotation'] = $true }

Write-Output "Staging Release binaries on client against remote vista_test ($($profile.hostIp):$($profile.dbPort), fixture=$Fixture)..."
& (Join-Path $repoRoot 'scripts\qa\stage_qa.ps1') @stageArgs
exit $LASTEXITCODE
