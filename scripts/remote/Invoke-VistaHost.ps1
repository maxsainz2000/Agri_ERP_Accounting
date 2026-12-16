param(
    [string]$Command = '',
    [string]$ScriptFile = '',
    [switch]$HealthCheck,
    [switch]$DefenseReady,
    [string]$Database = 'vista_central',
    [int]$TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom

. (Join-Path $PSScriptRoot 'RemoteHostCommon.ps1')

$profile = Get-VistaHostProfile

if ($HealthCheck) {
    $hostRepo = [string]$profile.hostRepoPath
    $dbPort = [int]$profile.dbPort
    $healthScript = @"
`$ErrorActionPreference = 'Continue'
`$os = Get-CimInstance Win32_OperatingSystem
`$cs = Get-CimInstance Win32_ComputerSystem
Write-Output "Host: `$env:COMPUTERNAME | User: `$env:USERNAME | FreeRAM: `$([math]::Round(`$os.FreePhysicalMemory/1024,0)) MB / `$([math]::Round(`$cs.TotalPhysicalMemory/1MB,0)) MB"
`$ips = @(Get-NetIPAddress -AddressFamily IPv4 -ErrorAction SilentlyContinue | Where-Object { `$_.IPAddress -notlike '127.*' -and `$_.IPAddress -notlike '169.254.*' } | ForEach-Object { "`$(`$_.InterfaceAlias)=`$(`$_.IPAddress)" })
Write-Output "IPv4: `$(`$ips -join '; ')"

`$mysqlSvc = Get-Service 'mysql' -ErrorAction SilentlyContinue
`$portListen = Get-NetTCPConnection -LocalPort $dbPort -State Listen -ErrorAction SilentlyContinue
Write-Output "MariaDB Service: `$(if(`$mysqlSvc){"`$(`$mysqlSvc.Status)/`$(`$mysqlSvc.StartType)"}else{'Missing'}) | Port $dbPort Listening: `$(if(`$portListen){(`$portListen.LocalAddress -join ', ')}else{'No'})"

`$mysqlExe = 'C:\xampp\mysql\bin\mysql.exe'
if (Test-Path `$mysqlExe) {
    `$vars = & `$mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --batch --skip-column-names --execute="SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.sql_mode, @@GLOBAL.time_zone;" 2>&1
    Write-Output "MariaDB Globals: `$(`$vars | Out-String)".Trim()
}

`$fw = @(Get-NetFirewallRule -DisplayName 'VISTA *' -ErrorAction SilentlyContinue | ForEach-Object { "`$(`$_.DisplayName)=`$(`$_.Enabled)" })
Write-Output "Firewall Rules: `$(if(`$fw.Count -gt 0){`$fw -join '; '}else{'None'})"

if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    `$sdks = (& dotnet --list-sdks 2>`$null) -join '; '
    `$desk = (& dotnet --list-runtimes 2>`$null | Where-Object { `$_ -match 'WindowsDesktop\.App' }) -join '; '
    Write-Output "DotNet SDKs: `$sdks"
    Write-Output "Desktop Runtimes: `$desk"
} else {
    Write-Output "DotNet: Missing"
}

if ((Get-Command git -ErrorAction SilentlyContinue) -and (Test-Path "$hostRepo\.git")) {
    `$branch = (& git -C '$hostRepo' rev-parse --abbrev-ref HEAD 2>`$null)
    `$sha = (& git -C '$hostRepo' rev-parse --short HEAD 2>`$null)
    `$dirty = @(& git -C '$hostRepo' status --short 2>`$null).Count
    Write-Output "Git Repo ($hostRepo): branch=`$branch sha=`$sha dirtyFiles=`$dirty"
} else {
    Write-Output "Git Repo ($hostRepo): Not initialized"
}

`$sessions = (& query user 2>&1 | Out-String).Trim()
Write-Output "User Sessions:`n`$sessions"

`$task = Get-ScheduledTask -TaskName 'VISTA_GuiBridge' -ErrorAction SilentlyContinue
Write-Output "GUI Bridge Task: `$(if(`$task){`$task.State}else{'Not registered'})"

`$errLog = 'C:\xampp\mysql\data\mysql_error.log'
if (Test-Path `$errLog) {
    Write-Output "mysql_error.log (tail 15):"
    Get-Content -Path `$errLog -Tail 15
}
"@
    $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $healthScript -TimeoutSeconds $TimeoutSeconds -ThrowOnError
    Write-Output $res.StdOut.TrimEnd()
    exit 0
}

if ($DefenseReady) {
    if ($Database -notmatch '^[A-Za-z0-9_]+$') {
        Write-Error "Invalid database identifier '$Database'. Must match ^[A-Za-z0-9_]+$."
        exit 1
    }
    $hostRepo = [string]$profile.hostRepoPath
    $dbPort = [int]$profile.dbPort
    $defenseScript = @'
$ErrorActionPreference = 'Continue'
$failCount = 0
$warnCount = 0
function PassLine([string]$msg) { Write-Output "[PASS] $msg" }
function WarnLine([string]$msg) { $script:warnCount++; Write-Output "[WARN] $msg" }
function FailLine([string]$msg) { $script:failCount++; Write-Output "[FAIL] $msg" }

$dbName = '__DATABASE__'
$dbPort = __DB_PORT__
$hostRepo = '__HOST_REPO__'

Write-Output "=== VISTA Defense Readiness Pre-Flight ($env:COMPUTERNAME | DB=$dbName) ==="

# 1. MariaDB Service & Globals
$mysqlSvc = Get-Service 'mysql' -ErrorAction SilentlyContinue
$portListen = Get-NetTCPConnection -LocalPort $dbPort -State Listen -ErrorAction SilentlyContinue
if ($mysqlSvc -and $mysqlSvc.Status -eq 'Running' -and $portListen) {
    PassLine "MariaDB service Running/Port $dbPort listening"
} else {
    FailLine "MariaDB service not running or port $dbPort not listening"
}

$mysqlExe = 'C:\xampp\mysql\bin\mysql.exe'
if (-not (Test-Path $mysqlExe)) {
    FailLine "MariaDB client missing: $mysqlExe"
} else {
    $gRaw = (& $mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --batch --skip-column-names --execute="SELECT @@GLOBAL.innodb_lock_wait_timeout, @@GLOBAL.time_zone, @@GLOBAL.sql_mode;" 2>$null)
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($gRaw)) {
        FailLine "Failed querying MariaDB globals"
    } else {
        $gp = ($gRaw.Trim()) -split "`t"
        if ($gp[0] -eq '5' -and $gp[1] -eq '+00:00' -and $gp[2] -match 'STRICT_TRANS_TABLES') {
            PassLine "MariaDB globals: lock_wait=5s, tz=+00:00, STRICT_TRANS_TABLES"
        } else {
            WarnLine "MariaDB globals unexpected: $($gp -join ' | ')"
        }
    }

    # 2. Schema & 9-Point Read-Only Tie-Out on $dbName
    $dbExists = (& $mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --batch --skip-column-names --execute="SELECT COUNT(*) FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME='$dbName';" 2>$null).Trim()
    if ($dbExists -ne '1') {
        FailLine "Database '$dbName' does not exist"
    } else {
        $metaSql = "SELECT (SELECT COUNT(*) FROM __SchemaMigrations WHERE ScriptName = '09_cross_module_hardening.sql') AS Has09, (SELECT COUNT(*) FROM INFORMATION_SCHEMA.TRIGGERS WHERE TRIGGER_SCHEMA = '$dbName') AS TrigCnt, (SELECT COUNT(*) FROM INFORMATION_SCHEMA.VIEWS WHERE TABLE_SCHEMA = '$dbName') AS ViewCnt;"
        $metaParts = (($metaSql | & $mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --database="$dbName" --batch --skip-column-names 2>$null).Trim()) -split "`t"
        if ($metaParts.Count -ge 3 -and $metaParts[0] -eq '1' -and [int]$metaParts[1] -ge 17 -and [int]$metaParts[2] -ge 3) {
            PassLine "Schema '$dbName': 09_cross_module_hardening.sql present, triggers=$($metaParts[1]), views=$($metaParts[2])"
        } else {
            FailLine "Schema '$dbName' incomplete (Has09=$($metaParts[0]), triggers=$($metaParts[1]), views=$($metaParts[2]))"
        }

        $tieSql = @"
SELECT
    (SELECT COUNT(*) FROM (SELECT JournalEntryId FROM Acc_JournalEntryLines GROUP BY JournalEntryId HAVING ABS(SUM(Debit) - SUM(Credit)) > 0.00) unb) AS UnbalancedEntries,
    (SELECT ABS(COALESCE((SELECT SUM(l.Debit - l.Credit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '1120'), 0.00) - COALESCE((SELECT ROUND(SUM(CurrentBalance), 2) FROM Pos_CreditAccounts WHERE IsDeleted = 0), 0.00))) AS ArDiff,
    (SELECT ABS(COALESCE((SELECT SUM(l.Credit - l.Debit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '2010'), 0.00) - COALESCE((SELECT ROUND(SUM(Balance), 2) FROM Pur_AccountsPayable WHERE IsPaid = 0), 0.00))) AS ApDiff,
    (SELECT ABS(COALESCE((SELECT SUM(l.Debit - l.Credit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '1200'), 0.00) - COALESCE((SELECT ROUND(SUM(RemainingGlCost), 2) FROM Inv_StockBatches WHERE QuantityRemaining > 0), 0.00))) AS InvDiff,
    (SELECT ABS(COALESCE((SELECT SUM(CASE WHEN coa.AccountType = 'Asset' THEN l.Debit - l.Credit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode), 0.00) - (COALESCE((SELECT SUM(CASE WHEN coa.AccountType IN ('Liability','Equity') THEN l.Credit - l.Debit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode), 0.00) + COALESCE((SELECT SUM(CASE WHEN coa.AccountType IN ('Revenue','Expense') THEN l.Credit - l.Debit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode), 0.00)))) AS EqDiff,
    (SELECT ABS(COALESCE((SELECT SUM(CASE WHEN l.AccountCode IN ('4010','4020') THEN l.Credit - l.Debit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId WHERE e.EntryType = 2), 0.00) - COALESCE((SELECT ROUND(SUM(NetAmount - OutputVat), 2) FROM Acc_RevenueRecords), 0.00))) AS OpRevDiff,
    (SELECT ABS(COALESCE((SELECT SUM(CASE WHEN l.AccountCode = '5020' OR (l.AccountCode LIKE '6%' AND l.AccountCode NOT IN ('6070','6080')) THEN l.Debit - l.Credit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId WHERE e.EntryType = 2), 0.00) - COALESCE((SELECT ROUND(SUM(Amount), 2) FROM Acc_ExpenseRecords), 0.00))) AS OpExpDiff,
    (SELECT ABS(COALESCE((SELECT SUM(CASE WHEN l.AccountCode = '2110' THEN l.Credit - l.Debit WHEN l.AccountCode = '1150' THEN -(l.Debit - l.Credit) ELSE 0.00 END) FROM Acc_JournalEntryLines l), 0.00) - (COALESCE((SELECT ROUND(SUM(t.VatAmount), 2) FROM Pos_SalesTransactions t WHERE t.IsVoided = 0 AND NOT EXISTS (SELECT 1 FROM Acc_VatReturns vr WHERE vr.FilingStatus >= 2 AND ((vr.FormType = 0 AND vr.Year = YEAR(t.TransactionDate + INTERVAL 8 HOUR) AND vr.Period = MONTH(t.TransactionDate + INTERVAL 8 HOUR)) OR (vr.FormType = 1 AND vr.Year = YEAR(t.TransactionDate + INTERVAL 8 HOUR) AND vr.Period = QUARTER(t.TransactionDate + INTERVAL 8 HOUR))))), 0.00) - (COALESCE((SELECT ROUND(SUM(grl.VatAmount), 2) FROM Pur_GoodsReceiptLines grl INNER JOIN Pur_GoodsReceipts gr ON gr.Id = grl.GoodsReceiptId WHERE grl.VatClassification = 0 AND grl.QuantityReceived > 0 AND NOT EXISTS (SELECT 1 FROM Acc_VatReturns vr WHERE vr.FilingStatus >= 2 AND ((vr.FormType = 0 AND vr.Year = YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AND vr.Period = MONTH(gr.ReceivedDate + INTERVAL 8 HOUR)) OR (vr.FormType = 1 AND vr.Year = YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AND vr.Period = QUARTER(gr.ReceivedDate + INTERVAL 8 HOUR))))), 0.00) - COALESCE((SELECT ROUND(SUM(vrl.VatAmountReversal), 2) FROM Pur_VendorReturnLines vrl INNER JOIN Pur_VendorReturns vr ON vr.Id = vrl.VendorReturnId WHERE vrl.VatClassification = 0 AND vrl.QuantityReturned > 0 AND NOT EXISTS (SELECT 1 FROM Acc_VatReturns vatr WHERE vatr.FilingStatus >= 2 AND ((vatr.FormType = 0 AND vatr.Year = YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AND vatr.Period = MONTH(vr.ReturnDate + INTERVAL 8 HOUR)) OR (vatr.FormType = 1 AND vatr.Year = YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AND vatr.Period = QUARTER(vr.ReturnDate + INTERVAL 8 HOUR))))), 0.00))))) AS UnfiledVatDiff,
    (SELECT ABS(COALESCE((SELECT ROUND(SUM(CreditApplied), 2) FROM Pur_AccountsPayable), 0.00) - COALESCE((SELECT ROUND(SUM(TotalGrossAmount), 2) FROM Pur_VendorReturns WHERE SettlementMode = 'ApCredit'), 0.00))) AS ApCreditMismatch;
"@
        $tieParts = (($tieSql | & $mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --database="$dbName" --batch --skip-column-names 2>$null).Trim()) -split "`t"
        $tieLabels = @('UnbalancedEntries','ArDiff','ApDiff','InvDiff','EqDiff','OpRevDiff','OpExpDiff','UnfiledVatDiff','ApCreditMismatch')
        $tieBad = @()
        for ($i = 0; $i -lt $tieLabels.Count; $i++) {
            $v = [decimal]::Parse($tieParts[$i].Trim(), [System.Globalization.CultureInfo]::InvariantCulture)
            if ($v -ne 0D) { $tieBad += "$($tieLabels[$i])=$v" }
        }
        if ($tieBad.Count -eq 0) {
            PassLine "9-point GL/Sub-Ledger/VAT/AP-Credit tie-out = 0.00 on '$dbName'"
        } else {
            FailLine "Tie-out mismatch on '$dbName': $($tieBad -join ', ')"
        }

        $sumSql = "SELECT (SELECT CASE WHEN IsVatRegistered = 1 THEN 'VAT(12%)' ELSE 'NonVAT(3%)' END FROM Pos_VatConfiguration WHERE Id = 1), (SELECT COUNT(*) FROM Acc_JournalEntries), (SELECT COUNT(*) FROM Pos_OfficialReceipts), (SELECT COUNT(*) FROM Pur_VendorReturns), (SELECT COUNT(*) FROM Pur_RestockRequests), (SELECT COUNT(*) FROM Sys_ActivityLogs), (SELECT COUNT(*) FROM Pos_CashierShifts WHERE Status = 1);"
        $sp = (($sumSql | & $mysqlExe --host=127.0.0.1 --port=$dbPort --user=root --database="$dbName" --batch --skip-column-names 2>$null).Trim()) -split "`t"
        Write-Output "       Dataset ($dbName): Mode=$($sp[0]) | JEs=$($sp[1]) | ORs=$($sp[2]) | RTVs=$($sp[3]) | Restocks=$($sp[4]) | ActivityLogs=$($sp[5]) | OpenShifts=$($sp[6])"
        if ([int]$sp[1] -eq 0) {
            WarnLine "Database '$dbName' is unseeded (JEs=0) -- run SeedDefense before defense"
        }
        if ([int]$sp[6] -gt 0) {
            WarnLine "Open POS cashier shift(s) detected on '$dbName' ($($sp[6]))"
        }
    }
}

# 3. 4 Standalone Release EXEs, QuestPDF Native Runtime & 127.0.0.1 F5 Configs
$xenditKey = ''
foreach ($mod in @('VISTA.Procurement','VISTA.Inventory','VISTA.PointOfSale','VISTA.Accounting')) {
    $binDir = Join-Path $hostRepo "src\$mod\$mod\bin\Release\net10.0-windows"
    $exeOk = Test-Path (Join-Path $binDir "$mod.exe")
    $qpdfOk = (Test-Path (Join-Path $binDir 'QuestPDF.dll')) -and (Test-Path (Join-Path $binDir 'runtimes\win-x64\native\QuestPdfSkia.dll'))
    $cfgPath = Join-Path $hostRepo "src\$mod\$mod\appsettings.json"
    $cfgOk = $false
    if (Test-Path $cfgPath) {
        $rawCfg = Get-Content -Raw $cfgPath
        if ($rawCfg -match 'Server=127\.0\.0\.1' -and $rawCfg -match 'Database=vista_central' -and $rawCfg -notmatch 'CHANGE_ME') {
            $cfgOk = $true
        }
        if ($mod -eq 'VISTA.PointOfSale') {
            try {
                $parsedCfg = $rawCfg | ConvertFrom-Json
                if ($parsedCfg.PaymentGateway -and -not [string]::IsNullOrWhiteSpace([string]$parsedCfg.PaymentGateway.SecretKey)) {
                    $xenditKey = [string]$parsedCfg.PaymentGateway.SecretKey
                }
            } catch {}
        }
    }
    if ($exeOk -and $qpdfOk -and $cfgOk) {
        PassLine "${mod}: Release EXE + QuestPDF native + 127.0.0.1 F5 config OK"
    } else {
        FailLine "${mod}: exeOk=$exeOk qpdfOk=$qpdfOk cfgOk=$cfgOk"
    }
}

# 4. Git Repo Status
if ((Get-Command git -ErrorAction SilentlyContinue) -and (Test-Path "$hostRepo\.git")) {
    $branch = (& git -C $hostRepo rev-parse --abbrev-ref HEAD 2>$null)
    $sha = (& git -C $hostRepo rev-parse --short HEAD 2>$null)
    $dirty = @(& git -C $hostRepo status --short 2>$null).Count
    if ($dirty -eq 0) {
        PassLine "Host Git repo clean ($branch @ $sha)"
    } else {
        WarnLine "Host Git repo has $dirty uncommitted file(s) ($branch @ $sha)"
    }
} else {
    FailLine "Host Git repo missing at $hostRepo"
}

# 5. Xendit Sandbox Reachability (Advisory)
if ([string]::IsNullOrWhiteSpace($xenditKey)) {
    WarnLine "Xendit PaymentGateway:SecretKey not configured in VISTA.PointOfSale/appsettings.json"
} else {
    try {
        $authB64 = [Convert]::ToBase64String([System.Text.Encoding]::ASCII.GetBytes($xenditKey.Trim() + ':'))
        $resp = Invoke-WebRequest -Uri 'https://api.xendit.co/v2/invoices?limit=1' -Headers @{ Authorization = "Basic $authB64" } -TimeoutSec 5 -UseBasicParsing
        if ([int]$resp.StatusCode -eq 200) {
            PassLine "Xendit sandbox reachable (HTTP 200)"
        } else {
            WarnLine "Xendit sandbox returned HTTP $([int]$resp.StatusCode)"
        }
    } catch {
        WarnLine "Xendit sandbox unreachable (offline fallback: Cash/Utang checkout remains ready)"
    }
}

# 6. .NET 10 Runtime, Visual Studio 2026 & Default Printer
$deskRuntimes = @(& dotnet --list-runtimes 2>$null | Where-Object { $_ -match 'Microsoft\.WindowsDesktop\.App 10\.' })
if ($deskRuntimes.Count -gt 0) {
    PassLine ".NET 10 WindowsDesktop runtime present"
} else {
    FailLine ".NET 10 WindowsDesktop runtime missing"
}

$vsWhere = 'C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe'
$vsFound = $false
$vsInst = ''
if (Test-Path $vsWhere) {
    $vsInst = & $vsWhere -latest -property installationPath 2>$null
    if (-not [string]::IsNullOrWhiteSpace($vsInst)) { $vsFound = $true }
}
if ($vsFound) {
    PassLine "Visual Studio installation detected ($vsInst)"
} else {
    WarnLine "Visual Studio 2026 not detected via vswhere (install VS 2026 for F5; Release EXEs already built)"
}

try {
    $defPrn = (Get-CimInstance Win32_Printer -ErrorAction SilentlyContinue | Where-Object { $_.Default -eq $true } | Select-Object -First 1 -ExpandProperty Name)
    if ([string]::IsNullOrWhiteSpace($defPrn)) {
        WarnLine "No default printer configured (POS falls back to ReceiptPreviewDialog)"
    } elseif ($defPrn -eq 'VISTA-QA-Null') {
        WarnLine "Default printer is still 'VISTA-QA-Null' (restore real printer or use ReceiptPreviewDialog)"
    } else {
        PassLine "Default printer: '$defPrn'"
    }
} catch {}

Write-Output "SUMMARY: fail=$failCount warn=$warnCount"
if ($failCount -gt 0) { exit 1 } else { exit 0 }
'@.Replace('__DATABASE__', $Database).Replace('__DB_PORT__', "$dbPort").Replace('__HOST_REPO__', $hostRepo)
    $localTmp = [System.IO.Path]::Combine([System.IO.Path]::GetTempPath(), "vista_defense_ready_$([guid]::NewGuid().ToString('N')).ps1")
    $remoteTmp = "$($profile.hostWorkRoot)/tmp_defense_ready.ps1"
    [System.IO.File]::WriteAllText($localTmp, $defenseScript, $utf8NoBom)
    try {
        Copy-ToVistaHost -Profile $profile -LocalPath $localTmp -RemotePath $remoteTmp
        $runner = "& { powershell -NoProfile -ExecutionPolicy Bypass -File '$remoteTmp'; `$ec = `$LASTEXITCODE; Remove-Item '$remoteTmp' -Force -ErrorAction SilentlyContinue; exit `$ec }"
        $res = Invoke-VistaHostSsh -Profile $profile -ScriptText $runner -TimeoutSeconds $TimeoutSeconds
    } finally {
        Remove-Item -Path $localTmp -Force -ErrorAction SilentlyContinue
    }
    if (-not [string]::IsNullOrWhiteSpace($res.StdOut)) {
        Write-Output $res.StdOut.TrimEnd()
    }
    if (-not [string]::IsNullOrWhiteSpace($res.StdErr) -and $res.ExitCode -ne 0) {
        Write-Error $res.StdErr.TrimEnd()
    }
    exit $res.ExitCode
}

if (-not [string]::IsNullOrWhiteSpace($ScriptFile)) {
    if (-not (Test-Path $ScriptFile)) {
        Write-Error "ScriptFile not found: $ScriptFile"
        exit 1
    }
    $Command = [System.IO.File]::ReadAllText($ScriptFile, $utf8NoBom)
}

if ([string]::IsNullOrWhiteSpace($Command)) {
    Write-Error "Specify -HealthCheck, -DefenseReady, -Command, or -ScriptFile."
    exit 1
}

$res = Invoke-VistaHostSsh -Profile $profile -ScriptText $Command -TimeoutSeconds $TimeoutSeconds
if (-not [string]::IsNullOrWhiteSpace($res.StdOut)) {
    Write-Output $res.StdOut.TrimEnd()
}
if (-not [string]::IsNullOrWhiteSpace($res.StdErr)) {
    if ($res.ExitCode -ne 0) {
        Write-Error $res.StdErr.TrimEnd()
    } else {
        $filteredErr = ($res.StdErr -split "`r?`n" | Where-Object {
            -not [string]::IsNullOrWhiteSpace($_) -and
            $_ -notmatch '^#< CLIXML' -and
            $_ -notmatch '^<Objs ' -and
            $_ -notmatch '^Warning: Permanently added '
        }) -join "`n"
        if (-not [string]::IsNullOrWhiteSpace($filteredErr)) {
            Write-Warning $filteredErr.TrimEnd()
        }
    }
}
exit $res.ExitCode
