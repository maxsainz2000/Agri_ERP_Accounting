param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('audit', 'inject', 'teardown')]
    [string]$Mode,

    [ValidateSet('procurement', 'inventory', 'pos', 'accounting', 'synergy')]
    [string]$Scope = 'synergy',

    [ValidateSet('bump-rowversion', 'bump-product-price', 'hold-lock', 'tamper-sale-line', 'probe-bir-triggers', 'unlock-user')]
    [string]$Verb,

    [string]$Table = '',
    [int]$Id = 0,
    [decimal]$Delta = 50.00D,
    [string]$SeqKey = '',
    [string]$TerminalId = '',
    [int]$FiscalYear = 0,
    [int]$Seconds = 2,
    [int]$LineId = 0,
    [string]$Username = '',

    [string]$OutDir = '',
    [string]$Label = '',
    [string]$Since = '',

    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [string]$ClientExe = ''
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom
$invCulture = [System.Globalization.CultureInfo]::InvariantCulture

# Hardcoded fail-closed target database
$Database = 'vista_test'
$AuditUser = 'vista_test_acc'
$AuditPwd = 'VistaTestAcc!2026'

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$stageRoot = Join-Path $repoRoot 'artifacts\qa-stage'

# Resolve MariaDB/MySQL CLI client
$resolvedExe = $null
if (-not [string]::IsNullOrWhiteSpace($ClientExe)) {
    if (-not (Test-Path $ClientExe)) {
        Write-Error "Specified -ClientExe does not exist: $ClientExe"
        exit 1
    }
    $resolvedExe = $ClientExe
} else {
    foreach ($candidate in @('mariadb', 'mysql')) {
        $cmd = Get-Command $candidate -ErrorAction SilentlyContinue
        if ($null -ne $cmd) {
            $resolvedExe = $cmd.Source
            break
        }
    }
    if ($null -eq $resolvedExe) {
        $xamppDefault = 'C:\xampp\mysql\bin\mysql.exe'
        if (Test-Path $xamppDefault) {
            $resolvedExe = $xamppDefault
        }
    }
}
if ([string]::IsNullOrWhiteSpace($resolvedExe) -and $Mode -ne 'teardown') {
    Write-Error "No MariaDB/MySQL CLI client found (checked mariadb, mysql, C:\xampp\mysql\bin\mysql.exe)."
    exit 1
}

function Invoke-VistaSql {
    param(
        [string]$SqlContent,
        [string]$User,
        [string]$Password,
        [switch]$SkipColumnNames,
        [switch]$AllowError
    )

    $guardHeader = @'
DELIMITER $$
BEGIN NOT ATOMIC
    IF DATABASE() <> 'vista_test' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'qa_probe refused: target database must be vista_test.';
    END IF;
END$$
DELIMITER ;
'@
    $guardedSql = $guardHeader + "`n" + $SqlContent

    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add("--host=$DbHost")
    $argList.Add("--port=$Port")
    $argList.Add("--user=$User")
    $argList.Add("--default-character-set=utf8mb4")
    $argList.Add("--batch")
    if ($SkipColumnNames) {
        $argList.Add("--skip-column-names")
    } else {
        $argList.Add("--raw")
    }
    if (-not [string]::IsNullOrEmpty($Password)) {
        $argList.Add("--password=$Password")
    }
    $argList.Add("--database=$Database")

    $psi = [System.Diagnostics.ProcessStartInfo]::new()
    $psi.FileName = $resolvedExe
    $psi.Arguments = (($argList | ForEach-Object {
        if ($_ -match '[\s"]') { '"' + $_.Replace('"', '\"') + '"' } else { $_ }
    }) -join ' ')
    $psi.UseShellExecute = $false
    $psi.RedirectStandardInput = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = $utf8NoBom
    $psi.StandardErrorEncoding = $utf8NoBom
    $psi.CreateNoWindow = $true

    $proc = [System.Diagnostics.Process]::new()
    $proc.StartInfo = $psi
    [void]$proc.Start()

    $writer = [System.IO.StreamWriter]::new($proc.StandardInput.BaseStream, $utf8NoBom)
    $writer.Write($guardedSql)
    $writer.Flush()
    $writer.Close()

    $stdout = $proc.StandardOutput.ReadToEnd()
    $stderr = $proc.StandardError.ReadToEnd()
    $proc.WaitForExit()

    if ($proc.ExitCode -ne 0 -and -not $AllowError) {
        Write-Error "MariaDB exited with code $($proc.ExitCode): $stderr"
        exit 1
    }

    return [pscustomobject]@{
        ExitCode = $proc.ExitCode
        StdOut   = $stdout
        StdErr   = $stderr
    }
}

function Invoke-AuditRows([string]$SqlQuery) {
    $res = Invoke-VistaSql -SqlContent $SqlQuery -User $AuditUser -Password $AuditPwd
    $lines = @($res.StdOut -split "`r?`n" | Where-Object { $_ -ne '' })
    if ($lines.Count -lt 2) { return @() }
    $headers = $lines[0] -split "`t"
    $rows = [System.Collections.Generic.List[object]]::new()
    for ($i = 1; $i -lt $lines.Count; $i++) {
        $cols = $lines[$i] -split "`t", $headers.Count
        $obj = [ordered]@{}
        for ($c = 0; $c -lt $headers.Count; $c++) {
            $val = if ($c -lt $cols.Count) { $cols[$c] } else { '' }
            if ($val -eq 'NULL') { $val = $null }
            $obj[$headers[$c]] = $val
        }
        $rows.Add([pscustomobject]$obj)
    }
    return $rows.ToArray()
}

function Escape-JsonCompact([string]$s) {
    if ($null -eq $s) { return '""' }
    $sb = [System.Text.StringBuilder]::new()
    [void]$sb.Append('"')
    foreach ($ch in $s.ToCharArray()) {
        $code = [int][char]$ch
        switch ($code) {
            34 { [void]$sb.Append('\"') }
            92 { [void]$sb.Append('\\') }
            8  { [void]$sb.Append('\b') }
            12 { [void]$sb.Append('\f') }
            10 { [void]$sb.Append('\n') }
            13 { [void]$sb.Append('\r') }
            9  { [void]$sb.Append('\t') }
            default {
                if ($code -lt 32) {
                    [void]$sb.AppendFormat('\u{0:x4}', $code)
                } else {
                    [void]$sb.Append($ch)
                }
            }
        }
    }
    [void]$sb.Append('"')
    return $sb.ToString()
}

function Format-Dec4([string]$raw) {
    $d = [decimal]::Parse($raw, $invCulture)
    return $d.ToString('0.0000', $invCulture)
}

function Get-Sha256Hex([string]$text) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $bytes = $utf8NoBom.GetBytes($text)
        $hashBytes = $sha.ComputeHash($bytes)
        return ([System.BitConverter]::ToString($hashBytes)).Replace('-', '').ToLowerInvariant()
    } finally {
        $sha.Dispose()
    }
}

# 22-table RowVersion closed allowlist
$rowVersionAllowlist = @{
    'Pur_Vendors'              = @{ PkType = 'Id' }
    'Pur_PurchaseOrders'       = @{ PkType = 'Id' }
    'Pur_AccountsPayable'      = @{ PkType = 'Id' }
    'Pur_VendorProducts'       = @{ PkType = 'Id' }
    'Pur_ReorderConfigs'       = @{ PkType = 'Id' }
    'Pur_OrderSequences'       = @{ PkType = 'SeqKey' }
    'Pur_RestockRequests'      = @{ PkType = 'Id' }
    'Pur_VendorReturns'        = @{ PkType = 'Id' }
    'Inv_ProductCategories'    = @{ PkType = 'Id' }
    'Inv_Products'             = @{ PkType = 'Id' }
    'Inv_StockAlertConfigs'    = @{ PkType = 'Id' }
    'Inv_StockBatches'         = @{ PkType = 'Id' }
    'Pos_CreditAccounts'       = @{ PkType = 'Id' }
    'Pos_VatConfiguration'     = @{ PkType = 'Id' }
    'Pos_CashierShifts'        = @{ PkType = 'Id' }
    'Pos_PaymentIntents'       = @{ PkType = 'Id' }
    'Pos_ReceiptSequence'      = @{ PkType = 'Id' }
    'Pos_TransactionSequences' = @{ PkType = 'TerminalYear' }
    'Pos_SalesTransactions'    = @{ PkType = 'Id' }
    'Acc_FinancialPeriods'     = @{ PkType = 'Id' }
    'Acc_VatReturns'           = @{ PkType = 'Id' }
    'Sys_UserAccounts'         = @{ PkType = 'Id' }
}

function Get-AllowlistedWhereClause {
    param([string]$TargetTable)

    if (-not $rowVersionAllowlist.ContainsKey($TargetTable)) {
        Write-Error "Table '$TargetTable' is NOT in the closed 22-table RowVersion allowlist."
        exit 1
    }
    $meta = $rowVersionAllowlist[$TargetTable]
    switch ($meta.PkType) {
        'Id' {
            if ($Id -le 0) {
                Write-Error "Table '$TargetTable' requires -Id > 0."
                exit 1
            }
            return @{ Where = "Id = $Id"; KeyLabel = "Id=$Id" }
        }
        'SeqKey' {
            if ([string]::IsNullOrWhiteSpace($SeqKey) -or $SeqKey -notmatch '^[A-Za-z0-9_-]+$') {
                Write-Error "Table 'Pur_OrderSequences' requires -SeqKey matching ^[A-Za-z0-9_-]+$."
                exit 1
            }
            return @{ Where = "SeqKey = '$SeqKey'"; KeyLabel = "SeqKey=$SeqKey" }
        }
        'TerminalYear' {
            if ([string]::IsNullOrWhiteSpace($TerminalId) -or $TerminalId -notmatch '^[A-Za-z0-9_-]+$' -or $FiscalYear -lt 2000) {
                Write-Error "Table 'Pos_TransactionSequences' requires -TerminalId (^[A-Za-z0-9_-]+$) and -FiscalYear >= 2000."
                exit 1
            }
            return @{ Where = "TerminalId = '$TerminalId' AND FiscalYear = $FiscalYear"; KeyLabel = "TerminalId=$TerminalId,FiscalYear=$FiscalYear" }
        }
    }
}

function Invoke-ReceiptChainAudit([System.Collections.Generic.List[object]]$Violations) {
    $receipts = Invoke-AuditRows @"
SELECT
    r.Id AS ReceiptId,
    r.TransactionId,
    r.ReceiptNumber,
    DATE_FORMAT(r.IssueDate, '%Y-%m-%dT%H:%i:%s.%fZ') AS IssueDateIso,
    COALESCE(r.BusinessTIN, '') AS BusinessTIN,
    r.TotalAmount,
    r.VatAmount,
    r.IntegrityHash AS ReceiptIntegrityHash,
    CASE WHEN ri.Id IS NULL THEN 0 ELSE 1 END AS HasIntegrityRecord,
    COALESCE(ri.PreviousHash, '') AS PreviousHash,
    COALESCE(ri.IntegrityHash, '') AS StoredIntegrityHash,
    COALESCE(ri.CanonicalPayload, '') AS StoredCanonicalPayload
FROM Pos_OfficialReceipts r
LEFT JOIN Pos_ReceiptIntegrity ri ON ri.ReceiptId = r.Id
ORDER BY r.Id ASC;
"@

    $linesAll = Invoke-AuditRows @"
SELECT
    TransactionId,
    ProductId,
    Quantity,
    UnitPrice,
    LineTotal
FROM Pos_SalesTransactionLines
ORDER BY TransactionId ASC, ProductId ASC, Id ASC;
"@

    $linesByTx = @{}
    foreach ($ln in $linesAll) {
        $txKey = [string]$ln.TransactionId
        if (-not $linesByTx.ContainsKey($txKey)) {
            $linesByTx[$txKey] = [System.Collections.Generic.List[object]]::new()
        }
        $linesByTx[$txKey].Add($ln)
    }

    $expectedPrevHash = ('0' * 64)
    $validCount = 0
    foreach ($r in $receipts) {
        $rid = [string]$r.ReceiptId
        $rNum = [string]$r.ReceiptNumber
        if ([int]$r.HasIntegrityRecord -ne 1) {
            $Violations.Add([pscustomobject]@{
                scope  = 'receipt-chain'
                kind   = 'MissingIntegrityRecord'
                entity = "Pos_OfficialReceipts($rid/$rNum)"
                detail = 'Missing Pos_ReceiptIntegrity row.'
            })
            $expectedPrevHash = [string]$r.ReceiptIntegrityHash
            continue
        }

        if ([string]$r.PreviousHash -cne $expectedPrevHash) {
            $Violations.Add([pscustomobject]@{
                scope  = 'receipt-chain'
                kind   = 'ChainBreak'
                entity = "Pos_OfficialReceipts($rid/$rNum)"
                detail = "Expected PreviousHash '$expectedPrevHash', found '$($r.PreviousHash)'."
            })
        } else {
            $storedRecomputed = Get-Sha256Hex (([string]$r.StoredCanonicalPayload) + ([string]$r.PreviousHash))
            if (([string]$r.ReceiptIntegrityHash -cne [string]$r.StoredIntegrityHash) -or
                ($storedRecomputed -cne [string]$r.StoredIntegrityHash)) {
                $Violations.Add([pscustomobject]@{
                    scope  = 'receipt-chain'
                    kind   = 'HashMismatch'
                    entity = "Pos_OfficialReceipts($rid/$rNum)"
                    detail = "Stored hash mismatch: expected '$storedRecomputed', Receipt='$($r.ReceiptIntegrityHash)', Integrity='$($r.StoredIntegrityHash)'."
                })
            } else {
                $txKey = [string]$r.TransactionId
                $txLines = if ($linesByTx.ContainsKey($txKey)) { $linesByTx[$txKey] } else { @() }
                $itemsJsonParts = [System.Collections.Generic.List[string]]::new()
                foreach ($item in $txLines) {
                    $itemJson = '{"ProductId":' + [int]$item.ProductId +
                        ',"Qty":' + [int]$item.Quantity +
                        ',"UnitPrice":' + (Escape-JsonCompact (Format-Dec4 ([string]$item.UnitPrice))) +
                        ',"LineTotal":' + (Escape-JsonCompact (Format-Dec4 ([string]$item.LineTotal))) + '}'
                    $itemsJsonParts.Add($itemJson)
                }
                $tinTrimmed = if ($null -eq $r.BusinessTIN) { '' } else { ([string]$r.BusinessTIN).Trim() }
                $liveCanonical = '{"ReceiptNumber":' + (Escape-JsonCompact $rNum) +
                    ',"IssueDate":' + (Escape-JsonCompact ([string]$r.IssueDateIso)) +
                    ',"TransactionId":' + [int]$r.TransactionId +
                    ',"BusinessTIN":' + (Escape-JsonCompact $tinTrimmed) +
                    ',"TotalAmount":' + (Escape-JsonCompact (Format-Dec4 ([string]$r.TotalAmount))) +
                    ',"VatAmount":' + (Escape-JsonCompact (Format-Dec4 ([string]$r.VatAmount))) +
                    ',"Items":[' + ($itemsJsonParts -join ',') + ']}'
                $liveHash = Get-Sha256Hex ($liveCanonical + ([string]$r.PreviousHash))
                if ($liveHash -cne [string]$r.StoredIntegrityHash) {
                    $Violations.Add([pscustomobject]@{
                        scope  = 'receipt-chain'
                        kind   = 'PayloadMismatch'
                        entity = "Pos_OfficialReceipts($rid/$rNum)"
                        detail = "Live payload hash '$liveHash' != stored '$($r.StoredIntegrityHash)'."
                    })
                } else {
                    $validCount++
                }
            }
        }
        $expectedPrevHash = [string]$r.StoredIntegrityHash
    }

    return [ordered]@{
        totalReceipts = $receipts.Count
        validReceipts = $validCount
        lastHash      = $expectedPrevHash
    }
}

switch ($Mode) {
    'audit' {
        $violations = [System.Collections.Generic.List[object]]::new()
        $sections = [ordered]@{}

        $runProc = ($Scope -eq 'procurement' -or $Scope -eq 'synergy')
        $runInv  = ($Scope -eq 'inventory' -or $Scope -eq 'synergy')
        $runPos  = ($Scope -eq 'pos' -or $Scope -eq 'synergy')
        $runAcc  = ($Scope -eq 'accounting' -or $Scope -eq 'synergy')

        if ($runProc) {
            $poMismatches = Invoke-AuditRows @"
SELECT po.Id, po.OrderNumber, po.TotalAmount, COALESCE(SUM(l.LineTotal), 0) AS LinesSum
FROM Pur_PurchaseOrders po
LEFT JOIN Pur_PurchaseOrderLines l ON l.PurchaseOrderId = po.Id
WHERE po.IsDeleted = 0
GROUP BY po.Id, po.OrderNumber, po.TotalAmount
HAVING ABS(po.TotalAmount - COALESCE(SUM(l.LineTotal), 0)) > 0.0001;
"@
            foreach ($m in $poMismatches) {
                $violations.Add([pscustomobject]@{ scope = 'procurement'; kind = 'PoTotalMismatch'; entity = "Pur_PurchaseOrders($($m.Id)/$($m.OrderNumber))"; detail = "Header=$($m.TotalAmount), LinesSum=$($m.LinesSum)" })
            }

            $apMismatches = Invoke-AuditRows @"
SELECT Id, PurchaseOrderId, TotalAmount, AmountPaid, CreditApplied, Balance, IsPaid
FROM Pur_AccountsPayable
WHERE ABS((TotalAmount - AmountPaid - CreditApplied) - Balance) > 0.0001
   OR (IsPaid = 1 AND ABS(Balance) > 0.0001)
   OR (IsPaid = 0 AND ABS(Balance) <= 0.0001);
"@
            foreach ($ap in $apMismatches) {
                $violations.Add([pscustomobject]@{ scope = 'procurement'; kind = 'ApBalanceParity'; entity = "Pur_AccountsPayable($($ap.Id))"; detail = "Total=$($ap.TotalAmount), Paid=$($ap.AmountPaid), Credit=$($ap.CreditApplied), Bal=$($ap.Balance), IsPaid=$($ap.IsPaid)" })
            }

            $grLineMismatches = Invoke-AuditRows @"
SELECT
    gr.Id AS ReceiptId,
    gr.ReceiptNumber,
    grl.Id AS ReceiptLineId,
    grl.ProductId,
    grl.QuantityOrdered AS GrOrdered,
    grl.QuantityReceived,
    grl.HasDiscrepancy,
    pol.QuantityOrdered AS PoOrdered
FROM Pur_GoodsReceiptLines grl
JOIN Pur_GoodsReceipts gr ON gr.Id = grl.GoodsReceiptId
LEFT JOIN Pur_PurchaseOrderLines pol ON pol.PurchaseOrderId = gr.PurchaseOrderId AND pol.ProductId = grl.ProductId
WHERE grl.QuantityReceived < 0
   OR pol.Id IS NULL
   OR grl.QuantityOrdered <> pol.QuantityOrdered
   OR grl.HasDiscrepancy <> (CASE WHEN grl.QuantityReceived <> grl.QuantityOrdered THEN 1 ELSE 0 END);
"@
            foreach ($gm in $grLineMismatches) {
                $violations.Add([pscustomobject]@{ scope = 'procurement'; kind = 'GoodsReceiptLineParity'; entity = "Pur_GoodsReceiptLines($($gm.ReceiptLineId)/$($gm.ReceiptNumber))"; detail = "Prod=$($gm.ProductId), GrOrd=$($gm.GrOrdered), PoOrd=$($gm.PoOrdered), Recv=$($gm.QuantityReceived), Disc=$($gm.HasDiscrepancy)" })
            }

            $grApRows = Invoke-AuditRows @"
SELECT
    gr.Id AS ReceiptId,
    gr.PurchaseOrderId,
    gr.ReceiptNumber,
    COALESCE(SUM(grl.QuantityReceived * grl.UnitCost), 0) AS RawReceiptTotal,
    ap.Id AS ApId,
    ap.TotalAmount AS ApTotal
FROM Pur_GoodsReceipts gr
LEFT JOIN Pur_GoodsReceiptLines grl ON grl.GoodsReceiptId = gr.Id
LEFT JOIN Pur_AccountsPayable ap ON ap.PurchaseOrderId = gr.PurchaseOrderId
GROUP BY gr.Id, gr.PurchaseOrderId, gr.ReceiptNumber, ap.Id, ap.TotalAmount;
"@
            foreach ($ga in $grApRows) {
                if ($null -eq $ga.ApId) {
                    $violations.Add([pscustomobject]@{ scope = 'procurement'; kind = 'GoodsReceiptApParity'; entity = "Pur_GoodsReceipts($($ga.ReceiptId)/$($ga.ReceiptNumber))"; detail = "Missing Pur_AccountsPayable for PurchaseOrderId=$($ga.PurchaseOrderId)" })
                } else {
                    $expectedAp = [Math]::Round([decimal]::Parse([string]$ga.RawReceiptTotal, $invCulture), 2, [MidpointRounding]::ToEven)
                    $actualAp = [decimal]::Parse([string]$ga.ApTotal, $invCulture)
                    if ([Math]::Abs($expectedAp - $actualAp) -gt 0.0001D) {
                        $violations.Add([pscustomobject]@{ scope = 'procurement'; kind = 'GoodsReceiptApParity'; entity = "Pur_GoodsReceipts($($ga.ReceiptId)/$($ga.ReceiptNumber))"; detail = "ExpectedAP=$expectedAp, ActualAP=$actualAp" })
                    }
                }
            }

            $markupRows = Invoke-AuditRows @"
SELECT
    ph.Id AS PriceHistoryId,
    ph.ProductId,
    ph.NewPrice,
    gr.ReceiptNumber,
    grl.VatClassification,
    grl.VatAmount,
    sb.UnitCost AS BatchUnitCost,
    p.DefaultVatTreatment,
    vc.IsVatRegistered,
    vc.VatRate
FROM Inv_ProductPriceHistory ph
JOIN Pur_GoodsReceipts gr ON ph.Reason = CONCAT('Auto-markup on ', gr.ReceiptNumber)
JOIN Pur_GoodsReceiptLines grl ON grl.GoodsReceiptId = gr.Id AND grl.ProductId = ph.ProductId
JOIN Inv_StockBatches sb ON sb.SourcePurchaseOrderId = gr.PurchaseOrderId AND sb.ProductId = ph.ProductId AND sb.CreatedAt = ph.ChangedAt
JOIN Inv_Products p ON p.Id = ph.ProductId
JOIN Pos_VatConfiguration vc ON vc.Id = 1;
"@
            foreach ($mk in $markupRows) {
                $batchCost = [Math]::Round([decimal]::Parse([string]$mk.BatchUnitCost, $invCulture), 4, [MidpointRounding]::ToEven)
                $vatRate = [decimal]::Parse([string]$mk.VatRate, $invCulture)
                $newPrice = [decimal]::Parse([string]$mk.NewPrice, $invCulture)
                $isVatReg = ([int]$mk.IsVatRegistered -eq 1)
                $defaultTreatment = [int]$mk.DefaultVatTreatment
                $expectedPrice = if ($isVatReg -and $defaultTreatment -eq 0) {
                    [Math]::Max(0.01D, [Math]::Round($batchCost * 1.20D * (1D + $vatRate), 2, [MidpointRounding]::ToEven))
                } else {
                    [Math]::Max(0.01D, [Math]::Round($batchCost * 1.20D, 2, [MidpointRounding]::ToEven))
                }
                if ([Math]::Abs($newPrice - $expectedPrice) -gt 0.0001D) {
                    $violations.Add([pscustomobject]@{ scope = 'procurement'; kind = 'IntakeAutoMarkupParity'; entity = "Inv_ProductPriceHistory($($mk.PriceHistoryId)/Prod=$($mk.ProductId))"; detail = "NewPrice=$newPrice, Expected=$expectedPrice, BatchCost=$batchCost, Receipt=$($mk.ReceiptNumber)" })
                }
            }

            $procSummary = Invoke-AuditRows @"
SELECT
    (SELECT COUNT(*) FROM Pur_PurchaseOrders WHERE IsDeleted = 0) AS ActivePOs,
    (SELECT COUNT(*) FROM Pur_GoodsReceipts) AS GoodsReceipts,
    (SELECT COALESCE(SUM(Balance), 0) FROM Pur_AccountsPayable) AS TotalApBalance;
"@
            $sections['procurement'] = $procSummary[0]
        }

        if ($runInv) {
            $negBatches = Invoke-AuditRows "SELECT Id, ProductId, QuantityRemaining FROM Inv_StockBatches WHERE QuantityRemaining < 0;"
            foreach ($nb in $negBatches) {
                $violations.Add([pscustomobject]@{ scope = 'inventory'; kind = 'NegativeBatchQty'; entity = "Inv_StockBatches($($nb.Id))"; detail = "QtyRemaining=$($nb.QuantityRemaining)" })
            }

            $viewDrift = Invoke-AuditRows @"
SELECT
    v.ProductId,
    v.ProductName,
    v.CurrentQuantity AS ViewQty,
    COALESCE(SUM(CASE
        WHEN b.QuantityRemaining > 0
         AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
        THEN b.QuantityRemaining ELSE 0 END), 0) AS BatchNonExpiredQty
FROM v_CurrentStock v
LEFT JOIN Inv_StockBatches b ON b.ProductId = v.ProductId
GROUP BY v.ProductId, v.ProductName, v.CurrentQuantity
HAVING v.CurrentQuantity <> BatchNonExpiredQty;
"@
            foreach ($vd in $viewDrift) {
                $violations.Add([pscustomobject]@{ scope = 'inventory'; kind = 'CurrentStockViewDrift'; entity = "Inv_Products($($vd.ProductId))"; detail = "View=$($vd.ViewQty), Batch=$($vd.BatchNonExpiredQty)" })
            }

            $movementDrift = Invoke-AuditRows @"
SELECT
    p.Id AS ProductId,
    p.Sku,
    COALESCE((SELECT SUM(b.QuantityRemaining) FROM Inv_StockBatches b WHERE b.ProductId = p.Id), 0) AS TotalBatchRemaining,
    COALESCE((SELECT SUM(m.Quantity) FROM Inv_StockMovements m WHERE m.ProductId = p.Id), 0) AS NetMovements
FROM Inv_Products p
WHERE p.IsDeleted = 0
HAVING TotalBatchRemaining <> NetMovements;
"@
            foreach ($md in $movementDrift) {
                $violations.Add([pscustomobject]@{ scope = 'inventory'; kind = 'MovementLedgerDrift'; entity = "Inv_Products($($md.ProductId)/$($md.Sku))"; detail = "BatchRem=$($md.TotalBatchRemaining), NetMovements=$($md.NetMovements)" })
            }

            $shrinkMismatch = Invoke-AuditRows @"
SELECT
    COALESCE((SELECT SUM(TotalValue) FROM Inv_ShrinkageRecords), 0) AS ShrinkageSum,
    COALESCE((SELECT SUM(Amount) FROM Acc_ExpenseRecords WHERE Category = 'Shrinkage'), 0) AS ExpenseShrinkageSum
HAVING ABS(ShrinkageSum - ExpenseShrinkageSum) > 0.0001;
"@
            foreach ($sm in $shrinkMismatch) {
                $violations.Add([pscustomobject]@{ scope = 'inventory'; kind = 'ShrinkageExpenseDrift'; entity = 'Inv_ShrinkageRecords'; detail = "Shrinkage=$($sm.ShrinkageSum), AccExpense=$($sm.ExpenseShrinkageSum)" })
            }

            $fifoViolations = Invoke-AuditRows @"
SELECT
    sc.Id AS SaleCogsId,
    sc.TransactionId,
    sc.ProductId,
    sc.BatchId AS UsedBatchId,
    b_new.ReceiptDate AS UsedReceiptDate,
    b_old.Id AS OlderBatchId,
    b_old.ReceiptDate AS OlderReceiptDate,
    b_old.QuantityRemaining AS OlderRemaining
FROM Inv_SaleCogs sc
JOIN Inv_StockBatches b_new ON b_new.Id = sc.BatchId
JOIN Inv_StockBatches b_old ON b_old.ProductId = sc.ProductId
WHERE (b_old.ReceiptDate < b_new.ReceiptDate OR (b_old.ReceiptDate = b_new.ReceiptDate AND b_old.Id < b_new.Id))
  AND b_old.ReceiptDate <= sc.DeductedAt
  AND (b_old.ExpiryDate IS NULL OR b_old.ExpiryDate >= (TIMESTAMP(DATE(sc.DeductedAt + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
  AND b_old.QuantityRemaining > 0
  AND NOT EXISTS (
      SELECT 1 FROM Inv_StockMovements m
      WHERE m.ProductId = sc.ProductId
        AND m.MovementType IN ('Return', 'Adjustment')
        AND m.OccurredAt >= sc.DeductedAt
  );
"@
            foreach ($fv in $fifoViolations) {
                $violations.Add([pscustomobject]@{ scope = 'inventory'; kind = 'FifoConsumptionOrder'; entity = "Inv_SaleCogs($($fv.SaleCogsId)/Tx=$($fv.TransactionId)/Prod=$($fv.ProductId))"; detail = "UsedBatch=$($fv.UsedBatchId) while OlderBatch=$($fv.OlderBatchId) still has QtyRemaining=$($fv.OlderRemaining)" })
            }

            $invSummary = Invoke-AuditRows @"
SELECT
    (SELECT COALESCE(SUM(CurrentQuantity), 0) FROM v_CurrentStock) AS TotalSellableUnits,
    (SELECT COALESCE(SUM(TotalValue), 0) FROM v_InventoryValuation) AS TotalValuation,
    (SELECT COUNT(*) FROM Inv_ShrinkageRecords) AS ShrinkageCount;
"@
            $sections['inventory'] = $invSummary[0]
        }

        if ($runPos) {
            $txMismatch = Invoke-AuditRows @"
SELECT
    t.Id,
    t.TransactionNumber,
    t.SubTotal,
    t.DiscountAmount,
    t.TotalAmount,
    COALESCE(SUM(l.LineTotal), 0) AS LinesSum
FROM Pos_SalesTransactions t
LEFT JOIN Pos_SalesTransactionLines l ON l.TransactionId = t.Id
WHERE t.IsVoided = 0
GROUP BY t.Id, t.TransactionNumber, t.SubTotal, t.DiscountAmount, t.TotalAmount
HAVING ABS((t.SubTotal - t.DiscountAmount) - t.TotalAmount) > 0.0001
    OR ABS(t.TotalAmount - COALESCE(SUM(l.LineTotal), 0)) > 0.0001;
"@
            foreach ($tm in $txMismatch) {
                $violations.Add([pscustomobject]@{ scope = 'pos'; kind = 'TransactionTotalMismatch'; entity = "Pos_SalesTransactions($($tm.Id)/$($tm.TransactionNumber))"; detail = "Total=$($tm.TotalAmount), LinesSum=$($tm.LinesSum)" })
            }

            $vatSplitMismatch = Invoke-AuditRows @"
SELECT
    t.Id,
    t.TransactionNumber,
    t.IsVatRegisteredSnapshot,
    t.VatableSales,
    t.VatExemptSales,
    t.ZeroRatedSales,
    t.VatAmount,
    t.TotalAmount,
    COALESCE(SUM(l.VatableAmount), 0) AS LinesVatable,
    COALESCE(SUM(l.VatExemptAmount), 0) AS LinesExempt,
    COALESCE(SUM(l.ZeroRatedAmount), 0) AS LinesZeroRated,
    COALESCE(SUM(l.OutputVat), 0) AS LinesVat
FROM Pos_SalesTransactions t
LEFT JOIN Pos_SalesTransactionLines l ON l.TransactionId = t.Id
WHERE t.IsVoided = 0
GROUP BY t.Id, t.TransactionNumber, t.IsVatRegisteredSnapshot, t.VatableSales, t.VatExemptSales, t.ZeroRatedSales, t.VatAmount, t.TotalAmount
HAVING ABS((t.VatableSales + t.VatExemptSales + t.ZeroRatedSales + t.VatAmount) - t.TotalAmount) > 0.0001
    OR (t.IsVatRegisteredSnapshot = 0 AND (ABS(t.VatableSales) > 0.0001 OR ABS(t.VatAmount) > 0.0001))
    OR ABS(t.VatableSales - COALESCE(SUM(l.VatableAmount), 0)) > 0.0001
    OR ABS(t.VatExemptSales - COALESCE(SUM(l.VatExemptAmount), 0)) > 0.0001
    OR ABS(t.ZeroRatedSales - COALESCE(SUM(l.ZeroRatedAmount), 0)) > 0.0001
    OR ABS(t.VatAmount - COALESCE(SUM(l.OutputVat), 0)) > 0.0001;
"@
            foreach ($vm in $vatSplitMismatch) {
                $violations.Add([pscustomobject]@{ scope = 'pos'; kind = 'VatSplitParity'; entity = "Pos_SalesTransactions($($vm.Id)/$($vm.TransactionNumber))"; detail = "VatReg=$($vm.IsVatRegisteredSnapshot), Hdr=($($vm.VatableSales)/$($vm.VatExemptSales)/$($vm.ZeroRatedSales)/$($vm.VatAmount)), Lines=($($vm.LinesVatable)/$($vm.LinesExempt)/$($vm.LinesZeroRated)/$($vm.LinesVat))" })
            }

            $returnOvercap = Invoke-AuditRows @"
SELECT
    r.OriginalTransactionId,
    r.ProductId,
    SUM(r.QuantityReturned) AS ReturnedQty,
    COALESCE((SELECT SUM(l.Quantity) FROM Pos_SalesTransactionLines l WHERE l.TransactionId = r.OriginalTransactionId AND l.ProductId = r.ProductId), 0) AS SoldQty
FROM Pos_SalesReturns r
GROUP BY r.OriginalTransactionId, r.ProductId
HAVING ReturnedQty > SoldQty;
"@
            foreach ($ro in $returnOvercap) {
                $violations.Add([pscustomobject]@{ scope = 'pos'; kind = 'ReturnOverCap'; entity = "Tx=$($ro.OriginalTransactionId)/Prod=$($ro.ProductId)"; detail = "Returned=$($ro.ReturnedQty) > Sold=$($ro.SoldQty)" })
            }

            $creditDrift = Invoke-AuditRows @"
SELECT
    c.Id,
    c.CustomerName,
    c.CurrentBalance,
    c.TotalCreditExtended,
    c.TotalPaymentsReceived,
    COALESCE((SELECT SUM(cp.PaymentAmount) FROM Pos_CreditPayments cp WHERE cp.CreditAccountId = c.Id), 0) AS PaymentsTableSum,
    COALESCE((SELECT SUM(t.TotalAmount) FROM Pos_SalesTransactions t WHERE t.CreditAccountId = c.Id AND t.PaymentMethod = 4), 0) AS CreditSalesSum,
    COALESCE((SELECT SUM(t.TotalAmount) FROM Pos_SalesTransactions t WHERE t.CreditAccountId = c.Id AND t.PaymentMethod = 4 AND t.IsVoided = 1), 0) AS VoidedCredit,
    COALESCE((SELECT SUM(r.RefundAmount) FROM Pos_SalesReturns r JOIN Pos_SalesTransactions t ON t.Id = r.OriginalTransactionId WHERE t.CreditAccountId = c.Id AND t.PaymentMethod = 4 AND t.IsVoided = 0), 0) AS ReturnedCredit
FROM Pos_CreditAccounts c
WHERE c.IsDeleted = 0
HAVING CurrentBalance < 0
    OR ABS(TotalPaymentsReceived - PaymentsTableSum) > 0.0001
    OR (TotalCreditExtended + 0.0001) < CreditSalesSum
    OR ABS((TotalCreditExtended - PaymentsTableSum - VoidedCredit - ReturnedCredit) - CurrentBalance) > 0.0001;
"@
            foreach ($cd in $creditDrift) {
                $violations.Add([pscustomobject]@{ scope = 'pos'; kind = 'CreditBalanceDrift'; entity = "Pos_CreditAccounts($($cd.Id)/$($cd.CustomerName))"; detail = "Balance=$($cd.CurrentBalance), Extended=$($cd.TotalCreditExtended), Paid=$($cd.TotalPaymentsReceived), PaymentsSum=$($cd.PaymentsTableSum), CreditSales=$($cd.CreditSalesSum)" })
            }

            $chainSummary = Invoke-ReceiptChainAudit -Violations $violations
            $posSummary = Invoke-AuditRows @"
SELECT
    (SELECT COUNT(*) FROM Pos_SalesTransactions WHERE IsVoided = 0) AS ActiveSales,
    (SELECT COALESCE(SUM(TotalAmount), 0) FROM Pos_SalesTransactions WHERE IsVoided = 0) AS GrossSalesTotal,
    (SELECT COALESCE(SUM(CurrentBalance), 0) FROM Pos_CreditAccounts WHERE IsDeleted = 0) AS TotalUtangReceivable;
"@
            $sections['pos'] = [ordered]@{
                salesSummary = $posSummary[0]
                receiptChain = $chainSummary
            }
        }

        if ($runAcc) {
            $revDrift = Invoke-AuditRows @"
SELECT
    (COALESCE((SELECT SUM(TotalAmount) FROM Pos_SalesTransactions WHERE IsVoided = 0), 0) -
     COALESCE((SELECT SUM(r.RefundAmount) FROM Pos_SalesReturns r JOIN Pos_SalesTransactions t ON t.Id = r.OriginalTransactionId WHERE t.IsVoided = 0), 0)) AS TxNetTotal,
    COALESCE((SELECT SUM(NetAmount) FROM Acc_RevenueRecords), 0) AS RevNetTotal,
    COALESCE((SELECT SUM(GrossProfit - ((VatableAmount + VatExemptAmount + ZeroRatedAmount) - COGS)) FROM Acc_RevenueRecords), 0) AS GrossProfitFormulaDrift
HAVING ABS(TxNetTotal - RevNetTotal) > 0.0001
    OR ABS(GrossProfitFormulaDrift) > 0.0001;
"@
            foreach ($rd in $revDrift) {
                $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'RevenueReconciliationDrift'; entity = 'Acc_RevenueRecords'; detail = "TxNet=$($rd.TxNetTotal), RevNet=$($rd.RevNetTotal), GpFormulaDrift=$($rd.GrossProfitFormulaDrift)" })
            }

            $cogsDrift = Invoke-AuditRows @"
SELECT
    k.TransactionId,
    k.ProductId,
    COALESCE(sc.SaleCogsSum, 0) AS SaleCogsSum,
    COALESCE(rev.PosRevCogsSum, 0) AS PosRevCogsSum
FROM (
    SELECT TransactionId, ProductId FROM Inv_SaleCogs
    UNION
    SELECT SourceTransactionId AS TransactionId, ProductId FROM Acc_RevenueRecords WHERE QuantitySold > 0
) k
LEFT JOIN (
    SELECT TransactionId, ProductId, SUM(Cogs) AS SaleCogsSum
    FROM Inv_SaleCogs
    GROUP BY TransactionId, ProductId
) sc ON sc.TransactionId = k.TransactionId AND sc.ProductId = k.ProductId
LEFT JOIN (
    SELECT SourceTransactionId AS TransactionId, ProductId, SUM(COGS) AS PosRevCogsSum
    FROM Acc_RevenueRecords
    WHERE QuantitySold > 0
    GROUP BY SourceTransactionId, ProductId
) rev ON rev.TransactionId = k.TransactionId AND rev.ProductId = k.ProductId
HAVING ABS(SaleCogsSum - PosRevCogsSum) > 0.0001;
"@
            foreach ($cg in $cogsDrift) {
                $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'SaleCogsParity'; entity = "Tx=$($cg.TransactionId)/Prod=$($cg.ProductId)"; detail = "Inv_SaleCogs=$($cg.SaleCogsSum), Acc_RevenueRecords.COGS=$($cg.PosRevCogsSum)" })
            }

            $vatReturnRows = Invoke-AuditRows @"
SELECT
    vr.Id,
    vr.Year,
    vr.Period,
    vr.FormType,
    vr.AmendmentNumber,
    vr.TotalVatableSales,
    vr.TotalVatExemptSales,
    vr.TotalZeroRatedSales,
    vr.TotalOutputVat,
    vr.TotalVatablePurchases,
    vr.TotalInputVat,
    vr.VatPayable,
    vr.IsVatRegisteredSnapshot,
    COALESCE((SELECT SUM(l.VatableAmount) FROM Acc_VatReturnLines l WHERE l.VatReturnId = vr.Id AND l.SourceModule = 'POS'), 0) AS LinesVatableSales,
    COALESCE((SELECT SUM(l.VatExemptAmount) FROM Acc_VatReturnLines l WHERE l.VatReturnId = vr.Id AND l.SourceModule = 'POS'), 0) AS LinesExemptSales,
    COALESCE((SELECT SUM(l.ZeroRatedAmount) FROM Acc_VatReturnLines l WHERE l.VatReturnId = vr.Id AND l.SourceModule = 'POS'), 0) AS LinesZeroRatedSales,
    COALESCE((SELECT SUM(l.OutputVat) FROM Acc_VatReturnLines l WHERE l.VatReturnId = vr.Id AND l.SourceModule = 'POS'), 0) AS LinesOutputVat,
    COALESCE((SELECT SUM(l.VatableAmount) FROM Acc_VatReturnLines l WHERE l.VatReturnId = vr.Id AND l.SourceModule = 'Procurement'), 0) AS LinesVatablePurchases,
    COALESCE((SELECT SUM(l.InputVat) FROM Acc_VatReturnLines l WHERE l.VatReturnId = vr.Id AND l.SourceModule = 'Procurement'), 0) AS LinesInputVat,
    vc.NonVatPercentageTaxRate
FROM Acc_VatReturns vr
JOIN Pos_VatConfiguration vc ON vc.Id = 1;
"@
            foreach ($vr in $vatReturnRows) {
                $formType = [int]$vr.FormType
                $isVatSnap = ([int]$vr.IsVatRegisteredSnapshot -eq 1)
                $hdrVatableSales = [decimal]::Parse([string]$vr.TotalVatableSales, $invCulture)
                $hdrExemptSales  = [decimal]::Parse([string]$vr.TotalVatExemptSales, $invCulture)
                $hdrZeroSales    = [decimal]::Parse([string]$vr.TotalZeroRatedSales, $invCulture)
                $hdrOutputVat    = [decimal]::Parse([string]$vr.TotalOutputVat, $invCulture)
                $hdrVatablePur   = [decimal]::Parse([string]$vr.TotalVatablePurchases, $invCulture)
                $hdrInputVat     = [decimal]::Parse([string]$vr.TotalInputVat, $invCulture)
                $hdrPayable      = [decimal]::Parse([string]$vr.VatPayable, $invCulture)
                $nonVatRate      = [decimal]::Parse([string]$vr.NonVatPercentageTaxRate, $invCulture)

                $lnVatableSales = [decimal]::Parse([string]$vr.LinesVatableSales, $invCulture)
                $lnExemptSales  = [decimal]::Parse([string]$vr.LinesExemptSales, $invCulture)
                $lnZeroSales    = [decimal]::Parse([string]$vr.LinesZeroRatedSales, $invCulture)
                $lnOutputVat    = [decimal]::Parse([string]$vr.LinesOutputVat, $invCulture)
                $lnVatablePur   = [decimal]::Parse([string]$vr.LinesVatablePurchases, $invCulture)
                $lnInputVat     = [decimal]::Parse([string]$vr.LinesInputVat, $invCulture)

                if ([Math]::Abs($hdrVatableSales - $lnVatableSales) -gt 0.0001D -or
                    [Math]::Abs($hdrExemptSales - $lnExemptSales) -gt 0.0001D -or
                    [Math]::Abs($hdrZeroSales - $lnZeroSales) -gt 0.0001D -or
                    [Math]::Abs($hdrOutputVat - $lnOutputVat) -gt 0.0001D -or
                    [Math]::Abs($hdrVatablePur - $lnVatablePur) -gt 0.0001D -or
                    [Math]::Abs($hdrInputVat - $lnInputVat) -gt 0.0001D) {
                    $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'VatReturnParity'; entity = "Acc_VatReturns($($vr.Id))"; detail = "Header totals do not match Acc_VatReturnLines sums" })
                } elseif ($formType -eq 2) {
                    $expectedPctTax = [Math]::Round($hdrExemptSales * $nonVatRate, 2, [MidpointRounding]::ToEven)
                    if ($isVatSnap -or [Math]::Abs($hdrVatableSales) -gt 0.0001D -or [Math]::Abs($hdrOutputVat) -gt 0.0001D -or [Math]::Abs($hdrPayable - $expectedPctTax) -gt 0.0001D) {
                        $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'VatReturnParity'; entity = "Acc_VatReturns($($vr.Id)/2551Q)"; detail = "Payable=$hdrPayable, Expected=$expectedPctTax, VatSnap=$isVatSnap" })
                    }
                } else {
                    $expectedVatPayable = [Math]::Round($hdrOutputVat - $hdrInputVat, 2, [MidpointRounding]::ToEven)
                    if (-not $isVatSnap -or [Math]::Abs($hdrPayable - $expectedVatPayable) -gt 0.0001D) {
                        $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'VatReturnParity'; entity = "Acc_VatReturns($($vr.Id)/2550)"; detail = "Payable=$hdrPayable, Expected=$expectedVatPayable, VatSnap=$isVatSnap" })
                    }
                }
            }

            $periodBad = Invoke-AuditRows @"
SELECT Id, PeriodType, StartDate, EndDate
FROM Acc_FinancialPeriods
WHERE StartDate >= EndDate;
"@
            foreach ($pb in $periodBad) {
                $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'FinancialPeriodIntegrity'; entity = "Acc_FinancialPeriods($($pb.Id))"; detail = "StartDate=$($pb.StartDate) >= EndDate=$($pb.EndDate)" })
            }

            $periodOverlaps = Invoke-AuditRows @"
SELECT p1.Id AS Id1, p2.Id AS Id2, p1.PeriodType
FROM Acc_FinancialPeriods p1
JOIN Acc_FinancialPeriods p2 ON p1.Id < p2.Id AND p1.PeriodType = p2.PeriodType
WHERE p1.StartDate < p2.EndDate AND p2.StartDate < p1.EndDate;
"@
            foreach ($po in $periodOverlaps) {
                $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'FinancialPeriodIntegrity'; entity = "Acc_FinancialPeriods($($po.Id1)/$($po.Id2))"; detail = "Overlapping $($po.PeriodType) periods" })
            }

            if (-not $runPos) {
                $chainSummary = Invoke-ReceiptChainAudit -Violations $violations
            } else {
                $chainSummary = $sections['pos'].receiptChain
            }

            $glImbalance = Invoke-AuditRows @"
SELECT e.Id, e.JournalNumber, SUM(l.Debit) AS DrSum, SUM(l.Credit) AS CrSum
FROM Acc_JournalEntries e
JOIN Acc_JournalEntryLines l ON l.JournalEntryId = e.Id
GROUP BY e.Id, e.JournalNumber
HAVING ABS(SUM(l.Debit) - SUM(l.Credit)) > 0.00;
"@
            foreach ($gi in $glImbalance) {
                $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'GlJournalImbalance'; entity = "Acc_JournalEntries($($gi.Id)/$($gi.JournalNumber))"; detail = "Dr=$($gi.DrSum), Cr=$($gi.CrSum)" })
            }

            $glSubParity = Invoke-AuditRows @"
SELECT
    (SELECT COUNT(*) FROM Acc_JournalEntries) AS JeCount,
    COALESCE((SELECT SUM(l.Debit - l.Credit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '1120'), 0.00) AS GlAr,
    COALESCE((SELECT ROUND(SUM(CurrentBalance), 2) FROM Pos_CreditAccounts WHERE IsDeleted = 0), 0.00) AS SubAr,
    COALESCE((SELECT SUM(l.Credit - l.Debit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '2010'), 0.00) AS GlAp,
    COALESCE((SELECT ROUND(SUM(CASE WHEN IsPaid = 0 THEN Balance ELSE 0.0000 END), 2) FROM Pur_AccountsPayable), 0.00) AS SubAp,
    COALESCE((SELECT SUM(l.Debit - l.Credit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '1200'), 0.00) AS GlInv,
    COALESCE((SELECT ROUND(SUM(RemainingGlCost), 2) FROM Inv_StockBatches WHERE QuantityRemaining > 0), 0.00) AS SubInv
HAVING JeCount > 0 AND (
    ABS(GlAr - SubAr) > 0.00
    OR ABS(GlAp - SubAp) > 0.00
    OR ABS(GlInv - SubInv) > 0.00
);
"@
            foreach ($sp in $glSubParity) {
                $violations.Add([pscustomobject]@{ scope = 'accounting'; kind = 'GlSubLedgerParity'; entity = 'Acc_JournalEntryLines'; detail = "AR(GL=$($sp.GlAr)/Sub=$($sp.SubAr)), AP(GL=$($sp.GlAp)/Sub=$($sp.SubAp)), Inv(GL=$($sp.GlInv)/Sub=$($sp.SubInv))" })
            }

            $accSummary = Invoke-AuditRows @"
SELECT
    (SELECT COALESCE(SUM(NetAmount), 0) FROM Acc_RevenueRecords) AS TotalRevenueNet,
    (SELECT COALESCE(SUM(COGS), 0) FROM Acc_RevenueRecords) AS TotalCogs,
    (SELECT COALESCE(SUM(GrossProfit), 0) FROM Acc_RevenueRecords) AS TotalGrossProfit,
    (SELECT COALESCE(SUM(Amount), 0) FROM Acc_ExpenseRecords WHERE Category = 'Operating') AS OperatingExpenses,
    (SELECT COALESCE(SUM(Amount), 0) FROM Acc_ExpenseRecords WHERE Category = 'Shrinkage') AS ShrinkageExpenses,
    (SELECT COUNT(*) FROM Acc_VatReturns) AS VatReturnCount,
    (SELECT COUNT(*) FROM Acc_TamperAuditLog) AS TamperAuditLogCount;
"@
            $sections['accounting'] = [ordered]@{
                ledgerSummary = $accSummary[0]
                receiptChain  = $chainSummary
            }
        }

        $report = [ordered]@{
            auditedAtUtc     = [DateTime]::UtcNow.ToString('o')
            database         = $Database
            auditUser        = $AuditUser
            scope            = $Scope
            label            = $Label
            invariantsPassed = ($violations.Count -eq 0)
            violationCount   = $violations.Count
            violations       = $violations.ToArray()
            sections         = $sections
        }

        $jsonText = $report | ConvertTo-Json -Depth 8
        $mdLines = [System.Collections.Generic.List[string]]::new()
        $labelSuffix = if ([string]::IsNullOrWhiteSpace($Label)) { '' } else { " / $Label" }
        $mdLines.Add("# VISTA SQL Parity Audit (``$Scope$labelSuffix``)")
        $mdLines.Add('')
        $mdLines.Add("- **Database:** ``$Database`` (read-only ``$AuditUser``)")
        $mdLines.Add("- **Audited At (UTC):** $($report.auditedAtUtc)")
        $mdLines.Add("- **Result:** $(if ($violations.Count -eq 0) { 'PASS (0 violations)' } else { "FAIL ($($violations.Count) violation(s))" })")
        $mdLines.Add('')
        if ($violations.Count -gt 0) {
            $mdLines.Add('## Invariant Violations')
            $mdLines.Add('')
            $mdLines.Add('| Scope | Kind | Entity | Detail |')
            $mdLines.Add('| :--- | :--- | :--- | :--- |')
            foreach ($v in $violations) {
                $mdLines.Add("| $($v.scope) | $($v.kind) | $($v.entity) | $($v.detail) |")
            }
            $mdLines.Add('')
        }
        $mdLines.Add('## Summary Snapshot')
        $mdLines.Add('')
        $mdLines.Add('```json')
        $mdLines.Add($jsonText)
        $mdLines.Add('```')

        if (-not [string]::IsNullOrWhiteSpace($OutDir)) {
            if (-not (Test-Path $OutDir)) {
                New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
            }
            $suffix = if ([string]::IsNullOrWhiteSpace($Label)) { '' } else { "_$($Label -replace '[^A-Za-z0-9_-]', '_')" }
            $jsonPath = Join-Path $OutDir "${Scope}${suffix}_audit.json"
            $mdPath = Join-Path $OutDir "${Scope}${suffix}_audit.md"
            [System.IO.File]::WriteAllText($jsonPath, $jsonText, $utf8NoBom)
            [System.IO.File]::WriteAllText($mdPath, ($mdLines -join "`r`n"), $utf8NoBom)
            Write-Output "Audit written: $jsonPath (violations=$($violations.Count))"
        } else {
            Write-Output $jsonText
        }

        if ($violations.Count -gt 0) {
            exit 2
        }
        exit 0
    }

    'inject' {
        if ([string]::IsNullOrWhiteSpace($Verb)) {
            Write-Error "-Mode inject requires -Verb."
            exit 1
        }

        switch ($Verb) {
            'bump-rowversion' {
                $target = Get-AllowlistedWhereClause -TargetTable $Table
                $sql = @"
UPDATE $Table SET RowVersion = RowVersion + 1 WHERE $($target.Where);
SELECT ROW_COUNT() AS Affected;
"@
                $res = Invoke-VistaSql -SqlContent $sql -User $AdminUser -Password $AdminPwd -SkipColumnNames
                $affected = 0
                if (-not [int]::TryParse($res.StdOut.Trim(), [ref]$affected) -or $affected -ne 1) {
                    Write-Error "bump-rowversion on $Table ($($target.KeyLabel)) affected $affected rows (expected 1)."
                    exit 1
                }
                Write-Output "INJECTED: bump-rowversion $Table $($target.KeyLabel) (rows=1)"
                exit 0
            }

            'bump-product-price' {
                if ($Id -le 0) {
                    Write-Error "-Verb bump-product-price requires -Id > 0."
                    exit 1
                }
                if ($Delta -eq 0D) {
                    Write-Error "-Verb bump-product-price requires non-zero -Delta."
                    exit 1
                }
                $deltaFormatted = $Delta.ToString('0.0000', $invCulture)
                $sql = @"
UPDATE Inv_Products
SET RetailPrice = RetailPrice + ($deltaFormatted),
    RowVersion = RowVersion + 1
WHERE Id = $Id;
SELECT ROW_COUNT() AS Affected;
"@
                $res = Invoke-VistaSql -SqlContent $sql -User $AdminUser -Password $AdminPwd -SkipColumnNames
                $affected = 0
                if (-not [int]::TryParse($res.StdOut.Trim(), [ref]$affected) -or $affected -ne 1) {
                    Write-Error "bump-product-price on Inv_Products Id=$Id affected $affected rows (expected 1)."
                    exit 1
                }
                Write-Output "INJECTED: bump-product-price Inv_Products Id=$Id Delta=$deltaFormatted (rows=1)"
                exit 0
            }

            'hold-lock' {
                $target = Get-AllowlistedWhereClause -TargetTable $Table
                if ($Seconds -lt 1 -or $Seconds -gt 40) {
                    Write-Error "-Seconds must be between 1 and 40."
                    exit 1
                }
                $guardSql = @'
DELIMITER $$
BEGIN NOT ATOMIC
    IF DATABASE() <> 'vista_test' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'qa_probe refused: target database must be vista_test.';
    END IF;
END$$
DELIMITER ;
'@
                $lockSql = $guardSql + "`n" + @"
START TRANSACTION;
SELECT @locked := COUNT(*) FROM $Table WHERE $($target.Where) FOR UPDATE;
SELECT CONCAT('LOCK_ROW:', @locked);
SELECT SLEEP($Seconds);
ROLLBACK;
SELECT 'LOCK_RELEASED';
"@
                $argList = [System.Collections.Generic.List[string]]::new()
                $argList.Add("--host=$DbHost")
                $argList.Add("--port=$Port")
                $argList.Add("--user=$AdminUser")
                $argList.Add("--default-character-set=utf8mb4")
                $argList.Add("--batch")
                $argList.Add("--skip-column-names")
                $argList.Add("--unbuffered")
                if (-not [string]::IsNullOrEmpty($AdminPwd)) {
                    $argList.Add("--password=$AdminPwd")
                }
                $argList.Add("--database=$Database")

                $psi = [System.Diagnostics.ProcessStartInfo]::new()
                $psi.FileName = $resolvedExe
                $psi.Arguments = (($argList | ForEach-Object {
                    if ($_ -match '[\s"]') { '"' + $_.Replace('"', '\"') + '"' } else { $_ }
                }) -join ' ')
                $psi.UseShellExecute = $false
                $psi.RedirectStandardInput = $true
                $psi.RedirectStandardOutput = $true
                $psi.RedirectStandardError = $true
                $psi.StandardOutputEncoding = $utf8NoBom
                $psi.StandardErrorEncoding = $utf8NoBom
                $psi.CreateNoWindow = $true

                $proc = [System.Diagnostics.Process]::new()
                $proc.StartInfo = $psi
                [void]$proc.Start()

                $stderrTask = $proc.StandardError.ReadToEndAsync()
                $writer = [System.IO.StreamWriter]::new($proc.StandardInput.BaseStream, $utf8NoBom)
                $writer.Write($lockSql)
                $writer.Flush()
                $writer.Close()

                $lockAcquired = $false
                $missingRow = $false
                while ($null -ne ($line = $proc.StandardOutput.ReadLine())) {
                    $trimmed = $line.Trim()
                    if ($trimmed -eq 'LOCK_ROW:1') {
                        $lockAcquired = $true
                        Write-Output "LOCK_ACQUIRED: $Table $($target.KeyLabel) (holding ${Seconds}s)"
                        [Console]::Out.Flush()
                    } elseif ($trimmed -eq 'LOCK_ROW:0') {
                        $missingRow = $true
                    } elseif ($trimmed -eq 'LOCK_RELEASED') {
                        Write-Output "LOCK_RELEASED: $Table $($target.KeyLabel)"
                        [Console]::Out.Flush()
                    }
                }

                $proc.WaitForExit()
                $stderrText = $stderrTask.GetAwaiter().GetResult()
                if ($proc.ExitCode -ne 0 -or $missingRow -or -not $lockAcquired) {
                    Write-Error "hold-lock on $Table ($($target.KeyLabel)) failed (ExitCode=$($proc.ExitCode), LockAcquired=$lockAcquired, MissingRow=$missingRow): $stderrText"
                    exit 1
                }
                exit 0
            }

            'tamper-sale-line' {
                if ($LineId -le 0) {
                    Write-Error "-Verb tamper-sale-line requires -LineId > 0."
                    exit 1
                }
                $sql = @"
UPDATE Pos_SalesTransactionLines
SET UnitPrice = UnitPrice + 1.0000,
    LineTotal = LineTotal + 1.0000
WHERE Id = $LineId;
SELECT ROW_COUNT() AS Affected;
"@
                $res = Invoke-VistaSql -SqlContent $sql -User $AdminUser -Password $AdminPwd -SkipColumnNames
                $affected = 0
                if (-not [int]::TryParse($res.StdOut.Trim(), [ref]$affected) -or $affected -ne 1) {
                    Write-Error "tamper-sale-line on Id=$LineId affected $affected rows (expected 1)."
                    exit 1
                }
                Write-Output "INJECTED: tamper-sale-line Id=$LineId"
                exit 0
            }

            'probe-bir-triggers' {
                $counts = Invoke-AuditRows @"
SELECT
    (SELECT COUNT(*) FROM Pos_OfficialReceipts) AS ReceiptsCnt,
    (SELECT COUNT(*) FROM Pos_ReceiptIntegrity) AS IntegrityCnt,
    (SELECT COUNT(*) FROM Acc_TamperAuditLog) AS TamperCnt,
    (SELECT COUNT(*) FROM Sys_ActivityLogs) AS ActivityCnt;
"@
                $c = $counts[0]
                if ([int]$c.ReceiptsCnt -lt 1 -or [int]$c.IntegrityCnt -lt 1) {
                    Write-Error "probe-bir-triggers requires >= 1 row in Pos_OfficialReceipts and Pos_ReceiptIntegrity (load acc_ready or complete a POS sale first)."
                    exit 1
                }
                if ([int]$c.TamperCnt -lt 1) {
                    $seedTamper = @"
INSERT INTO Acc_TamperAuditLog
(DetectedAt, ReceiptId, ReceiptNumber, TamperKind, DetectedByService, ExpectedValue, ActualValue, AdditionalContextJson, SourceApp, MachineName, OperatingUser, CreatedAt, CreatedBy)
VALUES
(UTC_TIMESTAMP(6), 1, 'OR-TRIGGER-PROBE', 'TriggerProbe', 'qa_probe.ps1', 'expected', 'actual', '{}', 'VISTA.QA', 'QA-HOST', 'qa_probe', UTC_TIMESTAMP(6), 'qa_probe');
"@
                    [void](Invoke-VistaSql -SqlContent $seedTamper -User $AdminUser -Password $AdminPwd)
                }
                if ([int]$c.ActivityCnt -lt 1) {
                    $seedActivity = @"
INSERT INTO Sys_ActivityLogs
(OccurredAt, SourceApp, Username, ActionType, Summary, MachineName, IsSuccess)
VALUES
(UTC_TIMESTAMP(6), 'VISTA.QA', 'qa_probe', 'LOGIN_SUCCESS', 'TriggerProbe', 'QA-HOST', 1);
"@
                    [void](Invoke-VistaSql -SqlContent $seedActivity -User $AdminUser -Password $AdminPwd)
                }

                $probes = @(
                    @{ Name = 'tr_pos_receipts_no_update';  Sql = "START TRANSACTION; UPDATE Pos_OfficialReceipts SET TotalAmount = TotalAmount + 1.0000 LIMIT 1; ROLLBACK;"; Msg = 'BIR-official-receipt-immutable' },
                    @{ Name = 'tr_pos_receipts_no_delete';  Sql = "START TRANSACTION; DELETE FROM Pos_OfficialReceipts LIMIT 1; ROLLBACK;"; Msg = 'BIR-official-receipt-immutable' },
                    @{ Name = 'tr_pos_integrity_no_update'; Sql = "START TRANSACTION; UPDATE Pos_ReceiptIntegrity SET IntegrityHash = REPEAT('a', 64) LIMIT 1; ROLLBACK;"; Msg = 'BIR-receipt-integrity-immutable' },
                    @{ Name = 'tr_pos_integrity_no_delete'; Sql = "START TRANSACTION; DELETE FROM Pos_ReceiptIntegrity LIMIT 1; ROLLBACK;"; Msg = 'BIR-receipt-integrity-immutable' },
                    @{ Name = 'tr_acc_tamper_no_update';    Sql = "START TRANSACTION; UPDATE Acc_TamperAuditLog SET TamperKind = 'Modified' LIMIT 1; ROLLBACK;"; Msg = 'tamper-audit-immutable' },
                    @{ Name = 'tr_acc_tamper_no_delete';    Sql = "START TRANSACTION; DELETE FROM Acc_TamperAuditLog LIMIT 1; ROLLBACK;"; Msg = 'tamper-audit-immutable' },
                    @{ Name = 'trg_Acc_ChartOfAccounts_ProtectSystem'; Sql = "START TRANSACTION; UPDATE Acc_ChartOfAccounts SET IsActive = 0 WHERE IsSystem = 1 LIMIT 1; ROLLBACK;"; Msg = 'System chart-of-accounts rows cannot be structurally altered or deactivated' },
                    @{ Name = 'trg_Acc_ChartOfAccounts_NoDelete';      Sql = "START TRANSACTION; DELETE FROM Acc_ChartOfAccounts LIMIT 1; ROLLBACK;"; Msg = 'Chart-of-accounts rows cannot be deleted' },
                    @{ Name = 'trg_Sys_ActivityLogs_NoUpdate';         Sql = "START TRANSACTION; UPDATE Sys_ActivityLogs SET Summary = 'Modified' LIMIT 1; ROLLBACK;"; Msg = 'Sys_ActivityLogs is append-only; UPDATE is prohibited.' },
                    @{ Name = 'trg_Sys_ActivityLogs_NoDelete';         Sql = "START TRANSACTION; DELETE FROM Sys_ActivityLogs LIMIT 1; ROLLBACK;"; Msg = 'Sys_ActivityLogs is append-only; DELETE is prohibited.' }
                )
                $jeCountRes = Invoke-AuditRows "SELECT COUNT(*) AS JeCnt FROM Acc_JournalEntries;"
                if ([int]$jeCountRes[0].JeCnt -ge 1) {
                    $probes += @(
                        @{ Name = 'trg_Acc_JournalEntries_NoUpdate';    Sql = "START TRANSACTION; UPDATE Acc_JournalEntries SET Description = 'Modified' LIMIT 1; ROLLBACK;"; Msg = 'GL journal entries are immutable' },
                        @{ Name = 'trg_Acc_JournalEntries_NoDelete';    Sql = "START TRANSACTION; DELETE FROM Acc_JournalEntries LIMIT 1; ROLLBACK;"; Msg = 'GL journal entries are immutable' },
                        @{ Name = 'trg_Acc_JournalEntryLines_NoUpdate'; Sql = "START TRANSACTION; UPDATE Acc_JournalEntryLines SET Debit = Debit + 1.00 LIMIT 1; ROLLBACK;"; Msg = 'GL journal lines are immutable' },
                        @{ Name = 'trg_Acc_JournalEntryLines_NoDelete'; Sql = "START TRANSACTION; DELETE FROM Acc_JournalEntryLines LIMIT 1; ROLLBACK;"; Msg = 'GL journal lines are immutable' }
                    )
                }
                $rtvCountRes = Invoke-AuditRows "SELECT (SELECT COUNT(*) FROM Pur_VendorReturns) AS RtvCnt, (SELECT COUNT(*) FROM Pur_VendorReturnLines) AS RtvLineCnt;"
                if ([int]$rtvCountRes[0].RtvCnt -ge 1) {
                    $probes += @(
                        @{ Name = 'trg_Pur_VendorReturns_NoDelete'; Sql = "START TRANSACTION; DELETE FROM Pur_VendorReturns LIMIT 1; ROLLBACK;"; Msg = 'Pur_VendorReturns is immutable; DELETE is prohibited.' }
                    )
                }
                if ([int]$rtvCountRes[0].RtvLineCnt -ge 1) {
                    $probes += @(
                        @{ Name = 'trg_Pur_VendorReturnLines_NoUpdate'; Sql = "START TRANSACTION; UPDATE Pur_VendorReturnLines SET QuantityReturned = QuantityReturned + 1 LIMIT 1; ROLLBACK;"; Msg = 'Pur_VendorReturnLines is append-only; UPDATE is prohibited.' },
                        @{ Name = 'trg_Pur_VendorReturnLines_NoDelete'; Sql = "START TRANSACTION; DELETE FROM Pur_VendorReturnLines LIMIT 1; ROLLBACK;"; Msg = 'Pur_VendorReturnLines is append-only; DELETE is prohibited.' }
                    )
                }

                $verified = 0
                foreach ($p in $probes) {
                    $res = Invoke-VistaSql -SqlContent $p.Sql -User $AdminUser -Password $AdminPwd -AllowError
                    if ($res.ExitCode -eq 0 -or $res.StdErr -notmatch [regex]::Escape($p.Msg)) {
                        Write-Error "Immutability trigger probe '$($p.Name)' did NOT reject with '$($p.Msg)' (ExitCode=$($res.ExitCode), StdErr=$($res.StdErr))."
                        exit 1
                    }
                    $verified++
                }
                Write-Output "TRIGGER_REJECTED_45000 ($verified/$($probes.Count) verified)"
                exit 0
            }

            'unlock-user' {
                if ([string]::IsNullOrWhiteSpace($Username) -or $Username -notmatch '^[A-Za-z0-9_.-]+$') {
                    Write-Error "-Verb unlock-user requires -Username matching ^[A-Za-z0-9_.-]+$."
                    exit 1
                }
                $sql = @"
SELECT COUNT(*) AS FoundCount FROM Sys_UserAccounts WHERE Username = '$Username';
UPDATE Sys_UserAccounts
SET FailedLoginAttempts = 0,
    LockedUntil = NULL
WHERE Username = '$Username';
"@
                $res = Invoke-VistaSql -SqlContent $sql -User $AdminUser -Password $AdminPwd -SkipColumnNames
                $found = 0
                if (-not [int]::TryParse($res.StdOut.Trim(), [ref]$found) -or $found -ne 1) {
                    Write-Error "unlock-user '$Username' found $found matching accounts (expected 1)."
                    exit 1
                }
                Write-Output "USER_UNLOCKED: $Username"
                exit 0
            }
        }
    }

    'teardown' {
        # 1. Kill lingering staged executables
        $stagePrefix = ($stageRoot.TrimEnd('\') + '\').ToLowerInvariant()
        $runningProcs = @(Get-CimInstance -ClassName Win32_Process | Where-Object {
            -not [string]::IsNullOrWhiteSpace($_.ExecutablePath) -and
            $_.ExecutablePath.ToLowerInvariant().StartsWith($stagePrefix)
        })
        foreach ($rp in $runningProcs) {
            Write-Output "Teardown killing staged PID=$($rp.ProcessId) ($($rp.Name))..."
            Stop-Process -Id $rp.ProcessId -Force -ErrorAction SilentlyContinue
        }

        # 2. Check MariaDB for lingering vista_test_* sessions
        $leakedSessions = @()
        if (-not [string]::IsNullOrWhiteSpace($resolvedExe)) {
            $procRes = Invoke-VistaSql -SqlContent "SELECT ID, USER, DB, COMMAND, TIME, STATE FROM information_schema.PROCESSLIST WHERE USER LIKE 'vista_test_%';" -User $AdminUser -Password $AdminPwd -AllowError
            if ($procRes.ExitCode -eq 0) {
                $leakedSessions = @($procRes.StdOut -split "`r?`n" | Where-Object { $_ -ne '' -and $_ -notmatch '^ID\tUSER' })
            }
        }
        Write-Output "Leaked vista_test_* MariaDB sessions: $($leakedSessions.Count)"

        # 3. Restore default printer
        & (Join-Path $PSScriptRoot 'printer_ctl.ps1') -Action restore
        if ($LASTEXITCODE -ne 0) {
            Write-Error "Failed to restore default printer during teardown."
            exit 1
        }

        # 4. Harvest Windows Event Viewer .NET Runtime (1026) & Application Error (1000) crash logs
        $sinceDt = [DateTime]::Now.AddMinutes(-30)
        if (-not [string]::IsNullOrWhiteSpace($Since)) {
            $parsed = [DateTime]::MinValue
            if ([DateTime]::TryParse($Since, [ref]$parsed)) {
                $sinceDt = $parsed
            }
        }

        $crashEvents = @()
        try {
            $events = @(Get-WinEvent -FilterHashtable @{ LogName = 'Application'; Id = @(1000, 1026); StartTime = $sinceDt } -ErrorAction SilentlyContinue)
            $crashEvents = @($events | Where-Object { $_.Message -match 'VISTA\.' })
        } catch {
            $crashEvents = @()
        }

        $crashLogLines = [System.Collections.Generic.List[string]]::new()
        $crashLogLines.Add("VISTA Crash Event Harvest (Since=$($sinceDt.ToString('o')))")
        $crashLogLines.Add("Matched Events: $($crashEvents.Count)")
        foreach ($ev in $crashEvents) {
            $crashLogLines.Add("--------------------------------------------------------------------------------")
            $crashLogLines.Add("TimeCreated=$($ev.TimeCreated.ToString('o')) | Id=$($ev.Id) | Provider=$($ev.ProviderName)")
            $crashLogLines.Add($ev.Message)
        }

        if (-not [string]::IsNullOrWhiteSpace($OutDir)) {
            if (-not (Test-Path $OutDir)) {
                New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
            }
            $crashSuffix = if ([string]::IsNullOrWhiteSpace($Label)) { '' } else { "_$($Label -replace '[^A-Za-z0-9_-]', '_')" }
            $crashPath = Join-Path $OutDir "crash-events${crashSuffix}.log"
            [System.IO.File]::WriteAllText($crashPath, ($crashLogLines -join "`r`n"), $utf8NoBom)
            Write-Output "Crash log written: $crashPath (events=$($crashEvents.Count))"
        } else {
            Write-Output ($crashLogLines -join "`r`n")
        }

        # 5. Zone A git status check
        $gitStatus = @(& git -C $repoRoot status --porcelain)
        Write-Output "Zone A git status entries: $($gitStatus.Count)"
        Write-Output "PASS: Teardown complete."
        exit 0
    }
}
