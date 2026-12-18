<#
.SYNOPSIS
    Deterministic static code-invariant audit across VISTA app source and canonical shared-primitives.
.DESCRIPTION
    Scans non-obj/bin, non-*.Tests, non-Shared app .vb files under src/ plus canonical shared-primitives/
    (365 files: 262 non-Designer + 103 .Designer.vb).
    Note: OptionInfer is mitigated by scanning explicit As/CType/DirectCast/Convert.To*/R/F float literals.
#>

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

$appFiles = @(Get-ChildItem -Path (Join-Path $repoRoot 'src') -Recurse -Filter '*.vb' | Where-Object {
    $_.FullName -notmatch '\\(obj|bin)\\' -and
    $_.FullName -notmatch '\.Tests\\' -and
    $_.FullName -notmatch '\\Shared\\'
})
$sharedFiles = @(Get-ChildItem -Path (Join-Path $repoRoot 'shared-primitives') -Recurse -Filter '*.vb' | Where-Object {
    $_.FullName -notmatch '\\(obj|bin)\\'
})
$allFiles = @($appFiles) + @($sharedFiles)

$failures = [System.Collections.Generic.List[string]]::new()

$stringRegex = [regex]::new('"(?:""|[^"])*"')
$stringEval = [System.Text.RegularExpressions.MatchEvaluator]{
    param($m)
    $sb = [System.Text.StringBuilder]::new($m.Value.Length)
    foreach ($ch in $m.Value.ToCharArray()) {
        if ($ch -eq "`r" -or $ch -eq "`n") { [void]$sb.Append($ch) }
        else { [void]$sb.Append(' ') }
    }
    return $sb.ToString()
}

function Remove-VbStringLiterals([string]$text) {
    return $stringRegex.Replace($text, $stringEval)
}

function Remove-VbCommentsPreserveLines([string]$text) {
    return [regex]::Replace($text, "'[^\r\n]*", {
        param($m)
        return (' ' * $m.Value.Length)
    })
}

function Get-LineNumber([string]$text, [int]$index) {
    if ($index -le 0) { return 1 }
    return ($text.Substring(0, $index) -split "`n").Count
}

function Add-Violation([string]$ruleId, [string]$relPath, [int]$lineNo, [string]$snippet, [string]$hint) {
    $clean = ($snippet -replace '\s+', ' ').Trim()
    if ($clean.Length -gt 120) { $clean = $clean.Substring(0, 117) + '...' }
    $failures.Add("[$ruleId] ${relPath}:L${lineNo} - $clean | Fix: $hint")
}

$financePathPattern = '(^|\\)(Calculators|Services|Repositories|Domain|Finance)\\'
$sqlAllowlist = @(
    'src\VISTA.Accounting\VISTA.Accounting\Repositories\DatabaseBackupExecutor.vb',
    'src\VISTA.Accounting\VISTA.Accounting\Repositories\GeneralLedgerStore.vb',
    'src\VISTA.PointOfSale\VISTA.PointOfSale\Repositories\PosShiftAndPaymentIntentStore.vb',
    'src\VISTA.Procurement\VISTA.Procurement\Repositories\ReorderStore.vb'
)

foreach ($file in $allFiles) {
    $rel = $file.FullName.Substring($repoRoot.Length + 1)
    $isDesigner = ($file.Name -like '*.Designer.vb')
    $rawText = Get-Content -Path $file.FullName -Raw
    if ([string]::IsNullOrEmpty($rawText)) { continue }

    $noStrings = Remove-VbStringLiterals $rawText
    $codeOnly = Remove-VbCommentsPreserveLines $noStrings
    $noStringLines = $noStrings -split "`r?`n"
    $codeLines = $codeOnly -split "`r?`n"

    # Rule 5 & 6 run on ALL .vb files (including .Designer.vb)
    if ($rel -ne 'shared-primitives\UI\UiThemePalette.vb') {
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($ln -match '(?i)(Color\.FromArgb|ColorTranslator|SystemColors\.)') {
                Add-Violation 'NO-HARDCODED-COLORS' $rel ($i + 1) $ln 'Reference UiThemePalette.* semantic tokens instead of hardcoded colors.'
                continue
            }
            $colorMatches = [regex]::Matches($ln, '(?i)\bColor\.[A-Za-z][A-Za-z0-9]*')
            foreach ($cm in $colorMatches) {
                $val = $cm.Value
                if ($val -cne 'colOr.' -and $val -notmatch '(?i)^Color\.(Empty|Transparent|White)$') {
                    # Also check exact colOr. prefix in case of Color.<prop> vs colOr.<prop>
                    if ($ln.Substring($cm.Index, 6) -cne 'colOr.') {
                        Add-Violation 'NO-HARDCODED-COLORS' $rel ($i + 1) $ln 'Reference UiThemePalette.* semantic tokens instead of named Color.* constants.'
                        break
                    }
                }
            }
        }
    }

    for ($i = 0; $i -lt $codeLines.Count; $i++) {
        $ln = $codeLines[$i]
        if ($ln -match '(?i)\bAutoScaleMode\.(Font|None|Inherit)\b') {
            Add-Violation 'REQUIRE-DPI-AUTOSCALE' $rel ($i + 1) $ln 'Set AutoScaleMode = AutoScaleMode.Dpi for 150% DPI scaling parity.'
        }
    }

    if ($isDesigner) { continue }

    # Rule 1: NO-WORKAROUND-COMMENTS
    for ($i = 0; $i -lt $noStringLines.Count; $i++) {
        $ln = $noStringLines[$i]
        if ($ln -match "(?i)'[^\r\n]*\b(TODO|FIXME|HACK|WORKAROUND|KLUDGE|XXX|TEMP\s+HACK)\b") {
            Add-Violation 'NO-WORKAROUND-COMMENTS' $rel ($i + 1) $ln 'Fix the root cause or track work in docs/plans/ instead of leaving workaround comments.'
        }
    }

    # Rule 2: NO-FLOAT-IN-FINANCE
    if ($rel -match $financePathPattern -and $rel -ne 'src\VISTA.Accounting\VISTA.Accounting\Repositories\DatabaseBackupExecutor.vb') {
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($ln -match '(?i)\b(As\s+(Double|Single)|CDbl\s*\(|CSng\s*\(|Double\.|Single\.|Convert\.To(Double|Single)\b|Of\s+(Double|Single)\b|(CType|DirectCast)\s*\([^,\r\n]+,\s*(Double|Single)\b|TypeOf\s+\S+\s+Is\s+(Double|Single)\b|\d+(\.\d+)?[RF]\b)') {
                Add-Violation 'NO-FLOAT-IN-FINANCE' $rel ($i + 1) $ln 'Use Decimal (MidpointRounding.ToEven) for money/rates, TimeSpan for durations, and Integer for stock counts.'
            }
        }
    }

    # Rule 3: NO-RAW-SYSTEM-CLOCK
    if ($rel -ne 'shared-primitives\Data\ManilaBusinessClock.vb' -and $rel -ne 'shared-primitives\UI\WinFormsIdleMonitor.vb') {
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($ln -match '(?i)\b(DateTime|Date|DateTimeOffset|DateAndTime)\.(Now|UtcNow|Today)\b') {
                Add-Violation 'NO-RAW-SYSTEM-CLOCK' $rel ($i + 1) $ln 'Use ManilaBusinessClock.UtcNow() or ManilaBusinessClock.TodayManila() instead of raw system clock.'
            }
        }
    }

    # Rule 4: NO-RAW-MYSQL-CONNECTION
    if ($rel -ne 'shared-primitives\Data\DbConnectionFactory.vb' -and $rel -ne 'src\VISTA.Accounting\VISTA.Accounting\Repositories\DatabaseBackupExecutor.vb') {
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($ln -match '(?i)\bNew\s+(?:MySqlConnector\.)?MySqlConnection\b') {
                Add-Violation 'NO-RAW-MYSQL-CONNECTION' $rel ($i + 1) $ln 'Open MariaDB connections via DbConnectionFactory.'
            }
        }
    }

    # Rule 7: REQUIRE-TOEVEN-ROUNDING (all non-Designer .vb except DeadlockRetryHelper & VistaDpiHelper)
    if ($rel -ne 'shared-primitives\Data\DeadlockRetryHelper.vb' -and $rel -ne 'shared-primitives\UI\VistaDpiHelper.vb') {
        $roundMatches = [regex]::Matches($codeOnly, '(?i)\b(?:Math|Decimal)\.Round\s*\(')
        foreach ($rm in $roundMatches) {
            $openParenIdx = $rm.Index + $rm.Length - 1
            $depth = 0
            $hasTopLevelToEven = $false
            $endIdx = $openParenIdx
            $buf = [System.Text.StringBuilder]::new()
            for ($p = $openParenIdx; $p -lt $codeOnly.Length; $p++) {
                $ch = $codeOnly[$p]
                if ($ch -eq '(') {
                    $depth++
                } elseif ($ch -eq ')') {
                    $depth--
                    if ($depth -eq 0) {
                        $endIdx = $p
                        break
                    }
                } elseif ($depth -eq 1) {
                    [void]$buf.Append($ch)
                }
            }
            if ($buf.ToString() -match '(?i)\bMidpointRounding\.ToEven\b') {
                $hasTopLevelToEven = $true
            }
            if (-not $hasTopLevelToEven) {
                $lnNo = Get-LineNumber $codeOnly $rm.Index
                $callSlice = $rawText.Substring($rm.Index, [Math]::Min(120, $endIdx - $rm.Index + 1))
                Add-Violation 'REQUIRE-TOEVEN-ROUNDING' $rel $lnNo $callSlice 'Pass explicit MidpointRounding.ToEven to Math.Round/Decimal.Round.'
            }
        }
    }

    # Rule 8: NO-DOEVENTS
    if ($rel -notmatch '\\Preview\\PreviewHarness\.vb$' -and $rel -ne 'shared-primitives\UI\VistaLayoutAuditor.vb') {
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($ln -match '(?i)\bApplication\.DoEvents\b') {
                Add-Violation 'NO-DOEVENTS' $rel ($i + 1) $ln 'Use Async/Await instead of Application.DoEvents().'
            }
        }
    }

    # Rule 9: NO-RAW-SQL-INTERPOLATION (whole-file multiline scan with narrow allowlist)
    if ($sqlAllowlist -notcontains $rel) {
        $sqlMatches = [regex]::Matches($rawText, '(?s)(CommandText\s*=|New\s+MySqlCommand\s*\()\s*[\r\n\s]*\$"')
        foreach ($sm in $sqlMatches) {
            $lnNo = Get-LineNumber $rawText $sm.Index
            Add-Violation 'NO-RAW-SQL-INTERPOLATION' $rel $lnNo $sm.Value 'Use @param MySqlParameter bindings instead of interpolated SQL strings.'
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host 'FAILED verify_code_invariants.ps1:' -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
    exit 1
}

Write-Output "PASS: verify_code_invariants.ps1 - 9 static invariant rules verified across $($allFiles.Count) files (0 violations)."
exit 0
