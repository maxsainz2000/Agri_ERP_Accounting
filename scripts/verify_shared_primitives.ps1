param(
    [switch]$Sync
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$canonicalRoot = Join-Path $repoRoot 'shared-primitives'

$canonicalRelativePaths = @(
    'Enums\UserRole.vb',
    'Enums\VatTreatment.vb',
    'Enums\MovementType.vb',
    'Enums\PaymentMethod.vb',
    'Data\DbConnectionFactory.vb',
    'Data\ManilaBusinessClock.vb',
    'Data\MySqlReaderExtensions.vb',
    'Data\DeadlockRetryHelper.vb',
    'Data\ConcurrencyConflictException.vb',
    'Data\DatabaseConstraintHelper.vb',
    'Data\SchemaVersionVerifier.vb',
    'Security\Argon2PasswordHasher.vb',
    'Security\AuthenticationService.vb',
    'Security\ActivityLogWriter.vb',
    'Security\SessionContext.vb',
    'Security\SessionWriteGuard.vb',
    'Security\UnauthorizedWriteException.vb',
    'Security\PermissionCodes.vb',
    'Finance\VatCalculator.vb',
    'Finance\GlAccountCodes.vb',
    'Finance\JournalPostingBuilder.vb',
    'Exporting\ReportDocumentSpec.vb',
    'Exporting\ReportPdfResult.vb',
    'Exporting\VistaA4ReportTemplate.vb',
    'UI\ConnectionHealthMonitor.vb',
    'UI\WinFormsIdleMonitor.vb',
    'UI\UiThemePalette.vb',
    'UI\DataGridViewAntiSlopExtensions.vb',
    'UI\VistaDpiHelper.vb',
    'UI\VistaControlStyling.vb',
    'UI\VistaSurfacePrimitives.vb',
    'UI\VistaLayoutAuditor.vb',
    'UI\NotificationItemDto.vb',
    'UI\NotificationBellControl.vb',
    'UI\ReportPreviewDialog.vb'
)

$modules = @(
    'VISTA.Procurement',
    'VISTA.Inventory',
    'VISTA.PointOfSale',
    'VISTA.Accounting'
)

$failures = [System.Collections.Generic.List[string]]::new()

# 1. Verify canonical shared-primitives/ manifest
if (-not (Test-Path $canonicalRoot)) {
    Write-Error "Missing canonical directory: $canonicalRoot"
    exit 1
}

$actualCanonical = Get-ChildItem -Path $canonicalRoot -Recurse -File | ForEach-Object {
    $_.FullName.Substring($canonicalRoot.Length + 1)
}
$expectedSet = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($p in $canonicalRelativePaths) { [void]$expectedSet.Add($p) }

foreach ($p in $canonicalRelativePaths) {
    $full = Join-Path $canonicalRoot $p
    if (-not (Test-Path $full)) {
        $failures.Add("Missing canonical primitive: shared-primitives\$p")
    }
}
foreach ($a in $actualCanonical) {
    if (-not $expectedSet.Contains($a)) {
        $failures.Add("Unexpected extra file in shared-primitives/: $a")
    }
}

if ($failures.Count -gt 0) {
    $failures | ForEach-Object { Write-Error $_ }
    exit 1
}

# 2. Optional -Sync: mirror canonical primitives into all 4 Shared/ trees and prune extras
if ($Sync) {
    foreach ($mod in $modules) {
        $targetShared = Join-Path $repoRoot "src\$mod\$mod\Shared"
        if (-not (Test-Path $targetShared)) {
            New-Item -ItemType Directory -Path $targetShared -Force | Out-Null
        }

        foreach ($rel in $canonicalRelativePaths) {
            $srcFile = Join-Path $canonicalRoot $rel
            $dstFile = Join-Path $targetShared $rel
            $dstDir = Split-Path -Parent $dstFile
            if (-not (Test-Path $dstDir)) {
                New-Item -ItemType Directory -Path $dstDir -Force | Out-Null
            }
            Copy-Item -Path $srcFile -Destination $dstFile -Force
        }

        $existingTargetFiles = Get-ChildItem -Path $targetShared -Recurse -File
        foreach ($f in $existingTargetFiles) {
            $rel = $f.FullName.Substring($targetShared.Length + 1)
            if (-not $expectedSet.Contains($rel)) {
                Remove-Item -Path $f.FullName -Force
            }
        }
    }
    Write-Output "Synced $($canonicalRelativePaths.Count) canonical primitives to all 4 modules."
}

# 3. Verify SHA-256 parity and zero stray files across all 4 Shared/ trees
$canonicalHashes = @{}
foreach ($rel in $canonicalRelativePaths) {
    $canonicalHashes[$rel] = (Get-FileHash -Path (Join-Path $canonicalRoot $rel) -Algorithm SHA256).Hash
}

foreach ($mod in $modules) {
    $targetShared = Join-Path $repoRoot "src\$mod\$mod\Shared"
    if (-not (Test-Path $targetShared)) {
        $failures.Add("Missing Shared directory for ${mod}: $targetShared")
        continue
    }

    $targetFiles = Get-ChildItem -Path $targetShared -Recurse -File
    foreach ($tf in $targetFiles) {
        $rel = $tf.FullName.Substring($targetShared.Length + 1)
        if (-not $expectedSet.Contains($rel)) {
            $failures.Add("Unexpected file in $mod/Shared/: $rel")
        }
    }

    foreach ($rel in $canonicalRelativePaths) {
        $dstFile = Join-Path $targetShared $rel
        if (-not (Test-Path $dstFile)) {
            $failures.Add("Missing $mod/Shared/$rel")
            continue
        }
        $dstHash = (Get-FileHash -Path $dstFile -Algorithm SHA256).Hash
        if ($dstHash -ne $canonicalHashes[$rel]) {
            $failures.Add("SHA-256 drift in $mod/Shared/${rel}: expected $($canonicalHashes[$rel]), got $dstHash")
        }
    }
}

# 3b. Verify read-only 4-way SHA-256 parity across all 4 *.Tests/Shared/ trees (fail-closed if empty)
$refTestMod = $modules[0]
$refTestShared = Join-Path $repoRoot "src\$refTestMod\$refTestMod.Tests\Shared"
$sharedTestHashes = @{}
$sharedTestExpectedSet = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)

if (-not (Test-Path $refTestShared)) {
    $failures.Add("Missing canonical shared test directory: $refTestShared")
} else {
    $refAllFiles = @(Get-ChildItem -Path $refTestShared -Recurse -File | Sort-Object FullName)
    foreach ($rf in $refAllFiles) {
        $rel = $rf.FullName.Substring($refTestShared.Length + 1)
        if ($rf.Extension -ine '.vb') {
            $failures.Add("Unexpected non-.vb file in ${refTestMod}.Tests/Shared/: $rel")
            continue
        }
        [void]$sharedTestExpectedSet.Add($rel)
        $sharedTestHashes[$rel] = (Get-FileHash -Path $rf.FullName -Algorithm SHA256).Hash
    }

    if ($sharedTestExpectedSet.Count -eq 0) {
        $failures.Add("Canonical shared test directory contains 0 .vb files (fail-closed): $refTestShared")
    } else {
        foreach ($mod in $modules[1..($modules.Count - 1)]) {
            $targetTestShared = Join-Path $repoRoot "src\$mod\$mod.Tests\Shared"
            if (-not (Test-Path $targetTestShared)) {
                $failures.Add("Missing Shared test directory for ${mod}.Tests: $targetTestShared")
                continue
            }

            $targetFiles = @(Get-ChildItem -Path $targetTestShared -Recurse -File | Sort-Object FullName)
            foreach ($tf in $targetFiles) {
                $rel = $tf.FullName.Substring($targetTestShared.Length + 1)
                if (-not $sharedTestExpectedSet.Contains($rel)) {
                    $failures.Add("Unexpected file in ${mod}.Tests/Shared/: $rel")
                }
            }

            foreach ($rel in $sharedTestExpectedSet) {
                $dstFile = Join-Path $targetTestShared $rel
                if (-not (Test-Path $dstFile)) {
                    $failures.Add("Missing ${mod}.Tests/Shared/$rel")
                    continue
                }
                $dstHash = (Get-FileHash -Path $dstFile -Algorithm SHA256).Hash
                if ($dstHash -ne $sharedTestHashes[$rel]) {
                    $failures.Add("SHA-256 drift in ${mod}.Tests/Shared/${rel}: expected $($sharedTestHashes[$rel]), got $dstHash")
                }
            }
        }
    }
}

# 4. XML audit of 4 .slnx and 8 .vbproj files
function Get-PropValue([xml]$doc, [string]$name) {
    $nodes = $doc.SelectNodes("//PropertyGroup/$name")
    if ($nodes.Count -eq 0) { return $null }
    return $nodes[0].InnerText.Trim()
}

foreach ($mod in $modules) {
    $slnxPath = Join-Path $repoRoot "src\$mod\$mod.slnx"
    if (-not (Test-Path $slnxPath)) {
        $failures.Add("Missing solution file: $slnxPath")
    } else {
        [xml]$slnxXml = Get-Content -Path $slnxPath -Raw
        $projects = @($slnxXml.SelectNodes("//Project"))
        if ($projects.Count -ne 2) {
            $failures.Add("${mod}.slnx must contain exactly 2 projects (found $($projects.Count)).")
        }
        foreach ($p in $projects) {
            $pPath = $p.GetAttribute('Path')
            if ($pPath -match '\.\.') {
                $failures.Add("${mod}.slnx contains cross-solution path: $pPath")
            }
        }
    }

    $appProjPath = Join-Path $repoRoot "src\$mod\$mod\$mod.vbproj"
    $testProjPath = Join-Path $repoRoot "src\$mod\$mod.Tests\$mod.Tests.vbproj"

    foreach ($projPath in @($appProjPath, $testProjPath)) {
        if (-not (Test-Path $projPath)) {
            $failures.Add("Missing project file: $projPath")
            continue
        }
        [xml]$xml = Get-Content -Path $projPath -Raw
        $relProj = $projPath.Substring($repoRoot.Length + 1)

        $requiredProps = @{
            'TargetFramework'      = 'net10.0-windows'
            'UseWindowsForms'      = 'true'
            'OptionStrict'         = 'On'
            'OptionExplicit'       = 'On'
            'OptionCompare'        = 'Binary'
            'TreatWarningsAsErrors'= 'true'
        }
        foreach ($kv in $requiredProps.GetEnumerator()) {
            $actual = Get-PropValue $xml $kv.Key
            if ($actual -ne $kv.Value) {
                $failures.Add("${relProj}: <$($kv.Key)> expected '$($kv.Value)', got '$actual'")
            }
        }

        # No EF Core or MediatR
        $pkgs = @($xml.SelectNodes("//PackageReference"))
        foreach ($pkg in $pkgs) {
            $id = $pkg.GetAttribute('Include')
            if ($id -match 'EntityFrameworkCore|MediatR') {
                $failures.Add("${relProj}: prohibited package '$id'")
            }
        }

        # No explicit <Compile Include="Shared\..." />
        $compiles = @($xml.SelectNodes("//Compile"))
        foreach ($c in $compiles) {
            $inc = $c.GetAttribute('Include')
            if ($inc -match '(^|[\\/])Shared([\\/]|$)') {
                $failures.Add("${relProj}: explicit Compile Include for Shared is prohibited ($inc)")
            }
        }

        if ($projPath -eq $appProjPath) {
            if ((Get-PropValue $xml 'OutputType') -ne 'WinExe') {
                $failures.Add("${relProj}: <OutputType> must be 'WinExe'")
            }
            if ((Get-PropValue $xml 'MyType') -ne 'WindowsForms') {
                $failures.Add("${relProj}: <MyType> must be 'WindowsForms'")
            }
            $expectedStartup = "$mod.Program"
            if ((Get-PropValue $xml 'StartupObject') -ne $expectedStartup) {
                $failures.Add("${relProj}: <StartupObject> must be '$expectedStartup'")
            }

            $projRefs = @($xml.SelectNodes("//ProjectReference"))
            if ($projRefs.Count -ne 0) {
                $failures.Add("${relProj}: app projects must have 0 <ProjectReference> entries")
            }

            $pkgMap = @{}
            foreach ($pkg in $pkgs) { $pkgMap[$pkg.GetAttribute('Include')] = $pkg.GetAttribute('Version') }
            if ($pkgMap['MySqlConnector'] -ne '2.6.2') {
                $failures.Add("${relProj}: MySqlConnector must be version '2.6.2'")
            }
            if ($pkgMap['Konscious.Security.Cryptography.Argon2'] -ne '1.3.0') {
                $failures.Add("${relProj}: Konscious.Security.Cryptography.Argon2 must be version '1.3.0'")
            }
            if ($pkgMap['QuestPDF'] -ne '2026.5.0') {
                $failures.Add("${relProj}: must reference QuestPDF '2026.5.0'")
            }

            $appSettingsNodes = @($xml.SelectNodes("//None[@Update='appsettings*.json']"))
            $copyNode = if ($appSettingsNodes.Count -gt 0) { $appSettingsNodes[0].SelectSingleNode('CopyToOutputDirectory') } else { $null }
            if ($null -eq $copyNode -or $copyNode.InnerText.Trim() -ne 'PreserveNewest') {
                $failures.Add("${relProj}: must configure <None Update='appsettings*.json'><CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory></None>")
            }
        } else {
            if ((Get-PropValue $xml 'IsTestProject') -ne 'true') {
                $failures.Add("${relProj}: <IsTestProject> must be 'true'")
            }
            $projRefs = @($xml.SelectNodes("//ProjectReference"))
            if ($projRefs.Count -ne 1 -or $projRefs[0].GetAttribute('Include') -ne "..\$mod\$mod.vbproj") {
                $failures.Add("${relProj}: test project must have exactly 1 intra-solution <ProjectReference> to ..\$mod\$mod.vbproj")
            }
            $pkgMap = @{}
            foreach ($pkg in $pkgs) { $pkgMap[$pkg.GetAttribute('Include')] = $pkg.GetAttribute('Version') }
            foreach ($req in @{ 'Microsoft.NET.Test.Sdk' = '18.0.1'; 'xunit' = '2.9.3'; 'xunit.runner.visualstudio' = '3.1.4'; 'coverlet.collector' = '6.0.4' }.GetEnumerator()) {
                if ($pkgMap[$req.Key] -ne $req.Value) {
                    $failures.Add("${relProj}: $($req.Key) must be version '$($req.Value)'")
                }
            }
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host "FAILED verify_shared_primitives.ps1:" -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}

Write-Output "PASS: $($canonicalRelativePaths.Count)/$($canonicalRelativePaths.Count) shared primitives and $($sharedTestExpectedSet.Count)/$($sharedTestExpectedSet.Count) shared test files verified across 4 modules and 8 .vbproj + 4 .slnx audits passed."
exit 0
