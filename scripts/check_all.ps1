param(
    [switch]$IncludeUi,
    [switch]$IncludeCuj,
    [switch]$SkipProvision,
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [string]$ClientExe = ''
)

$ErrorActionPreference = 'Stop'

Write-Output '=== [check_all] Gate 1 & 2: Shared Primitives, Code Invariants & Release Builds ==='
$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'build_all.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Host 'FAILED: check_all failed at build_all.ps1 (Gate 1/2).' -ForegroundColor Red
    exit 1
}

Write-Output '=== [check_all] Gate 3: Unit Tests & Coverage Thresholds ==='
$testArgs = @{}
if ($IncludeCuj) {
    $testArgs['IncludeCuj'] = $true
    if ($SkipProvision) { $testArgs['SkipProvision'] = $true }
    $testArgs['DbHost'] = $DbHost
    $testArgs['Port'] = $Port
    $testArgs['AdminUser'] = $AdminUser
    if (-not [string]::IsNullOrEmpty($AdminPwd)) { $testArgs['AdminPwd'] = $AdminPwd }
    if (-not [string]::IsNullOrEmpty($ClientExe)) { $testArgs['ClientExe'] = $ClientExe }
}
$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'test_all.ps1') @testArgs
if ($LASTEXITCODE -ne 0) {
    Write-Host 'FAILED: check_all failed at test_all.ps1 (Gate 3).' -ForegroundColor Red
    exit 1
}

if ($IncludeUi) {
    Write-Output '=== [check_all] Gate 4: UI Preview Batch Audit ==='
    $global:LASTEXITCODE = 0
    & (Join-Path $PSScriptRoot 'preview_ui.ps1')
    if ($LASTEXITCODE -ne 0) {
        Write-Host 'FAILED: check_all failed at preview_ui.ps1 (Gate 4).' -ForegroundColor Red
        exit 1
    }
    Write-Output 'REMINDER: Layer-1 VistaLayoutAuditor passed. UI/layout changes still require scoped Layer-2 Visual Critic sign-off per docs/designs/vista_design_system.md and .agents/skills/vista-winforms-design/SKILL.md.'
}

Write-Output '=== [check_all] Gate 5: Documentation Links & Workspace Hygiene ==='
$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'verify_docs_links.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Host 'FAILED: check_all failed at verify_docs_links.ps1 (Gate 5).' -ForegroundColor Red
    exit 1
}

$uiStatus = if ($IncludeUi) { 'Gate 4 (UI Preview) PASS | ' } else { '' }
$cujStatus = if ($IncludeCuj) { '+ CUJ ' } else { '' }
Write-Output "PASS: check_all.ps1 - Gate 1 (Shared + Invariants) PASS | Gate 2 (Release) PASS | Gate 3 (Tests ${cujStatus}+ Coverage) PASS | ${uiStatus}Gate 5 (Docs) PASS."
exit 0
