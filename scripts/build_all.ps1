$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'verify_shared_primitives.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Host 'FAILED: Shared primitives verification failed; aborting build.' -ForegroundColor Red
    exit 1
}

$global:LASTEXITCODE = 0
& (Join-Path $PSScriptRoot 'verify_code_invariants.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Host 'FAILED: Code invariant verification failed; aborting build.' -ForegroundColor Red
    exit 1
}

$solutions = @(
    'src\VISTA.Procurement\VISTA.Procurement.slnx',
    'src\VISTA.Inventory\VISTA.Inventory.slnx',
    'src\VISTA.PointOfSale\VISTA.PointOfSale.slnx',
    'src\VISTA.Accounting\VISTA.Accounting.slnx'
)

foreach ($relSlnx in $solutions) {
    $slnxPath = Join-Path $repoRoot $relSlnx
    Write-Output "=== Building $relSlnx (Release) ==="
    $global:LASTEXITCODE = 0
    dotnet build $slnxPath -c Release --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Host "FAILED: Build failed for $relSlnx" -ForegroundColor Red
        exit 1
    }
}

Write-Output 'PASS: All 4 VISTA solutions built cleanly in Release configuration.'
exit 0
