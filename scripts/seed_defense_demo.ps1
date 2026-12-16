param(
    [string]$Database = 'vista_central',
    [string]$DbHost = '127.0.0.1',
    [int]$Port = 3306,
    [string]$AdminUser = 'root',
    [string]$AdminPwd = '',
    [switch]$NonVat,
    [switch]$SkipPasswordRotation,
    [string]$ClientExe = ''
)

$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = $utf8NoBom
$invCulture = [System.Globalization.CultureInfo]::InvariantCulture

if ($Database -notmatch '^[A-Za-z0-9_]+$') {
    Write-Error "Invalid database identifier '$Database'. Must match ^[A-Za-z0-9_]+$."
    exit 1
}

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

if ([string]::IsNullOrWhiteSpace($resolvedExe)) {
    Write-Error "No MariaDB/MySQL CLI client found (checked mariadb, mysql, C:\xampp\mysql\bin\mysql.exe)."
    exit 1
}

function Invoke-DemoSql {
    param(
        [string]$SqlContent,
        [switch]$QueryMode
    )

    $argList = [System.Collections.Generic.List[string]]::new()
    $argList.Add("--host=$DbHost")
    $argList.Add("--port=$Port")
    $argList.Add("--user=$AdminUser")
    $argList.Add("--default-character-set=utf8mb4")
    $argList.Add("--batch")
    if ($QueryMode) {
        $argList.Add("--skip-column-names")
    } else {
        $argList.Add("--raw")
    }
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

    $writer = [System.IO.StreamWriter]::new($proc.StandardInput.BaseStream, $utf8NoBom)
    $writer.Write($SqlContent)
    $writer.Flush()
    $writer.Close()

    $stdout = $proc.StandardOutput.ReadToEnd()
    $stderr = $proc.StandardError.ReadToEnd()
    $proc.WaitForExit()

    if ($proc.ExitCode -ne 0) {
        Write-Error "MariaDB client exited with code $($proc.ExitCode): $stderr"
        exit 1
    }

    return $stdout
}

# 1. Fail-fast schema & clean-seed pre-checks
$migCount = [int]((Invoke-DemoSql -SqlContent "SELECT COUNT(*) FROM __SchemaMigrations WHERE ScriptName = '09_cross_module_hardening.sql';" -QueryMode).Trim())
if ($migCount -lt 1) {
    Write-Error "Database '$Database' is missing migration '09_cross_module_hardening.sql'. Run scripts/provision_db.ps1 -Database $Database first."
    exit 1
}

$existingCounts = (Invoke-DemoSql -SqlContent "SELECT (SELECT COUNT(*) FROM Acc_JournalEntries), (SELECT COUNT(*) FROM Pur_PurchaseOrders), (SELECT COUNT(*) FROM Pos_SalesTransactions), (SELECT COUNT(*) FROM Pur_VendorReturns), (SELECT COUNT(*) FROM Pur_RestockRequests);" -QueryMode).Trim() -split "`t"
if ([int]$existingCounts[0] -gt 0 -or [int]$existingCounts[1] -gt 0 -or [int]$existingCounts[2] -gt 0 -or [int]$existingCounts[3] -gt 0 -or [int]$existingCounts[4] -gt 0) {
    Write-Error "Database '$Database' already contains transactional data (JE=$($existingCounts[0]), PO=$($existingCounts[1]), POS=$($existingCounts[2]), RTV=$($existingCounts[3]), RR=$($existingCounts[4])). Re-run scripts/provision_db.ps1 -Database $Database -Recreate before seeding defense demo data."
    exit 1
}

# 2. Phase A: Rolled-back 2026 -> 2027 Pos_ReceiptSequence rollover & Acc_JournalSequences check
$rolloverProbeSql = @"
SELECT COUNT(*) FROM Acc_JournalSequences
WHERE FiscalYear IN (2026, 2027)
  AND SourceApp IN ('VISTA.Procurement', 'VISTA.Inventory', 'VISTA.PointOfSale', 'VISTA.Accounting');
START TRANSACTION;
SELECT FiscalYear, NextValue, LENGTH(LastIntegrityHash), RowVersion INTO @preFy, @preNext, @preHashLen, @preRv
FROM Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE;
UPDATE Pos_ReceiptSequence
SET FiscalYear = 2027, NextValue = 1, RowVersion = RowVersion + 1
WHERE Id = 1;
SELECT FiscalYear, NextValue, LENGTH(LastIntegrityHash), RowVersion
FROM Pos_ReceiptSequence WHERE Id = 1;
ROLLBACK;
SELECT FiscalYear, NextValue, RowVersion FROM Pos_ReceiptSequence WHERE Id = 1;
"@
$probeLines = @((Invoke-DemoSql -SqlContent $rolloverProbeSql -QueryMode) -split "\r?\n" | Where-Object { -not [string]::IsNullOrWhiteSpace($_) })
if ($probeLines.Count -lt 3) {
    Write-Error "Unexpected rollover probe output on '$Database'."
    exit 1
}
$jeSeqCount = [int]$probeLines[0].Trim()
if ($jeSeqCount -ne 8) {
    Write-Error "Expected 8 pre-seeded Acc_JournalSequences rows (2026-2027 x 4 apps), found $jeSeqCount."
    exit 1
}
$duringParts = $probeLines[1].Trim() -split "`t"
$afterParts = $probeLines[2].Trim() -split "`t"
if ($duringParts[0] -ne '2027' -or $duringParts[1] -ne '1' -or [int]$duringParts[2] -ne 64 -or $afterParts[0] -ne '2026' -or $afterParts[1] -ne '1') {
    Write-Error "Pos_ReceiptSequence 2026->2027 rollover probe failed (during=$($probeLines[1]), after=$($probeLines[2]))."
    exit 1
}
Write-Output "PASS: Verified 2026->2027 Pos_ReceiptSequence rollover probe (rolled back) and 8 Acc_JournalSequences rows."

# 3. Phase B: Deterministic Cross-App Demo Dataset (VAT default or -NonVat 2551Q mode)
$isVatMode = -not $NonVat.IsPresent
$modeLabel = if ($isVatMode) { 'VAT-Registered (12% VAT / 2550M)' } else { 'Non-VAT (3% Percentage Tax / 2551Q)' }

if ($isVatMode) {
    $isVatInt = 1
    $tinSql = "'123-456-789-000'"
    $tinCanon = '123-456-789-000'
    $gr1VatClass = 0
    $fertCost4 = '1000.0000'
    $fertCogs4 = '4000.0000'
    $fertCogs2 = '4000.00'
    $fertBatchInit = '20000.00'
    $fertBatchRem = '14000.00'
    $fertSale3Cogs4 = '2000.0000'
    $fertSale3Cogs2 = '2000.00'
    $pestCost4 = '300.0000'
    $pestBatch2Init = '600.00'
    $pestBatch3Init = '2400.00'
    $pestBatch3Rem = '2100.00'
    $rtvExVat4 = '300.0000'
    $rtvVat4 = '36.0000'
    $rtvGlInv4 = '300.0000'
    $rtvGlInv2 = '300.00'
    $rtvVatGlLine = "(@jePur4, '1150', 0.00, 36.00, 'Input VAT reversal RTV-2026-0001'),"
    $histVatYear = 2026
    $histVatPeriod = 11
    $histVatPeriodType = 0
    $histVatFormType = 0
    $histVatFiledAt = '2026-12-01 02:00:00.000000'
    $histVatGenAt = '2026-12-01 01:30:00.000000'
    $histVatExtRef = 'eBIR-2550M-202611-004821'
    $shrinkTotal4 = '600.0000'
    $shrinkTotal2 = '600.00'
    $gr1Line1Vatable = '20000.0000'
    $gr1Line1Vat = '2400.0000'
    $gr1Line2Vatable = '3000.0000'
    $gr1Line2Vat = '360.0000'
    $po1InvGl = '23000.00'
    $po1VatGlLine = "(@jePur1, '1150', 2760.00, 0.00, 'Input VAT on GR-2026-0001'),"
    $sale1Treatment = 0
    $sale1Vatable4 = '4464.2900'
    $sale1Exempt4 = '0.0000'
    $sale1Vat4 = '535.7100'
    $sale1Gp4 = '464.2900'
    $sale1Rev2 = '4464.29'
    $sale1VatGlLine = "(@jePos1, '2110', 0.00, 535.71, 'Output VAT on OR-2026-0001'),"
    $sale3FertTreatment = 0
    $sale3FertVatable4 = '2232.1400'
    $sale3FertExempt4 = '0.0000'
    $sale3FertVat4 = '267.8600'
    $sale3FertGp4 = '232.1400'
    $sale3Rev2 = '4182.14'
    $sale3VatGlLine = "(@jePos3, '2110', 0.00, 267.86, 'Output VAT on OR-2027-0001'),"
    $or1Vat4 = '535.7100'
    $or3Vat4 = '267.8600'
} else {
    $isVatInt = 0
    $tinSql = 'NULL'
    $tinCanon = ''
    $gr1VatClass = 1
    $fertCost4 = '1120.0000'
    $fertCogs4 = '4480.0000'
    $fertCogs2 = '4480.00'
    $fertBatchInit = '22400.00'
    $fertBatchRem = '15680.00'
    $fertSale3Cogs4 = '2240.0000'
    $fertSale3Cogs2 = '2240.00'
    $pestCost4 = '336.0000'
    $pestBatch2Init = '672.00'
    $pestBatch3Init = '2688.00'
    $pestBatch3Rem = '2352.00'
    $rtvExVat4 = '0.0000'
    $rtvVat4 = '0.0000'
    $rtvGlInv4 = '336.0000'
    $rtvGlInv2 = '336.00'
    $rtvVatGlLine = ''
    $histVatYear = 2026
    $histVatPeriod = 3
    $histVatPeriodType = 1
    $histVatFormType = 2
    $histVatFiledAt = '2026-10-20 02:00:00.000000'
    $histVatGenAt = '2026-10-20 01:30:00.000000'
    $histVatExtRef = 'eBIR-2551Q-2026Q3-004821'
    $shrinkTotal4 = '672.0000'
    $shrinkTotal2 = '672.00'
    $gr1Line1Vatable = '0.0000'
    $gr1Line1Vat = '0.0000'
    $gr1Line2Vatable = '0.0000'
    $gr1Line2Vat = '0.0000'
    $po1InvGl = '25760.00'
    $po1VatGlLine = ''
    $sale1Treatment = 1
    $sale1Vatable4 = '0.0000'
    $sale1Exempt4 = '5000.0000'
    $sale1Vat4 = '0.0000'
    $sale1Gp4 = '520.0000'
    $sale1Rev2 = '5000.00'
    $sale1VatGlLine = ''
    $sale3FertTreatment = 1
    $sale3FertVatable4 = '0.0000'
    $sale3FertExempt4 = '2500.0000'
    $sale3FertVat4 = '0.0000'
    $sale3FertGp4 = '260.0000'
    $sale3Rev2 = '4450.00'
    $sale3VatGlLine = ''
    $or1Vat4 = '0.0000'
    $or3Vat4 = '0.0000'
}

$skipRotationSql = ''
if ($SkipPasswordRotation.IsPresent) {
    $skipRotationSql = @"
UPDATE Sys_UserAccounts
SET LastPasswordChangeAt = UTC_TIMESTAMP(6),
    FailedLoginAttempts = 0,
    LockedUntil = NULL;
"@
}

$seedSql = @"
START TRANSACTION;

-- Resolve 2026-12 and 2027-01 period IDs (Manila UTC+8)
SET @p2026_12 = (SELECT Id FROM Acc_FinancialPeriods WHERE StartDate = '2026-11-30 16:00:00.000000' LIMIT 1);
SET @p2027_01 = (SELECT Id FROM Acc_FinancialPeriods WHERE StartDate = '2026-12-31 16:00:00.000000' LIMIT 1);

-- 1. VAT Configuration (Id = 1)
UPDATE Pos_VatConfiguration
SET IsVatRegistered = $isVatInt,
    VatRate = 0.1200,
    NonVatPercentageTaxRate = 0.0300,
    BusinessTIN = $tinSql,
    BusinessName = 'Villon Farm Supply',
    BusinessAddress = 'Cagayan de Oro City',
    ModifiedBy = 'seed_defense_demo',
    ModifiedAt = UTC_TIMESTAMP(6),
    RowVersion = RowVersion + 1
WHERE Id = 1;

-- 2. Opening Balances (2026-12-01 00:00:00 PHT = 2026-11-30 16:00:00 UTC)
INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-ACC-2026-0001', 1, 'VISTA.Accounting', 'OPEN-20261201', @p2026_12, '2026-11-30 16:00:00.000000', 'Opening Balances (Dec 2026)', 'accountant', '2026-11-30 16:00:00.000000');
SET @jeOpen = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeOpen, '1010', 50000.00, 0.00, 'Opening Cash on Hand'),
(@jeOpen, '1020', 250000.00, 0.00, 'Opening Cash in Bank'),
(@jeOpen, '3010', 0.00, 300000.00, 'Opening Owner Capital');

-- 3. Procurement Suppliers (TIN / PaymentTerms), POs + GRs + RTV + AP
UPDATE Pur_Vendors SET TaxIdNumber = '201-554-810-000', PaymentTermsDays = 30, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE Id = 1;
UPDATE Pur_Vendors SET TaxIdNumber = '204-882-190-000', PaymentTermsDays = 30, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE Id = 2;
UPDATE Pur_Vendors SET TaxIdNumber = '209-317-445-000', PaymentTermsDays = 15, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE Id = 3;

INSERT INTO Pur_PurchaseOrders (Id, OrderNumber, VendorId, Status, OrderDate, ExpectedDeliveryDate, TotalAmount, Notes, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, 'PO-2026-0001', 1, 3, '2026-12-02 02:00:00.000000', '2026-12-05 02:00:00.000000', 25760.0000, 'Fertilizer & pesticide restock', 0, 'manager', '2026-12-02 02:00:00.000000'),
(2, 'PO-2026-0002', 2, 3, '2026-12-03 02:00:00.000000', '2026-12-06 02:00:00.000000', 22500.0000, 'Hybrid rice seed stock', 0, 'manager', '2026-12-03 02:00:00.000000'),
(3, 'PO-2027-0001', 3, 1, '2027-01-12 02:00:00.000000', '2027-01-18 02:00:00.000000', 10800.0000, 'Pending approval feed restock', 0, 'p_clerk', '2027-01-12 02:00:00.000000');

INSERT INTO Pur_PurchaseOrderLines (Id, PurchaseOrderId, ProductId, ProductName, QuantityOrdered, UnitCost, LineTotal, CreatedBy, CreatedAt) VALUES
(1, 1, 1,  'Complete Fertilizer 14-14-14', 20, 1120.0000, 22400.0000, 'manager', '2026-12-02 02:00:00.000000'),
(2, 1, 6,  'Malathion 57 EC',              10,  336.0000,  3360.0000, 'manager', '2026-12-02 02:00:00.000000'),
(3, 2, 11, 'Hybrid Rice RC222',            15, 1500.0000, 22500.0000, 'manager', '2026-12-03 02:00:00.000000'),
(4, 3, 16, 'Hog Grower Pellets',           10, 1080.0000, 10800.0000, 'p_clerk', '2027-01-12 02:00:00.000000');

INSERT IGNORE INTO Pur_VendorProducts (VendorId, ProductId, ProductName, LastUnitCost, Notes, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, 1,  'Complete Fertilizer 14-14-14', 1120.0000, 'AgriChem catalog link', 0, 'manager', '2026-12-02 02:00:00.000000'),
(1, 6,  'Malathion 57 EC',               336.0000, 'AgriChem catalog link', 0, 'manager', '2026-12-02 02:00:00.000000'),
(2, 11, 'Hybrid Rice RC222',            1500.0000, 'FarmFresh catalog link', 0, 'manager', '2026-12-03 02:00:00.000000'),
(3, 16, 'Hog Grower Pellets',           1080.0000, 'Golden Feeds catalog link', 0, 'manager', '2027-01-12 02:00:00.000000');

INSERT INTO Pur_GoodsReceipts (Id, PurchaseOrderId, ReceiptNumber, ReceivedDate, ReceivedBy, SupplierInvoiceNumber, SupplierDeliveryReceiptNumber, Notes, CreatedBy, CreatedAt) VALUES
(1, 1, 'GR-2026-0001', '2026-12-03 02:00:00.000000', 'p_clerk', 'SI-AC-2026-01', 'DR-AC-2026-0142', 'Delivered complete', 'p_clerk', '2026-12-03 02:00:00.000000'),
(2, 2, 'GR-2026-0002', '2026-12-04 02:00:00.000000', 'p_clerk', 'SI-FF-2026-02', 'DR-FF-2026-0088', 'Delivered complete', 'p_clerk', '2026-12-04 02:00:00.000000');

INSERT INTO Pur_GoodsReceiptLines (Id, GoodsReceiptId, ProductId, ProductName, QuantityOrdered, QuantityReceived, UnitCost, ExpiryDate, SupplierLotNumber, HasDiscrepancy, DiscrepancyNotes, VatClassification, VatableSales, VatAmount, CreatedBy, CreatedAt) VALUES
(1, 1, 1,  'Complete Fertilizer 14-14-14', 20, 20, 1120.0000, NULL,                         'LOT-AC-2026-F14',  0, NULL, $gr1VatClass, $gr1Line1Vatable, $gr1Line1Vat, 'p_clerk', '2026-12-03 02:00:00.000000'),
(2, 1, 6,  'Malathion 57 EC',              10, 10,  336.0000, '2027-06-30 00:00:00.000000', 'LOT-AC-2026-M57',  0, NULL, $gr1VatClass, $gr1Line2Vatable, $gr1Line2Vat, 'p_clerk', '2026-12-03 02:00:00.000000'),
(3, 2, 11, 'Hybrid Rice RC222',            15, 15, 1500.0000, '2027-02-05 00:00:00.000000', 'LOT-FF-2026-RC22', 0, NULL, 1,            0.0000,           0.0000,        'p_clerk', '2026-12-04 02:00:00.000000');

INSERT INTO Pur_AccountsPayable (Id, PurchaseOrderId, VendorId, InvoiceNumber, InvoiceDate, DueDate, TotalAmount, AmountPaid, CreditApplied, Balance, IsPaid, Notes, CreatedBy, CreatedAt) VALUES
(1, 1, 1, 'SI-AC-2026-01', '2026-12-03 02:00:00.000000', '2027-01-02 02:00:00.000000', 25760.0000, 15760.0000, 336.0000, 9664.0000,  0, 'Partial bank payment + RTV-2026-0001 AP credit', 'p_clerk', '2026-12-03 02:00:00.000000'),
(2, 2, 2, 'SI-FF-2026-02', '2026-12-04 02:00:00.000000', '2027-01-03 02:00:00.000000', 22500.0000,     0.0000,   0.0000, 22500.0000, 0, 'Net-30 unpaid seed invoice',   'p_clerk', '2026-12-04 02:00:00.000000');

INSERT INTO Pur_AccountsPayablePayments (AccountsPayableId, PaymentMethod, AmountPaid, ReferenceNumber, PaymentDateUtc, CreatedBy, CreatedAt) VALUES
(1, 3, 15760.00, 'BPI-20261205-01', '2026-12-05 03:00:00.000000', 'manager', '2026-12-05 03:00:00.000000');

-- Inventory Batches (Batch 1: 20->14 FERT-001; Batch 2: 2->0 expired PEST-001; Batch 3: 8->7 PEST-001 after RTV; Batch 4: 15->12 SEED-001)
INSERT INTO Inv_StockBatches (Id, ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SupplierLotNumber, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt) VALUES
(1, 1,  20, 14, $fertCost4, $fertBatchInit,  $fertBatchRem,   '2026-12-03 02:00:00.000000', NULL,                         'LOT-AC-2026-F14',  1, 'VISTA.Procurement', 'p_clerk', '2026-12-03 02:00:00.000000'),
(2, 6,   2,  0, $pestCost4, $pestBatch2Init, 0.00,            '2026-12-03 02:00:00.000000', '2026-12-10 00:00:00.000000', 'LOT-AC-2026-M57A', 1, 'VISTA.Procurement', 'p_clerk', '2026-12-03 02:00:00.000000'),
(3, 6,   8,  7, $pestCost4, $pestBatch3Init, $pestBatch3Rem,  '2026-12-03 02:00:00.000000', '2027-06-30 00:00:00.000000', 'LOT-AC-2026-M57',  1, 'VISTA.Procurement', 'p_clerk', '2026-12-03 02:00:00.000000'),
(4, 11, 15, 12, 1500.0000,  22500.00,        18000.00,        '2026-12-04 02:00:00.000000', '2027-02-05 00:00:00.000000', 'LOT-FF-2026-RC22', 2, 'VISTA.Procurement', 'p_clerk', '2026-12-04 02:00:00.000000');

-- Supplier Return (Wave 1 RTV-2026-0001: 1 bottle Malathion 57 EC returned for AP credit)
INSERT INTO Pur_VendorReturns (Id, ReturnNumber, GoodsReceiptId, PurchaseOrderId, VendorId, ReturnDate, Reason, Notes, SettlementMode, SupplierCreditMemoRef, TotalGrossAmount, TotalExVatAmount, TotalVatAmount, AuthorizedBy, CreatedBy, CreatedAt, RowVersion) VALUES
(1, 'RTV-2026-0001', 1, 1, 1, '2026-12-06 04:00:00.000000', 'Damaged on Arrival', '1 cracked bottle returned to supplier for AP credit', 'ApCredit', 'CM-AC-2026-001', 336.0000, $rtvExVat4, $rtvVat4, 'manager', 'manager', '2026-12-06 04:00:00.000000', 1);

INSERT INTO Pur_VendorReturnLines (Id, VendorReturnId, GoodsReceiptLineId, StockBatchId, ProductId, ProductName, QuantityReturned, GrossUnitCost, ExVatUnitCost, VatClassification, GrossLineTotal, VatableSalesReversal, VatAmountReversal, GlInventoryCostReversal, CreatedBy, CreatedAt) VALUES
(1, 1, 2, 3, 6, 'Malathion 57 EC', 1, 336.0000, $pestCost4, $gr1VatClass, 336.0000, $rtvExVat4, $rtvVat4, $rtvGlInv4, 'manager', '2026-12-06 04:00:00.000000');

-- Wave 1 Restock Requests (1 converted to PO-2026-0002, 1 open critical request for Hog Grower Pellets)
INSERT INTO Pur_RestockRequests (ProductId, ProductName, RequestedQuantity, CurrentStockSnapshot, AvgDailySalesSnapshot, EstimatedDaysToStockout, Urgency, Reason, Status, ConvertedToPOId, RequestedBy, RequestedAt, ReviewedBy, ReviewedAt, ReviewNotes) VALUES
(11, 'Hybrid Rice RC222',  15, 0, 0.8000, 0.00, 'High',     'Pre-planting season seed replenishment', 'ConvertedToPO', 2,    'inv_clerk', '2026-12-03 01:00:00.000000', 'p_clerk', '2026-12-03 01:45:00.000000', 'Converted to PO-2026-0002'),
(16, 'Hog Grower Pellets', 20, 0, 1.5000, 0.00, 'Critical', 'Zero stock ahead of January hog-growing cycle', 'Open', NULL, 'inv_clerk', '2027-01-11 02:00:00.000000', NULL, NULL, NULL);

-- Procurement GL Entries
INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-PUR-2026-0001', 2, 'VISTA.Procurement', 'GR-2026-0001', @p2026_12, '2026-12-03 02:00:00.000000', 'Goods Receipt GR-2026-0001 (PO-2026-0001)', 'p_clerk', '2026-12-03 02:00:00.000000');
SET @jePur1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePur1, '1200', $po1InvGl, 0.00, 'Inventory intake GR-2026-0001'),
$po1VatGlLine
(@jePur1, '2010', 0.00, 25760.00, 'AP AgriChem Supplies');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-PUR-2026-0002', 2, 'VISTA.Procurement', 'GR-2026-0002', @p2026_12, '2026-12-04 02:00:00.000000', 'Goods Receipt GR-2026-0002 (PO-2026-0002)', 'p_clerk', '2026-12-04 02:00:00.000000');
SET @jePur2 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePur2, '1200', 22500.00, 0.00, 'Inventory intake GR-2026-0002'),
(@jePur2, '2010', 0.00, 22500.00, 'AP FarmFresh Seeds Corp.');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-PUR-2026-0003', 2, 'VISTA.Procurement', 'AP-PAY-1', @p2026_12, '2026-12-05 03:00:00.000000', 'AP Settlement SI-AC-2026-01 (BPI-20261205-01)', 'manager', '2026-12-05 03:00:00.000000');
SET @jePur3 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePur3, '2010', 15760.00, 0.00, 'AP settlement AgriChem'),
(@jePur3, '1020', 0.00, 15760.00, 'Bank transfer BPI-20261205-01');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-PUR-2026-0004', 2, 'VISTA.Procurement', 'RTV-2026-0001', @p2026_12, '2026-12-06 04:00:00.000000', 'Return to Supplier RTV-2026-0001 (PO-2026-0001 / AgriChem Supplies)', 'manager', '2026-12-06 04:00:00.000000');
SET @jePur4 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePur4, '2010', 336.00, 0.00, 'Supplier return settlement (ApCredit) for RTV-2026-0001'),
$rtvVatGlLine
(@jePur4, '1200', 0.00, $rtvGlInv2, 'Inventory batch deduction for RTV-2026-0001');

-- 4. Inventory Shrinkage Write-Off (2026-12-12 PHT)
INSERT INTO Inv_ShrinkageRecords (Id, ProductId, StockBatchId, QuantityLost, UnitCost, TotalValue, Reason, Notes, RecordedDate, AuthorizedBy, CreatedBy, CreatedAt) VALUES
(1, 6, 2, 2, $pestCost4, $shrinkTotal4, 'Expiry', 'Expired Dec 10 batch write-off', '2026-12-12 03:00:00.000000', 'manager', 'inv_clerk', '2026-12-12 03:00:00.000000');

INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Description, Amount, SourceApp, SourceReferenceId, CreatedBy, CreatedAt) VALUES
('2026-12-12 03:00:00.000000', 'Shrinkage', 'Expired Malathion 57 EC (2 bottles)', $shrinkTotal4, 'VISTA.Inventory', 1, 'inv_clerk', '2026-12-12 03:00:00.000000'),
('2026-12-20 03:00:00.000000', 'Operating', 'Store Electricity & Utilities',       2500.0000,     'VISTA.Accounting', NULL, 'accountant', '2026-12-20 03:00:00.000000');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-INV-2026-0001', 2, 'VISTA.Inventory', 'SHR-1', @p2026_12, '2026-12-12 03:00:00.000000', 'Expiry write-off Malathion 57 EC (Batch #2)', 'inv_clerk', '2026-12-12 03:00:00.000000');
SET @jeInv1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeInv1, '5020', $shrinkTotal2, 0.00, 'Inventory shrinkage expense'),
(@jeInv1, '1200', 0.00, $shrinkTotal2, 'Batch #2 inventory write-off');

-- 5. Cashier Shifts (Shift 1: 2026-12-15; Shift 2: 2027-01-10; both closed cleanly)
INSERT INTO Pos_CashierShifts (Id, TerminalId, CashierUserId, Status, OpeningFloat, ExpectedCash, ClosingFloat, CashVariance, OpenedAtUtc, ClosedAtUtc, ClosedByUserId, Notes, RowVersion) VALUES
(1, 'POS-01', 6, 2, 5000.00, 10000.00, 10000.00, 0.00, '2026-12-15 00:00:00.000000', '2026-12-15 09:00:00.000000', 6, 'Dec 15 shift closed balanced', 2),
(2, 'POS-01', 6, 2, 5000.00, 10450.00, 10450.00, 0.00, '2027-01-10 00:00:00.000000', '2027-01-10 09:00:00.000000', 6, 'Jan 10 shift closed balanced', 2);

-- 6. POS Sales (2026-12 Sale #1 Cash, Sale #2 Credit; 2027-01 Sale #3 Cash)
INSERT INTO Pos_SalesTransactions (Id, TransactionNumber, TerminalId, ShiftId, PaymentIntentId, TransactionDate, CustomerName, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, VatableSales, VatExemptSales, ZeroRatedSales, VatRateSnapshot, IsVatRegisteredSnapshot, IsVoided, VoidReason, CreditAccountId, CreatedBy, CreatedAt) VALUES
(1, 'TXN-POS-01-2026-000001', 'POS-01', 1, NULL, '2026-12-15 02:00:00.000000', 'Walk-in Customer', 1, 5000.0000, 0.0000, $sale1Vat4, 5000.0000, 5000.0000, 0.0000, $sale1Vatable4,      $sale1Exempt4,      0.0000, 0.1200, $isVatInt, 0, NULL, NULL, 'cashier', '2026-12-15 02:00:00.000000'),
(2, 'TXN-POS-01-2026-000002', 'POS-01', 1, NULL, '2026-12-15 03:00:00.000000', 'Juan Dela Cruz',   4, 3900.0000, 0.0000, 0.0000,     3900.0000,    0.0000, 0.0000, 0.0000,              3900.0000,          0.0000, 0.1200, $isVatInt, 0, NULL, 1,    'cashier', '2026-12-15 03:00:00.000000'),
(3, 'TXN-POS-01-2027-000001', 'POS-01', 2, NULL, '2027-01-10 02:00:00.000000', 'Walk-in Customer', 1, 4450.0000, 0.0000, $or3Vat4,   4450.0000, 4500.0000, 50.0000, $sale3FertVatable4, ($sale3FertExempt4 + 1950.0000), 0.0000, 0.1200, $isVatInt, 0, NULL, NULL, 'cashier', '2027-01-10 02:00:00.000000');

INSERT INTO Pos_SalesTransactionLines (Id, TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, Treatment, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, CreatedBy, CreatedAt) VALUES
(1, 1, 1,  'Complete Fertilizer 14-14-14', 4, 1250.0000, 0.0000, 5000.0000, $sale1Treatment,     $sale1Vatable4,     $sale1Exempt4,     0.0000, $sale1Vat4,     'cashier', '2026-12-15 02:00:00.000000'),
(2, 2, 11, 'Hybrid Rice RC222',            2, 1950.0000, 0.0000, 3900.0000, 1,                   0.0000,             3900.0000,         0.0000, 0.0000,         'cashier', '2026-12-15 03:00:00.000000'),
(3, 3, 1,  'Complete Fertilizer 14-14-14', 2, 1250.0000, 0.0000, 2500.0000, $sale3FertTreatment, $sale3FertVatable4, $sale3FertExempt4, 0.0000, $sale3FertVat4, 'cashier', '2027-01-10 02:00:00.000000'),
(4, 3, 11, 'Hybrid Rice RC222',            1, 1950.0000, 0.0000, 1950.0000, 1,                   0.0000,             1950.0000,         0.0000, 0.0000,         'cashier', '2027-01-10 02:00:00.000000');

INSERT INTO Inv_SaleCogs (TransactionId, ProductId, BatchId, QuantityDeducted, UnitCost, Cogs, GlCostDeducted, DeductedAt, SourceApp, CreatedBy) VALUES
(1, 1,  1, 4, $fertCost4, $fertCogs4,      $fertCogs2,      '2026-12-15 02:00:00.000000', 'VISTA.PointOfSale', 'cashier'),
(2, 11, 4, 2, 1500.0000,  3000.0000,       3000.00,         '2026-12-15 03:00:00.000000', 'VISTA.PointOfSale', 'cashier'),
(3, 1,  1, 2, $fertCost4, $fertSale3Cogs4, $fertSale3Cogs2, '2027-01-10 02:00:00.000000', 'VISTA.PointOfSale', 'cashier'),
(3, 11, 4, 1, 1500.0000,  1500.0000,       1500.00,         '2027-01-10 02:00:00.000000', 'VISTA.PointOfSale', 'cashier');

INSERT INTO Inv_StockMovements (ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) VALUES
(1,  'Receipt',      20, '2026-12-03 02:00:00.000000', 'VISTA.Procurement', 'p_clerk',   '2026-12-03 02:00:00.000000'),
(6,  'Receipt',      10, '2026-12-03 02:00:00.000000', 'VISTA.Procurement', 'p_clerk',   '2026-12-03 02:00:00.000000'),
(11, 'Receipt',      15, '2026-12-04 02:00:00.000000', 'VISTA.Procurement', 'p_clerk',   '2026-12-04 02:00:00.000000'),
(6,  'VendorReturn', -1, '2026-12-06 04:00:00.000000', 'VISTA.Procurement', 'manager',   '2026-12-06 04:00:00.000000'),
(6,  'Shrinkage',    -2, '2026-12-12 03:00:00.000000', 'VISTA.Inventory',   'inv_clerk', '2026-12-12 03:00:00.000000'),
(1,  'Sale',      -4, '2026-12-15 02:00:00.000000', 'VISTA.PointOfSale', 'cashier',   '2026-12-15 02:00:00.000000'),
(11, 'Sale',      -2, '2026-12-15 03:00:00.000000', 'VISTA.PointOfSale', 'cashier',   '2026-12-15 03:00:00.000000'),
(1,  'Sale',      -2, '2027-01-10 02:00:00.000000', 'VISTA.PointOfSale', 'cashier',   '2027-01-10 02:00:00.000000'),
(11, 'Sale',      -1, '2027-01-10 02:00:00.000000', 'VISTA.PointOfSale', 'cashier',   '2027-01-10 02:00:00.000000');

INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES
('2026-12-15 02:00:00.000000', 1, 1, 1,  'Complete Fertilizer 14-14-14', 4, 5000.0000, 0.0000, 5000.0000, $sale1Vatable4,     $sale1Exempt4,     0.0000, $sale1Vat4,     $sale1Treatment,     $fertCogs4,      $sale1Gp4,     'VISTA.PointOfSale', 'cashier', '2026-12-15 02:00:00.000000'),
('2026-12-15 03:00:00.000000', 2, 4, 11, 'Hybrid Rice RC222',            2, 3900.0000, 0.0000, 3900.0000, 0.0000,             3900.0000,         0.0000, 0.0000,         1,                   3000.0000,       900.0000,      'VISTA.PointOfSale', 'cashier', '2026-12-15 03:00:00.000000'),
('2027-01-10 02:00:00.000000', 3, 1, 1,  'Complete Fertilizer 14-14-14', 2, 2500.0000, 0.0000, 2500.0000, $sale3FertVatable4, $sale3FertExempt4, 0.0000, $sale3FertVat4, $sale3FertTreatment, $fertSale3Cogs4, $sale3FertGp4, 'VISTA.PointOfSale', 'cashier', '2027-01-10 02:00:00.000000'),
('2027-01-10 02:00:00.000000', 3, 1, 11, 'Hybrid Rice RC222',            1, 1950.0000, 0.0000, 1950.0000, 0.0000,             1950.0000,         0.0000, 0.0000,         1,                   1500.0000,       450.0000,      'VISTA.PointOfSale', 'cashier', '2027-01-10 02:00:00.000000');

-- Utang Credit Account #1 (3,900.00 charge - 1,000.00 cash collection = 2,900.00 open balance)
UPDATE Pos_CreditAccounts
SET CurrentBalance = 2900.0000,
    TotalCreditExtended = 3900.0000,
    TotalPaymentsReceived = 1000.0000,
    IsBlocked = 1,
    LastTransactionDate = '2026-12-15 03:00:00.000000',
    Notes = 'Aged Dec 2026 utang balance for AR Aging & SOA demo',
    ModifiedBy = 'cashier',
    ModifiedAt = '2027-01-10 04:00:00.000000',
    RowVersion = RowVersion + 1
WHERE Id = 1;

INSERT INTO Pos_CreditPayments (CreditAccountId, ShiftId, PaymentAmount, PaymentDate, PaymentMethod, Notes, ReceivedBy, CreatedBy, CreatedAt) VALUES
(1, 2, 1000.0000, '2027-01-10 04:00:00.000000', 1, 'Partial cash utang collection', 'cashier', 'cashier', '2027-01-10 04:00:00.000000');

-- POS GL Entries
INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-POS-2026-0001', 2, 'VISTA.PointOfSale', 'TXN-POS-01-2026-000001', @p2026_12, '2026-12-15 02:00:00.000000', 'POS Cash Sale OR-2026-0001', 'cashier', '2026-12-15 02:00:00.000000');
SET @jePos1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePos1, '1010', 5000.00, 0.00, 'Cash tender OR-2026-0001'),
(@jePos1, '4010', 0.00, $sale1Rev2, 'Sales revenue OR-2026-0001'),
$sale1VatGlLine
(@jePos1, '5010', $fertCogs2, 0.00, 'COGS OR-2026-0001'),
(@jePos1, '1200', 0.00, $fertCogs2, 'Inventory deduction OR-2026-0001');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-POS-2026-0002', 2, 'VISTA.PointOfSale', 'TXN-POS-01-2026-000002', @p2026_12, '2026-12-15 03:00:00.000000', 'POS Utang Sale OR-2026-0002', 'cashier', '2026-12-15 03:00:00.000000');
SET @jePos2 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePos2, '1120', 3900.00, 0.00, 'AR Juan Dela Cruz'),
(@jePos2, '4010', 0.00, 3900.00, 'Sales revenue OR-2026-0002'),
(@jePos2, '5010', 3000.00, 0.00, 'COGS OR-2026-0002'),
(@jePos2, '1200', 0.00, 3000.00, 'Inventory deduction OR-2026-0002');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-POS-2027-0001', 2, 'VISTA.PointOfSale', 'TXN-POS-01-2027-000001', @p2027_01, '2027-01-10 02:00:00.000000', 'POS Cash Sale OR-2027-0001', 'cashier', '2027-01-10 02:00:00.000000');
SET @jePos3 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePos3, '1010', 4450.00, 0.00, 'Cash tender OR-2027-0001'),
(@jePos3, '4010', 0.00, $sale3Rev2, 'Sales revenue OR-2027-0001'),
$sale3VatGlLine
(@jePos3, '5010', ($fertSale3Cogs2 + 1500.00), 0.00, 'COGS OR-2027-0001'),
(@jePos3, '1200', 0.00, ($fertSale3Cogs2 + 1500.00), 'Inventory deduction OR-2027-0001');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-POS-2027-0002', 2, 'VISTA.PointOfSale', 'UTANG-PAY-1', @p2027_01, '2027-01-10 04:00:00.000000', 'Utang Cash Collection (Juan Dela Cruz)', 'cashier', '2027-01-10 04:00:00.000000');
SET @jePos4 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePos4, '1010', 1000.00, 0.00, 'Cash utang collection'),
(@jePos4, '1120', 0.00, 1000.00, 'Reduce AR Juan Dela Cruz');

-- 7. Accounting Operating Expense (2026-12-20) & Adjusting Entry (2026-12-28)
INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-ACC-2026-0002', 2, 'VISTA.Accounting', 'OPEX-20261220', @p2026_12, '2026-12-20 03:00:00.000000', 'Store Electricity & Utilities', 'accountant', '2026-12-20 03:00:00.000000');
SET @jeAcc2 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeAcc2, '6010', 2500.00, 0.00, 'Store Electricity & Utilities'),
(@jeAcc2, '1020', 0.00, 2500.00, 'Bank payment for utilities');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-ACC-2026-0003', 3, 'VISTA.Accounting', 'ADJ-20261228', @p2026_12, '2026-12-28 04:00:00.000000', 'Accrued Store Rent - Dec 2026', 'accountant', '2026-12-28 04:00:00.000000');
SET @jeAcc3 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeAcc3, '6010', 3000.00, 0.00, 'Accrued Dec 2026 store rent'),
(@jeAcc3, '2020', 0.00, 3000.00, 'Accrued Expenses payable');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES ('JE-ACC-2026-0004', 3, 'VISTA.Accounting', 'ADJ-20261229', @p2026_12, '2026-12-29 04:00:00.000000', 'Accrued Store Security - Dec 2026', 'accountant', '2026-12-29 04:00:00.000000');
SET @jeAcc4 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeAcc4, '6010', 1500.00, 0.00, 'Accrued Dec 2026 store security'),
(@jeAcc4, '2020', 0.00, 1500.00, 'Accrued Expenses payable');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, ReversedJournalEntryId, CreatedBy, CreatedAt)
VALUES ('JE-ACC-2027-0001', 3, 'VISTA.Accounting', 'REV-JE-ACC-2026-0003', @p2027_01, '2026-12-31 16:00:00.000000', 'Reversal of JE-ACC-2026-0003: Jan 1 accrual reversal for Dec store rent', @jeAcc3, 'accountant', '2026-12-31 16:00:00.000000');
SET @jeAccRev1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeAccRev1, '2020', 3000.00, 0.00, 'Reversal of JE-ACC-2026-0003'),
(@jeAccRev1, '6010', 0.00, 3000.00, 'Reversal of JE-ACC-2026-0003');

-- Historical Filed Nil BIR Return (keeps 2026-12 & 2027-01 completely unfiled for live demo)
INSERT INTO Acc_VatReturns (Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, FiledAt, FiledBy, GeneratedAt, IsVatRegisteredSnapshot, ExternalFilingReference, CreatedBy, CreatedAt) VALUES
($histVatYear, $histVatPeriod, $histVatPeriodType, $histVatFormType, 0, 0.00, 0.00, 0.00, 0.00, 0.00, 0.00, 0.00, 2, '$histVatFiledAt', 'accountant', '$histVatGenAt', $isVatInt, '$histVatExtRef', 'accountant', '$histVatGenAt');

-- 8. Official Receipts + Canonical SHA-256 Chain (2026 -> 2027 rollover)
SET @genesis = REPEAT('0', 64);
SET @payload1 = '{"ReceiptNumber":"OR-2026-0001","IssueDate":"2026-12-15T02:00:00.000000Z","TransactionId":1,"BusinessTIN":"$tinCanon","TotalAmount":"5000.0000","VatAmount":"$or1Vat4","Items":[{"ProductId":1,"Qty":4,"UnitPrice":"1250.0000","LineTotal":"5000.0000"}]}';
SET @hash1 = LOWER(SHA2(CONCAT(@payload1, @genesis), 256));

SET @payload2 = '{"ReceiptNumber":"OR-2026-0002","IssueDate":"2026-12-15T03:00:00.000000Z","TransactionId":2,"BusinessTIN":"$tinCanon","TotalAmount":"3900.0000","VatAmount":"0.0000","Items":[{"ProductId":11,"Qty":2,"UnitPrice":"1950.0000","LineTotal":"3900.0000"}]}';
SET @hash2 = LOWER(SHA2(CONCAT(@payload2, @hash1), 256));

SET @payload3 = '{"ReceiptNumber":"OR-2027-0001","IssueDate":"2027-01-10T02:00:00.000000Z","TransactionId":3,"BusinessTIN":"$tinCanon","TotalAmount":"4450.0000","VatAmount":"$or3Vat4","Items":[{"ProductId":1,"Qty":2,"UnitPrice":"1250.0000","LineTotal":"2500.0000"},{"ProductId":11,"Qty":1,"UnitPrice":"1950.0000","LineTotal":"1950.0000"}]}';
SET @hash3 = LOWER(SHA2(CONCAT(@payload3, @hash2), 256));

INSERT INTO Pos_OfficialReceipts (Id, TransactionId, ReceiptNumber, BusinessName, BusinessAddress, BusinessTIN, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) VALUES
(1, 1, 'OR-2026-0001', 'Villon Farm Supply', 'Cagayan de Oro City', $tinSql, '2026-12-15 02:00:00.000000', 5000.0000, $or1Vat4, $isVatInt, @hash1, 'cashier', '2026-12-15 02:00:00.000000'),
(2, 2, 'OR-2026-0002', 'Villon Farm Supply', 'Cagayan de Oro City', $tinSql, '2026-12-15 03:00:00.000000', 3900.0000, 0.0000,    $isVatInt, @hash2, 'cashier', '2026-12-15 03:00:00.000000'),
(3, 3, 'OR-2027-0001', 'Villon Farm Supply', 'Cagayan de Oro City', $tinSql, '2027-01-10 02:00:00.000000', 4450.0000, $or3Vat4, $isVatInt, @hash3, 'cashier', '2027-01-10 02:00:00.000000');

INSERT INTO Pos_ReceiptIntegrity (Id, ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) VALUES
(1, 1, @hash1, @genesis, '2036-12-15 02:00:00.000000', @payload1, 'cashier', '2026-12-15 02:00:00.000000'),
(2, 2, @hash2, @hash1,   '2036-12-15 03:00:00.000000', @payload2, 'cashier', '2026-12-15 03:00:00.000000'),
(3, 3, @hash3, @hash2,   '2037-01-10 02:00:00.000000', @payload3, 'cashier', '2027-01-10 02:00:00.000000');

-- 9. Actionable Notification Bell Seeds
INSERT INTO Pur_ReorderSuggestions (ProductId, ProductName, CurrentStock, ReorderPoint, SuggestedQuantity, PreferredVendorId, PreferredVendorName, EstimatedLeadTimeDays, IsSeasonalAdjusted, Status, ConvertedToPOId, CreatedBy, CreatedAt) VALUES
(16, 'Hog Grower Pellets', 0, 10, 20, 3, 'Golden Feeds Trading', 3, 0, 'Pending', NULL, 'seed_defense_demo', '2027-01-12 02:00:00.000000');

INSERT INTO Pur_PriceChangeAlerts (ProductId, ProductName, VendorId, VendorName, PreviousUnitCost, NewUnitCost, ChangePercent, ChangeDirection, GoodsReceiptId, IsAcknowledged, AcknowledgedAt, CreatedBy, CreatedAt) VALUES
(1, 'Complete Fertilizer 14-14-14', 1, 'AgriChem Supplies', 1070.0000, 1120.0000, 4.6729, 'Increase', 1, 0, NULL, 'seed_defense_demo', '2026-12-03 02:00:00.000000');

-- 10. Cross-App Activity Logs (07_activity_logs.sql)
INSERT INTO Sys_ActivityLogs (OccurredAt, SourceApp, UserId, Username, UserRole, ActionType, EntityType, EntityId, Summary, MachineName, IsSuccess) VALUES
('2026-12-02 01:55:00.000000', 'VISTA.Procurement', 4, 'p_clerk',    4, 'LOGIN_SUCCESS',        'UserAccount',      '4',     'Signed into VISTA.Procurement.', 'LAPTOP-329J1C6D', 1),
('2026-12-02 02:00:00.000000', 'VISTA.Procurement', 1, 'manager',    1, 'PO_SUBMITTED',         'PurchaseOrder',    '1',     'Submitted PO-2026-0001 for AgriChem Supplies (P25,760.00).', 'LAPTOP-329J1C6D', 1),
('2026-12-03 01:00:00.000000', 'VISTA.Inventory',   5, 'inv_clerk',  5, 'RESTOCK_REQUESTED',    'RestockRequest',   '1',     'Requested 15 kg Hybrid Rice RC222 (High urgency).', 'LAPTOP-329J1C6D', 1),
('2026-12-03 02:00:00.000000', 'VISTA.Procurement', 4, 'p_clerk',    4, 'PO_RECEIVED',          'GoodsReceipt',     '1',     'Received GR-2026-0001 against PO-2026-0001 (SI-AC-2026-01).', 'LAPTOP-329J1C6D', 1),
('2026-12-06 04:00:00.000000', 'VISTA.Procurement', 1, 'manager',    1, 'VENDOR_RETURN_POSTED', 'Pur_VendorReturns','1',     'Posted supplier return RTV-2026-0001 for PO-2026-0001 (P336.00, ApCredit).', 'LAPTOP-329J1C6D', 1),
('2026-12-12 03:00:00.000000', 'VISTA.Inventory',   5, 'inv_clerk',  5, 'SHRINKAGE_RECORDED',   'ShrinkageRecord',  '1',     'Wrote off 2 expired bottles of Malathion 57 EC (Batch #2).', 'LAPTOP-329J1C6D', 1),
('2026-12-15 02:00:00.000000', 'VISTA.PointOfSale', 6, 'cashier',    6, 'POS_CHECKOUT',         'SalesTransaction', '1',     'Completed Cash checkout OR-2026-0001 (P5,000.00).', 'LAPTOP-329J1C6D', 1),
('2026-12-20 03:00:00.000000', 'VISTA.Accounting',  7, 'accountant', 7, 'EXPENSE_POSTED',       'ExpenseRecord',    '2',     'Posted Store Electricity & Utilities (P2,500.00).', 'LAPTOP-329J1C6D', 1),
('2026-12-28 04:00:00.000000', 'VISTA.Accounting',  7, 'accountant', 7, 'GL_ADJUSTING_POSTED',  'JournalEntry',     CAST(@jeAcc3 AS CHAR), 'Posted adjusting JE-ACC-2026-0003 (Accrued Store Rent - Dec 2026).', 'LAPTOP-329J1C6D', 1),
('2026-12-31 16:00:00.000000', 'VISTA.Accounting',  7, 'accountant', 7, 'GL_REVERSAL_POSTED',   'JournalEntry',     CAST(@jeAccRev1 AS CHAR), 'Reversed adjusting JE JE-ACC-2026-0003 via JE-ACC-2027-0001.', 'LAPTOP-329J1C6D', 1),
('2026-12-01 02:00:00.000000', 'VISTA.Accounting',  7, 'accountant', 7, 'VAT_RETURN_FILED',     'VatReturn',        '1',     'Filed historical nil BIR return ($histVatExtRef).', 'LAPTOP-329J1C6D', 1);

-- 11. Advance Sequence Tables
UPDATE Pur_OrderSequences SET NextValue = 3, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE SeqKey IN ('PO-2026', 'GR-2026');
UPDATE Pur_OrderSequences SET NextValue = 2, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE SeqKey = 'PO-2027';
INSERT INTO Pur_OrderSequences (SeqKey, NextValue, CreatedBy, CreatedAt, RowVersion)
VALUES ('RTV-2026', 2, 'seed_defense_demo', UTC_TIMESTAMP(6), 1)
ON DUPLICATE KEY UPDATE NextValue = 2, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1;
UPDATE Pos_TransactionSequences SET NextValue = 3, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE TerminalId = 'POS-01' AND FiscalYear = 2026;
UPDATE Pos_TransactionSequences SET NextValue = 2, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE TerminalId = 'POS-01' AND FiscalYear = 2027;
UPDATE Pos_ReceiptSequence SET FiscalYear = 2027, NextValue = 2, LastIntegrityHash = @hash3, ModifiedBy = 'seed_defense_demo', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE Id = 1;

UPDATE Acc_JournalSequences SET NextValue = 5 WHERE SourceApp = 'VISTA.Procurement' AND FiscalYear = 2026;
UPDATE Acc_JournalSequences SET NextValue = 2 WHERE SourceApp = 'VISTA.Inventory'   AND FiscalYear = 2026;
UPDATE Acc_JournalSequences SET NextValue = 3 WHERE SourceApp = 'VISTA.PointOfSale' AND FiscalYear = 2026;
UPDATE Acc_JournalSequences SET NextValue = 3 WHERE SourceApp = 'VISTA.PointOfSale' AND FiscalYear = 2027;
UPDATE Acc_JournalSequences SET NextValue = 5 WHERE SourceApp = 'VISTA.Accounting'  AND FiscalYear = 2026;
UPDATE Acc_JournalSequences SET NextValue = 2 WHERE SourceApp = 'VISTA.Accounting'  AND FiscalYear = 2027;

$skipRotationSql

COMMIT;
"@

[void](Invoke-DemoSql -SqlContent $seedSql)

# 4. Phase C: Built-in Centavo Tie-Out Assertions
$assertSql = @"
SELECT
    (SELECT COUNT(*) FROM (
        SELECT JournalEntryId
        FROM Acc_JournalEntryLines
        GROUP BY JournalEntryId
        HAVING ABS(SUM(Debit) - SUM(Credit)) > 0.00
    ) unb) AS UnbalancedEntries,
    (SELECT ABS(
        COALESCE((SELECT SUM(l.Debit - l.Credit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '1120'), 0.00) -
        COALESCE((SELECT ROUND(SUM(CurrentBalance), 2) FROM Pos_CreditAccounts WHERE IsDeleted = 0), 0.00)
    )) AS ArDiff,
    (SELECT ABS(
        COALESCE((SELECT SUM(l.Credit - l.Debit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '2010'), 0.00) -
        COALESCE((SELECT ROUND(SUM(Balance), 2) FROM Pur_AccountsPayable WHERE IsPaid = 0), 0.00)
    )) AS ApDiff,
    (SELECT ABS(
        COALESCE((SELECT SUM(l.Debit - l.Credit) FROM Acc_JournalEntryLines l WHERE l.AccountCode = '1200'), 0.00) -
        COALESCE((SELECT ROUND(SUM(RemainingGlCost), 2) FROM Inv_StockBatches WHERE QuantityRemaining > 0), 0.00)
    )) AS InvDiff,
    (SELECT ABS(
        COALESCE((SELECT SUM(CASE WHEN coa.AccountType = 'Asset' THEN l.Debit - l.Credit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode), 0.00) -
        (
            COALESCE((SELECT SUM(CASE WHEN coa.AccountType IN ('Liability','Equity') THEN l.Credit - l.Debit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode), 0.00) +
            COALESCE((SELECT SUM(CASE WHEN coa.AccountType IN ('Revenue','Expense') THEN l.Credit - l.Debit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode), 0.00)
        )
    )) AS EqDiff,
    (SELECT ABS(
        COALESCE((SELECT SUM(CASE WHEN l.AccountCode IN ('4010','4020') THEN l.Credit - l.Debit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId WHERE e.EntryType = 2), 0.00) -
        COALESCE((SELECT ROUND(SUM(NetAmount - OutputVat), 2) FROM Acc_RevenueRecords), 0.00)
    )) AS OpRevDiff,
    (SELECT ABS(
        COALESCE((SELECT SUM(CASE WHEN l.AccountCode = '5020' OR (l.AccountCode LIKE '6%' AND l.AccountCode NOT IN ('6070','6080')) THEN l.Debit - l.Credit ELSE 0.00 END) FROM Acc_JournalEntryLines l JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId WHERE e.EntryType = 2), 0.00) -
        COALESCE((SELECT ROUND(SUM(Amount), 2) FROM Acc_ExpenseRecords), 0.00)
    )) AS OpExpDiff,
    (SELECT CASE WHEN rs.FiscalYear = 2027 AND rs.NextValue = 2 AND rs.LastIntegrityHash = o.IntegrityHash THEN 0 ELSE 1 END
     FROM Pos_ReceiptSequence rs JOIN Pos_OfficialReceipts o ON o.ReceiptNumber = 'OR-2027-0001'
     WHERE rs.Id = 1) AS SeqHashMismatch,
    (SELECT ABS(
        COALESCE((SELECT SUM(CASE WHEN l.AccountCode = '2110' THEN l.Credit - l.Debit WHEN l.AccountCode = '1150' THEN -(l.Debit - l.Credit) ELSE 0.00 END) FROM Acc_JournalEntryLines l), 0.00) -
        (
            COALESCE((SELECT ROUND(SUM(t.VatAmount), 2) FROM Pos_SalesTransactions t WHERE t.IsVoided = 0 AND NOT EXISTS (SELECT 1 FROM Acc_VatReturns vr WHERE vr.FilingStatus >= 2 AND ((vr.FormType = 0 AND vr.Year = YEAR(t.TransactionDate + INTERVAL 8 HOUR) AND vr.Period = MONTH(t.TransactionDate + INTERVAL 8 HOUR)) OR (vr.FormType = 1 AND vr.Year = YEAR(t.TransactionDate + INTERVAL 8 HOUR) AND vr.Period = QUARTER(t.TransactionDate + INTERVAL 8 HOUR))))), 0.00) -
            (
                COALESCE((SELECT ROUND(SUM(grl.VatAmount), 2) FROM Pur_GoodsReceiptLines grl INNER JOIN Pur_GoodsReceipts gr ON gr.Id = grl.GoodsReceiptId WHERE grl.VatClassification = 0 AND grl.QuantityReceived > 0 AND NOT EXISTS (SELECT 1 FROM Acc_VatReturns vr WHERE vr.FilingStatus >= 2 AND ((vr.FormType = 0 AND vr.Year = YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AND vr.Period = MONTH(gr.ReceivedDate + INTERVAL 8 HOUR)) OR (vr.FormType = 1 AND vr.Year = YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AND vr.Period = QUARTER(gr.ReceivedDate + INTERVAL 8 HOUR))))), 0.00) -
                COALESCE((SELECT ROUND(SUM(vrl.VatAmountReversal), 2) FROM Pur_VendorReturnLines vrl INNER JOIN Pur_VendorReturns vr ON vr.Id = vrl.VendorReturnId WHERE vrl.VatClassification = 0 AND vrl.QuantityReturned > 0 AND NOT EXISTS (SELECT 1 FROM Acc_VatReturns vatr WHERE vatr.FilingStatus >= 2 AND ((vatr.FormType = 0 AND vatr.Year = YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AND vatr.Period = MONTH(vr.ReturnDate + INTERVAL 8 HOUR)) OR (vatr.FormType = 1 AND vatr.Year = YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AND vatr.Period = QUARTER(vr.ReturnDate + INTERVAL 8 HOUR))))), 0.00)
            )
        )
    )) AS UnfiledVatDiff,
    (SELECT ABS(
        COALESCE((SELECT ROUND(SUM(CreditApplied), 2) FROM Pur_AccountsPayable), 0.00) -
        COALESCE((SELECT ROUND(SUM(TotalGrossAmount), 2) FROM Pur_VendorReturns WHERE SettlementMode = 'ApCredit'), 0.00)
    )) AS ApCreditMismatch,
    (SELECT
        (CASE WHEN (SELECT COUNT(*) FROM Sys_ActivityLogs) < 10 THEN 1 ELSE 0 END) +
        (CASE WHEN (SELECT COUNT(*) FROM Pur_RestockRequests) < 2 THEN 1 ELSE 0 END) +
        (CASE WHEN (SELECT COUNT(*) FROM Pur_VendorReturns) < 1 THEN 1 ELSE 0 END) +
        (CASE WHEN (SELECT COUNT(*) FROM Pur_Vendors WHERE TaxIdNumber IS NOT NULL) < 3 THEN 1 ELSE 0 END) +
        (CASE WHEN (SELECT COUNT(*) FROM Inv_StockBatches WHERE SupplierLotNumber IS NOT NULL) < 4 THEN 1 ELSE 0 END) +
        (CASE WHEN (SELECT COUNT(*) FROM Acc_JournalEntries WHERE ReversedJournalEntryId IS NOT NULL) < 1 THEN 1 ELSE 0 END) +
        (CASE WHEN (SELECT COUNT(*) FROM Acc_VatReturns WHERE ExternalFilingReference IS NOT NULL) < 1 THEN 1 ELSE 0 END)
    ) AS Wave12SeedGap;
"@

$assertParts = (Invoke-DemoSql -SqlContent $assertSql -QueryMode).Trim() -split "`t"
if ($assertParts.Count -lt 11) {
    Write-Error "Unexpected assertion output: $($assertParts -join ', ')"
    exit 1
}

$labels = @('UnbalancedEntries', 'ArDiff', 'ApDiff', 'InvDiff', 'EqDiff', 'OpRevDiff', 'OpExpDiff', 'SeqHashMismatch', 'UnfiledVatDiff', 'ApCreditMismatch', 'Wave12SeedGap')
for ($i = 0; $i -lt $labels.Count; $i++) {
    $val = [decimal]::Parse($assertParts[$i].Trim(), $invCulture)
    if ($val -ne 0D) {
        Write-Error "Post-seed tie-out assertion failed for $($labels[$i]): value=$val"
        exit 1
    }
}

Write-Output "PASS: Seeded defense demo dataset on '$Database' in $modeLabel mode (SkipPasswordRotation=$($SkipPasswordRotation.IsPresent)). All 11 GL/Sub-Ledger/OR-Chain/Wave1-2 centavo assertions = 0.00."
exit 0
