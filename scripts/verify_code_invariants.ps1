<#
.SYNOPSIS
    Deterministic static code-invariant audit across VISTA app source and canonical shared-primitives.
.DESCRIPTION
    Scans non-obj/bin, non-*.Tests, non-Shared app .vb files under src/ plus canonical shared-primitives/.
    Note: OptionInfer is mitigated by scanning explicit As/CType/DirectCast/Convert.To*/R/F/#/! float literals.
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

function Invoke-VbLex([string]$rawText) {
    $len = $rawText.Length
    $codeSb = [System.Text.StringBuilder]::new($len)
    $commSb = [System.Text.StringBuilder]::new($len)
    $noCommSb = [System.Text.StringBuilder]::new($len)

    $i = 0
    while ($i -lt $len) {
        $ch = $rawText[$i]

        # 1. Comment to end-of-line
        if ($ch -eq "'") {
            while ($i -lt $len -and $rawText[$i] -ne "`r" -and $rawText[$i] -ne "`n") {
                [void]$codeSb.Append(' ')
                [void]$commSb.Append($rawText[$i])
                [void]$noCommSb.Append(' ')
                $i++
            }
            continue
        }

        # 2. Interpolated string $"..."
        if ($ch -eq '$' -and ($i + 1) -lt $len -and $rawText[$i + 1] -eq '"') {
            [void]$codeSb.Append('  ')
            [void]$commSb.Append('  ')
            [void]$noCommSb.Append('$"')
            $i += 2

            while ($i -lt $len) {
                $sc = $rawText[$i]
                if ($sc -eq "`r" -or $sc -eq "`n") {
                    [void]$codeSb.Append($sc)
                    [void]$commSb.Append($sc)
                    [void]$noCommSb.Append($sc)
                    $i++
                    continue
                }
                if ($sc -eq '"') {
                    if (($i + 1) -lt $len -and $rawText[$i + 1] -eq '"') {
                        [void]$codeSb.Append('  ')
                        [void]$commSb.Append('  ')
                        [void]$noCommSb.Append('""')
                        $i += 2
                        continue
                    }
                    [void]$codeSb.Append(' ')
                    [void]$commSb.Append(' ')
                    [void]$noCommSb.Append('"')
                    $i++
                    break
                }
                if ($sc -eq '{') {
                    if (($i + 1) -lt $len -and $rawText[$i + 1] -eq '{') {
                        [void]$codeSb.Append('  ')
                        [void]$commSb.Append('  ')
                        [void]$noCommSb.Append('{{')
                        $i += 2
                        continue
                    }
                    # Unescaped {expr} inside $"..."
                    [void]$codeSb.Append(' ')
                    [void]$commSb.Append(' ')
                    [void]$noCommSb.Append('{')
                    $i++

                    $depth = 1
                    $inInnerStr = $false
                    $inFormatSpec = $false
                    while ($i -lt $len -and $depth -gt 0) {
                        $ec = $rawText[$i]
                        if ($ec -eq "`r" -or $ec -eq "`n") {
                            [void]$codeSb.Append($ec)
                            [void]$commSb.Append($ec)
                            [void]$noCommSb.Append($ec)
                            $i++
                            continue
                        }
                        if ($inInnerStr) {
                            if ($ec -eq '"' -and ($i + 1) -lt $len -and $rawText[$i + 1] -eq '"') {
                                [void]$codeSb.Append('  ')
                                [void]$commSb.Append('  ')
                                [void]$noCommSb.Append('""')
                                $i += 2
                                continue
                            }
                            if ($ec -eq '"') { $inInnerStr = $false }
                            [void]$codeSb.Append(' ')
                            [void]$commSb.Append(' ')
                            [void]$noCommSb.Append($ec)
                            $i++
                            continue
                        }

                        if ($ec -eq '"') {
                            $inInnerStr = $true
                            [void]$codeSb.Append(' ')
                            [void]$commSb.Append(' ')
                            [void]$noCommSb.Append('"')
                            $i++
                            continue
                        }
                        if ($ec -eq '{') {
                            $depth++
                            [void]$codeSb.Append($(if ($inFormatSpec) { ' ' } else { '{' }))
                            [void]$commSb.Append(' ')
                            [void]$noCommSb.Append('{')
                            $i++
                            continue
                        }
                        if ($ec -eq '}') {
                            $depth--
                            if ($depth -eq 0) {
                                [void]$codeSb.Append(' ')
                                [void]$commSb.Append(' ')
                                [void]$noCommSb.Append('}')
                                $i++
                                break
                            }
                            [void]$codeSb.Append($(if ($inFormatSpec) { ' ' } else { '}' }))
                            [void]$commSb.Append(' ')
                            [void]$noCommSb.Append('}')
                            $i++
                            continue
                        }
                        if ($ec -eq ':' -and $depth -eq 1 -and -not $inFormatSpec) {
                            $inFormatSpec = $true
                            [void]$codeSb.Append(' ')
                            [void]$commSb.Append(' ')
                            [void]$noCommSb.Append(':')
                            $i++
                            continue
                        }

                        [void]$codeSb.Append($(if ($inFormatSpec) { ' ' } else { $ec }))
                        [void]$commSb.Append(' ')
                        [void]$noCommSb.Append($ec)
                        $i++
                    }
                    continue
                }

                [void]$codeSb.Append(' ')
                [void]$commSb.Append(' ')
                [void]$noCommSb.Append($sc)
                $i++
            }
            continue
        }

        # 3. Regular string "..."
        if ($ch -eq '"') {
            [void]$codeSb.Append(' ')
            [void]$commSb.Append(' ')
            [void]$noCommSb.Append('"')
            $i++
            while ($i -lt $len) {
                $sc = $rawText[$i]
                if ($sc -eq "`r" -or $sc -eq "`n") {
                    [void]$codeSb.Append($sc)
                    [void]$commSb.Append($sc)
                    [void]$noCommSb.Append($sc)
                    $i++
                    continue
                }
                if ($sc -eq '"') {
                    if (($i + 1) -lt $len -and $rawText[$i + 1] -eq '"') {
                        [void]$codeSb.Append('  ')
                        [void]$commSb.Append('  ')
                        [void]$noCommSb.Append('""')
                        $i += 2
                        continue
                    }
                    [void]$codeSb.Append(' ')
                    [void]$commSb.Append(' ')
                    [void]$noCommSb.Append('"')
                    $i++
                    break
                }
                [void]$codeSb.Append(' ')
                [void]$commSb.Append(' ')
                [void]$noCommSb.Append($sc)
                $i++
            }
            continue
        }

        # 4. Normal code / whitespace
        [void]$codeSb.Append($ch)
        [void]$commSb.Append($(if ($ch -eq "`r" -or $ch -eq "`n") { $ch } else { ' ' }))
        [void]$noCommSb.Append($ch)
        $i++
    }

    return [pscustomobject]@{
        CodeOnly     = $codeSb.ToString()
        CommentsOnly = $commSb.ToString()
        NoComments   = $noCommSb.ToString()
    }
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
$safeSqlPlaceholders = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
foreach ($ph in @(
    'deletedFilter',
    'expr',
    'innerSql',
    'LockClause(lockMode)',
    'lockSuffix',
    'PaymentIntentSelectColumns',
    'PosStoreSqlHelper.LockClause(lockMode)',
    'prodFilter',
    'shiftSql',
    'startFilter',
    'String.Join(" AND ", clauses)',
    'String.Join(", ", paramNames)',
    'String.Join(", ", pNames)',
    'String.Join(",", paramNames)',
    'whereSql'
)) {
    [void]$safeSqlPlaceholders.Add($ph)
}
$backupOnlySqlPlaceholders = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
[void]$backupOnlySqlPlaceholders.Add('colListSql')
[void]$backupOnlySqlPlaceholders.Add('escapedTbl')

foreach ($file in $allFiles) {
    $rel = $file.FullName.Substring($repoRoot.Length + 1)
    $isDesigner = ($file.Name -like '*.Designer.vb')
    $rawText = Get-Content -Path $file.FullName -Raw
    if ([string]::IsNullOrEmpty($rawText)) { continue }

    $lex = Invoke-VbLex $rawText
    $codeLines = $lex.CodeOnly -split "`r?`n"
    $commentLines = $lex.CommentsOnly -split "`r?`n"
    $noCommLines = $lex.NoComments -split "`r?`n"

    # Rule 5 & 6 run on ALL .vb files (including .Designer.vb)
    if ($rel -ne 'shared-primitives\UI\UiThemePalette.vb') {
        $allowBrushes = ($rel -eq 'src\VISTA.PointOfSale\VISTA.PointOfSale\Printing\WinFormsReceiptPrinter.vb')
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($ln -match '(?i)\b(Color\.FromArgb|ColorTranslator|SystemColors\.|SystemBrushes\.|SystemPens\.)') {
                Add-Violation 'NO-HARDCODED-COLORS' $rel ($i + 1) $ln 'Reference UiThemePalette.* semantic tokens instead of hardcoded colors or system brushes/pens.'
                continue
            }
            if (-not $allowBrushes -and $ln -match '(?i)\b(Brushes|Pens)\.') {
                Add-Violation 'NO-HARDCODED-COLORS' $rel ($i + 1) $ln 'Reference UiThemePalette.* semantic tokens instead of Brushes.*/Pens.*.'
                continue
            }
            $colorMatches = [regex]::Matches($ln, '(?i)\bColor\.[A-Za-z][A-Za-z0-9]*')
            foreach ($cm in $colorMatches) {
                $val = $cm.Value
                if ($val -notmatch '(?i)^Color\.(Empty|Transparent|White)$') {
                    if ($cm.Index + 6 -gt $ln.Length -or $ln.Substring($cm.Index, 6) -cne 'colOr.') {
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
    for ($i = 0; $i -lt $commentLines.Count; $i++) {
        $cl = $commentLines[$i]
        if ($cl -match '(?i)\b(TODO|FIXME|HACK|WORKAROUND|KLUDGE|XXX|TEMP\s+HACK)\b') {
            Add-Violation 'NO-WORKAROUND-COMMENTS' $rel ($i + 1) $cl 'Fix the root cause or track work in docs/plans/ instead of leaving workaround comments.'
        }
    }

    # Rule 2: NO-FLOAT-IN-FINANCE
    if ($rel -match $financePathPattern) {
        for ($i = 0; $i -lt $codeLines.Count; $i++) {
            $ln = $codeLines[$i]
            if ($rel -eq 'src\VISTA.Accounting\VISTA.Accounting\Repositories\DatabaseBackupExecutor.vb' -and
                $ln -match 'TypeOf\s+value\s+Is\s+Decimal\s+OrElse\s+TypeOf\s+value\s+Is\s+Double\s+OrElse\s+TypeOf\s+value\s+Is\s+Single') {
                continue
            }
            if ($ln -match '(?i)(\b(As\s+(Double|Single)|System\.(Double|Single)|CDbl\s*\(|CSng\s*\(|Double\.|Single\.|Convert\.To(Double|Single)\b|Of\s+(Double|Single)\b|(CType|DirectCast)\s*\([^,\r\n]+,\s*(Double|Single)\b|TypeOf\s+\S+\s+Is\s+(Double|Single)\b)|(?<![A-Za-z0-9_])\d+(?:\.\d+)?(?:[RF]\b|[#!]))') {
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
        $codeOnly = $lex.CodeOnly
        $roundMatches = [regex]::Matches($codeOnly, '(?i)\b(?:Math|Decimal)\.Round\s*\(')
        foreach ($rm in $roundMatches) {
            $openParenIdx = $rm.Index + $rm.Length - 1
            $depth = 0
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
            if ($buf.ToString() -notmatch '(?i)\bMidpointRounding\.ToEven\b') {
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

    # Rule 9: NO-RAW-SQL-INTERPOLATION (comment-stripped multiline statement scan with narrow placeholder allowlist)
    $isBackupFile = ($rel -eq 'src\VISTA.Accounting\VISTA.Accounting\Repositories\DatabaseBackupExecutor.vb')
    for ($i = 0; $i -lt $noCommLines.Count; $i++) {
        if ($noCommLines[$i] -match '(?i)(CommandText\s*=|New\s+MySqlCommand\s*\()') {
            $stmt = $noCommLines[$i]
            $j = $i
            while ($j + 1 -lt $noCommLines.Count -and $noCommLines[$j].TrimEnd() -match '(&|=|\(|_)$') {
                $j++
                $stmt += "`n" + $noCommLines[$j]
            }
            $pos = 0
            while ($pos -lt $stmt.Length - 1) {
                if ($stmt[$pos] -eq '$' -and $stmt[$pos + 1] -eq '"') {
                    $p = $pos + 2
                    while ($p -lt $stmt.Length) {
                        if ($stmt[$p] -eq '"' -and ($p + 1) -lt $stmt.Length -and $stmt[$p + 1] -eq '"') { $p += 2; continue }
                        if ($stmt[$p] -eq '"') { $p++; break }
                        if ($stmt[$p] -eq '{') {
                            if (($p + 1) -lt $stmt.Length -and $stmt[$p + 1] -eq '{') { $p += 2; continue }
                            $startExpr = $p + 1
                            $depth = 1
                            $inInner = $false
                            $p++
                            while ($p -lt $stmt.Length -and $depth -gt 0) {
                                $c = $stmt[$p]
                                if ($inInner) {
                                    if ($c -eq '"' -and ($p + 1) -lt $stmt.Length -and $stmt[$p + 1] -eq '"') { $p += 2; continue }
                                    if ($c -eq '"') { $inInner = $false }
                                } else {
                                    if ($c -eq '"') { $inInner = $true }
                                    elseif ($c -eq '{') { $depth++ }
                                    elseif ($c -eq '}') { $depth-- }
                                }
                                $p++
                            }
                            $expr = $stmt.Substring($startExpr, $p - 1 - $startExpr).Trim()
                            $isAllowed = $safeSqlPlaceholders.Contains($expr) -or ($isBackupFile -and $backupOnlySqlPlaceholders.Contains($expr))
                            if (-not $isAllowed) {
                                Add-Violation 'NO-RAW-SQL-INTERPOLATION' $rel ($i + 1) "{$expr}" 'Use @param MySqlParameter bindings instead of unallowlisted SQL interpolation.'
                            }
                            continue
                        }
                        $p++
                    }
                    $pos = $p
                } else {
                    $pos++
                }
            }
            $i = $j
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
