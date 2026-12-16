param(
    [switch]$IncludeCuj,
    [switch]$SkipProvision,
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [string]$ClientExe = ''
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

$modules = @(
    'VISTA.Procurement',
    'VISTA.Inventory',
    'VISTA.PointOfSale',
    'VISTA.Accounting'
)

$pureSharedCoveredClasses = @(
    'ManilaBusinessClock',
    'MySqlReaderExtensions',
    'DeadlockRetryHelper',
    'DatabaseConstraintHelper',
    'Argon2PasswordHasher',
    'SessionContext',
    'SessionWriteGuard',
    'VistaDpiHelper',
    'GlAccountCodes',
    'JournalPostingBuilder',
    'ReportDocumentSpec',
    'ReportPdfResult',
    'VistaA4ReportTemplate',
    'NotificationItemDto'
)

function Test-CoberturaGate([string]$coveragePath, [string]$moduleName) {
    [xml]$cov = Get-Content -Path $coveragePath -Raw
    $classes = @($cov.SelectNodes("//class"))
    $failures = [System.Collections.Generic.List[string]]::new()

    foreach ($cls in $classes) {
        $name = $cls.GetAttribute('name')
        $branchRate = [double]$cls.GetAttribute('branch-rate')
        $lineRate = [double]$cls.GetAttribute('line-rate')

        # Calculators / VatCalculator: >= 90% branch coverage
        if ($name -match 'VatCalculator$' -or $name -match '\.Calculators\.') {
            if ($branchRate -lt 0.90) {
                $failures.Add("${moduleName}: $name branch coverage $([math]::Round($branchRate * 100, 2))% < 90%")
            }
        }

        # Pure/mockable Shared helpers + Phase 2 Services: >= 85% line/statement coverage
        $isPureShared = $false
        foreach ($sc in $pureSharedCoveredClasses) {
            if ($name -match "(^|\.)${sc}$") {
                $isPureShared = $true
                break
            }
        }
        $isService = ($name -match '\.Services\.')
        if ($isPureShared -or $isService) {
            if ($lineRate -lt 0.85) {
                $failures.Add("${moduleName}: $name line coverage $([math]::Round($lineRate * 100, 2))% < 85%")
            }
        }
    }

    return $failures
}

foreach ($mod in $modules) {
    $slnxPath = Join-Path $repoRoot "src\$mod\$mod.slnx"
    $resultsDir = Join-Path $repoRoot "src\$mod\$mod.Tests\TestResults"
    if (Test-Path $resultsDir) {
        Remove-Item -Path $resultsDir -Recurse -Force
    }

    Write-Output "=== Testing $mod (Category!=CUJ) ==="
    dotnet test $slnxPath --filter "Category!=CUJ" --collect:"XPlat Code Coverage" --results-directory $resultsDir --logger "trx;LogFileName=results.trx" --nologo
    if ($LASTEXITCODE -ne 0) {
        Write-Error "dotnet test failed for $mod"
        exit 1
    }

    $trxFile = Join-Path $resultsDir 'results.trx'
    if (-not (Test-Path $trxFile)) {
        Write-Error "Missing TRX output for $mod at $trxFile"
        exit 1
    }
    [xml]$trx = Get-Content -Path $trxFile -Raw
    $ns = New-Object System.Xml.XmlNamespaceManager($trx.NameTable)
    $ns.AddNamespace('t', 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010')
    $counters = $trx.SelectSingleNode('//t:ResultSummary/t:Counters', $ns)
    $total = [int]$counters.GetAttribute('total')
    $passed = [int]$counters.GetAttribute('passed')
    $failed = [int]$counters.GetAttribute('failed')
    $skipped = $total - $passed - $failed
    Write-Output "  TRX ($mod): total=$total, passed=$passed, failed=$failed, skipped=$skipped"
    if ($total -le 0 -or $failed -ne 0 -or $skipped -ne 0) {
        Write-Error "Test gate failed for ${mod}: total=$total, passed=$passed, failed=$failed, skipped=$skipped"
        exit 1
    }

    $covFiles = @(Get-ChildItem -Path $resultsDir -Filter 'coverage.cobertura.xml' -Recurse)
    if ($covFiles.Count -eq 0) {
        Write-Error "Missing Cobertura coverage file for $mod"
        exit 1
    }
    $covFailures = Test-CoberturaGate $covFiles[0].FullName $mod
    if ($covFailures.Count -gt 0) {
        $covFailures | ForEach-Object { Write-Error $_ }
        exit 1
    }
    Write-Output "  Coverage gate passed for $mod."
}

if ($IncludeCuj) {
    if (-not $SkipProvision) {
        $provisionScript = Join-Path $PSScriptRoot 'provision_db.ps1'
        if (-not (Test-Path $provisionScript)) {
            Write-Error "Cannot run -IncludeCuj: scripts/provision_db.ps1 is not yet created (Phase 2A)."
            exit 1
        }

        & $provisionScript -Database 'vista_test' -DbHost $DbHost -Port $Port -AdminUser $AdminUser -AdminPwd $AdminPwd -ClientExe $ClientExe -Recreate
        if ($LASTEXITCODE -ne 0) {
            Write-Error "Database provisioning for vista_test failed."
            exit 1
        }
    } else {
        Write-Output "Skipping local provision_db.ps1 (-SkipProvision); assuming vista_test is already provisioned on ${DbHost}:${Port}."
    }

    $connTail = "AllowZeroDateTime=True;ConvertZeroDateTime=True;UseAffectedRows=True;DefaultCommandTimeout=10;SslMode=Preferred;"
    $cujEnvNames = @('VISTA_TEST_CONN_PUR', 'VISTA_TEST_CONN_INV', 'VISTA_TEST_CONN_POS', 'VISTA_TEST_CONN_ACC', 'VISTA_TEST_CONN_ADMIN')

    try {
        $env:VISTA_TEST_CONN_PUR = "Server=$DbHost;Port=$Port;Database=vista_test;Uid=vista_test_pur;Password=VistaTestPur!2026;$connTail"
        $env:VISTA_TEST_CONN_INV = "Server=$DbHost;Port=$Port;Database=vista_test;Uid=vista_test_inv;Password=VistaTestInv!2026;$connTail"
        $env:VISTA_TEST_CONN_POS = "Server=$DbHost;Port=$Port;Database=vista_test;Uid=vista_test_pos;Password=VistaTestPos!2026;$connTail"
        $env:VISTA_TEST_CONN_ACC = "Server=$DbHost;Port=$Port;Database=vista_test;Uid=vista_test_acc;Password=VistaTestAcc!2026;$connTail"
        $adminPwdSegment = if ([string]::IsNullOrEmpty($AdminPwd)) { "" } else { "Password=$AdminPwd;" }
        $env:VISTA_TEST_CONN_ADMIN = "Server=$DbHost;Port=$Port;Database=vista_test;Uid=$AdminUser;$adminPwdSegment$connTail"

        $cujOrder = @('VISTA.Procurement', 'VISTA.Accounting', 'VISTA.Inventory', 'VISTA.PointOfSale')
        foreach ($mod in $cujOrder) {
            $slnxPath = Join-Path $repoRoot "src\$mod\$mod.slnx"
            $cujResultsDir = Join-Path $repoRoot "src\$mod\$mod.Tests\TestResults\cuj"
            if (Test-Path $cujResultsDir) {
                Remove-Item -Path $cujResultsDir -Recurse -Force
            }

            Write-Output "=== Running CUJ Suite: $mod ==="
            dotnet test $slnxPath --filter "Category=CUJ" --results-directory $cujResultsDir --logger "trx;LogFileName=cuj.trx" --nologo
            if ($LASTEXITCODE -ne 0) {
                Write-Error "CUJ suite failed for $mod"
                exit 1
            }

            $trxFile = Join-Path $cujResultsDir 'cuj.trx'
            if (-not (Test-Path $trxFile)) {
                Write-Error "Missing CUJ TRX output for $mod at $trxFile"
                exit 1
            }
            [xml]$trx = Get-Content -Path $trxFile -Raw
            $ns = New-Object System.Xml.XmlNamespaceManager($trx.NameTable)
            $ns.AddNamespace('t', 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010')
            $counters = $trx.SelectSingleNode('//t:ResultSummary/t:Counters', $ns)
            $total = [int]$counters.GetAttribute('total')
            $passed = [int]$counters.GetAttribute('passed')
            $failed = [int]$counters.GetAttribute('failed')
            $skipped = $total - $passed - $failed
            Write-Output "  CUJ TRX ($mod): total=$total, passed=$passed, failed=$failed, skipped=$skipped"
            if ($total -le 0 -or $failed -ne 0 -or $skipped -ne 0) {
                Write-Error "CUJ test gate failed for ${mod}: total=$total, passed=$passed, failed=$failed, skipped=$skipped"
                exit 1
            }
        }
    } finally {
        foreach ($envName in $cujEnvNames) {
            Remove-Item -Path "Env:$envName" -ErrorAction SilentlyContinue
        }
    }

    Write-Output "PASS: All offline unit tests, coverage gates, and live CUJ suites passed across all 4 modules."
    exit 0
}

Write-Output "PASS: All offline unit tests and coverage gates passed across all 4 modules."
exit 0
