$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

& (Join-Path $PSScriptRoot 'verify_shared_primitives.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Error "Shared primitives verification failed; aborting build."
    exit 1
}

& (Join-Path $PSScriptRoot 'verify_code_invariants.ps1')
if ($LASTEXITCODE -ne 0) {
    Write-Error "Code invariant verification failed; aborting build."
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
    dotnet build $slnxPath -c Release --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Build failed for $relSlnx"
        exit 1
    }
}

Write-Output "PASS: All 4 VISTA solutions built cleanly in Release configuration."
exit 0
