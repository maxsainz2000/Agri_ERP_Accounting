-- VISTA QA Fixture: acc_ready
-- Standalone fixture for VISTA.Accounting (P&L, BIR 2550M/2551Q, SLS/SLP RELIEF, SHA-256 Tamper Audit)

DELIMITER $$
BEGIN NOT ATOMIC
    IF DATABASE() <> 'vista_test' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'QA fixture refused: target database must be vista_test.';
    END IF;
END$$
DELIMITER ;

SET @anchor_utc = TIMESTAMP(CONCAT(DATE_FORMAT(UTC_TIMESTAMP(), '%Y-%m-01'), ' 02:00:00.000000'));
SET @anchor2_utc = DATE_ADD(@anchor_utc, INTERVAL 5 MINUTE);
SET @anchor_iso = CONCAT(DATE_FORMAT(@anchor_utc, '%Y-%m-%dT%H:%i:%s'), '.000000Z');
SET @anchor2_iso = CONCAT(DATE_FORMAT(@anchor2_utc, '%Y-%m-%dT%H:%i:%s'), '.000000Z');
SET @anchor_year = YEAR(@anchor_utc);
SET @po_seq_key = CONCAT('PO-', @anchor_year);
SET @gr_seq_key = CONCAT('GR-', @anchor_year);

-- 1. VAT-Registered configuration for 2550M/2550Q & SLS/SLP RELIEF
UPDATE Pos_VatConfiguration
SET IsVatRegistered = 1,
    VatRate = 0.1200,
    NonVatPercentageTaxRate = 0.0300,
    BusinessTIN = '123-456-789-000',
    BusinessName = 'Villon Farm Supply',
    BusinessAddress = 'Cagayan de Oro City',
    ModifiedBy = 'qa_fixture',
    ModifiedAt = @anchor_utc,
    RowVersion = RowVersion + 1
WHERE Id = 1;

-- 2. Procurement PO + Goods Receipt (Input VAT) + Accounts Payable
INSERT INTO Pur_PurchaseOrders (Id, OrderNumber, VendorId, Status, OrderDate, ExpectedDeliveryDate, TotalAmount, Notes, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, CONCAT('PO-', @anchor_year, '-0001'), 1, 3, @anchor_utc, DATE_ADD(@anchor_utc, INTERVAL 5 DAY), 41000.0000, 'QA Accounting seed PO', 0, 'qa_fixture', @anchor_utc);

INSERT INTO Pur_PurchaseOrderLines (Id, PurchaseOrderId, ProductId, ProductName, QuantityOrdered, UnitCost, LineTotal, CreatedBy, CreatedAt) VALUES
(1, 1, 1,  'Complete Fertilizer 14-14-14', 20, 1120.0000, 22400.0000, 'qa_fixture', @anchor_utc),
(2, 1, 11, 'Hybrid Rice RC222',            12, 1550.0000, 18600.0000, 'qa_fixture', @anchor_utc);

INSERT INTO Pur_GoodsReceipts (Id, PurchaseOrderId, ReceiptNumber, ReceivedDate, ReceivedBy, Notes, CreatedBy, CreatedAt) VALUES
(1, 1, CONCAT('GR-', @anchor_year, '-0001'), @anchor_utc, 'manager', 'QA Accounting seed GR', 'qa_fixture', @anchor_utc);

INSERT INTO Pur_GoodsReceiptLines (Id, GoodsReceiptId, ProductId, ProductName, QuantityOrdered, QuantityReceived, UnitCost, ExpiryDate, HasDiscrepancy, DiscrepancyNotes, VatClassification, VatableSales, VatAmount, CreatedBy, CreatedAt) VALUES
(1, 1, 1,  'Complete Fertilizer 14-14-14', 20, 20, 1120.0000, NULL,                                    0, NULL, 0, 20000.0000, 2400.0000, 'qa_fixture', @anchor_utc),
(2, 1, 11, 'Hybrid Rice RC222',            12, 12, 1550.0000, DATE_ADD(@anchor_utc, INTERVAL 180 DAY), 0, NULL, 1,     0.0000,    0.0000, 'qa_fixture', @anchor_utc);

INSERT INTO Pur_AccountsPayable (Id, PurchaseOrderId, VendorId, InvoiceNumber, InvoiceDate, DueDate, TotalAmount, AmountPaid, Balance, IsPaid, Notes, CreatedBy, CreatedAt) VALUES
(1, 1, 1, 'INV-QA-0001', @anchor_utc, DATE_ADD(@anchor_utc, INTERVAL 30 DAY), 41000.0000, 10000.0000, 31000.0000, 0, 'QA Accounting seed AP', 'qa_fixture', @anchor_utc);

INSERT INTO Pur_AccountsPayablePayments (AccountsPayableId, PaymentMethod, AmountPaid, ReferenceNumber, PaymentDateUtc, CreatedBy, CreatedAt) VALUES
(1, 3, 10000.00, 'QA-BANK-0001', @anchor2_utc, 'manager', @anchor2_utc);

UPDATE Pur_OrderSequences SET NextValue = 2, ModifiedBy = 'qa_fixture', ModifiedAt = @anchor_utc, RowVersion = RowVersion + 1
WHERE SeqKey IN (@po_seq_key COLLATE utf8mb4_unicode_ci, @gr_seq_key COLLATE utf8mb4_unicode_ci);

-- 3. Inventory batches + movements (reconciled with sales + shrinkage below)
INSERT INTO Inv_StockBatches (Id, ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt) VALUES
(1, 1,  20, 18, 1000.0000, 20000.00, 18000.00, @anchor_utc, NULL,                                    1,    'VISTA.Procurement', 'qa_fixture', @anchor_utc),
(2, 11, 12, 10, 1550.0000, 18600.00, 15500.00, @anchor_utc, DATE_ADD(@anchor_utc, INTERVAL 180 DAY), 1,    'VISTA.Procurement', 'qa_fixture', @anchor_utc),
(3, 6,   5,  4,  360.0000,  1800.00,  1440.00, DATE_SUB(@anchor_utc, INTERVAL 60 DAY), DATE_SUB(@anchor_utc, INTERVAL 2 DAY), NULL, 'VISTA.Procurement', 'qa_fixture', @anchor_utc);

INSERT INTO Inv_StockMovements (ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) VALUES
(1,  'Receipt',   20, @anchor_utc,                          'VISTA.Procurement', 'qa_fixture', @anchor_utc),
(11, 'Receipt',   12, @anchor_utc,                          'VISTA.Procurement', 'qa_fixture', @anchor_utc),
(6,  'Receipt',    5, DATE_SUB(@anchor_utc, INTERVAL 60 DAY), 'VISTA.Procurement', 'qa_fixture', @anchor_utc),
(1,  'Sale',      -2, @anchor_utc,                          'VISTA.PointOfSale', 'qa_fixture', @anchor_utc),
(11, 'Sale',      -2, @anchor2_utc,                         'VISTA.PointOfSale', 'qa_fixture', @anchor2_utc),
(6,  'Shrinkage', -1, @anchor2_utc,                         'VISTA.Inventory',   'qa_fixture', @anchor2_utc);

-- 4. Two completed POS sales + COGS + RevenueRecords
INSERT INTO Pos_SalesTransactions (Id, TransactionNumber, TerminalId, TransactionDate, CustomerName, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, VatableSales, VatExemptSales, ZeroRatedSales, VatRateSnapshot, IsVatRegisteredSnapshot, IsVoided, VoidReason, CreditAccountId, CreatedBy, CreatedAt) VALUES
(1, CONCAT('TXN-POS-01-', @anchor_year, '-000001'), 'POS-01', @anchor_utc,  'Walk-in Customer', 1, 2500.0000, 0.0000, 267.8600, 2500.0000, 2500.0000, 0.0000, 2232.1400,    0.0000, 0.0000, 0.1200, 1, 0, NULL, NULL, 'cashier', @anchor_utc),
(2, CONCAT('TXN-POS-01-', @anchor_year, '-000002'), 'POS-01', @anchor2_utc, 'Walk-in Customer', 1, 3900.0000, 0.0000,   0.0000, 3900.0000, 4000.0000, 100.0000,   0.0000, 3900.0000, 0.0000, 0.1200, 1, 0, NULL, NULL, 'cashier', @anchor2_utc);

INSERT INTO Pos_SalesTransactionLines (Id, TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, Treatment, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, CreatedBy, CreatedAt) VALUES
(1, 1, 1,  'Complete Fertilizer 14-14-14', 2, 1250.0000, 0.0000, 2500.0000, 0, 2232.1400,    0.0000, 0.0000, 267.8600, 'cashier', @anchor_utc),
(2, 2, 11, 'Hybrid Rice RC222',            2, 1950.0000, 0.0000, 3900.0000, 1,    0.0000, 3900.0000, 0.0000,   0.0000, 'cashier', @anchor2_utc);

INSERT INTO Inv_SaleCogs (TransactionId, ProductId, BatchId, QuantityDeducted, UnitCost, Cogs, GlCostDeducted, DeductedAt, SourceApp, CreatedBy) VALUES
(1, 1,  1, 2, 1000.0000, 2000.0000, 2000.00, @anchor_utc,  'VISTA.PointOfSale', 'cashier'),
(2, 11, 2, 2, 1550.0000, 3100.0000, 3100.00, @anchor2_utc, 'VISTA.PointOfSale', 'cashier');

INSERT INTO Acc_RevenueRecords (RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) VALUES
(@anchor_utc,  1, 1, 1,  'Complete Fertilizer 14-14-14', 2, 2500.0000, 0.0000, 2500.0000, 2232.1400,    0.0000, 0.0000, 267.8600, 0, 2000.0000, 232.1400, 'VISTA.PointOfSale', 'cashier', @anchor_utc),
(@anchor2_utc, 2, 1, 11, 'Hybrid Rice RC222',            2, 3900.0000, 0.0000, 3900.0000,    0.0000, 3900.0000, 0.0000,   0.0000, 1, 3100.0000, 800.0000, 'VISTA.PointOfSale', 'cashier', @anchor2_utc);

UPDATE Pos_TransactionSequences SET NextValue = 3, ModifiedBy = 'qa_fixture', ModifiedAt = @anchor2_utc, RowVersion = RowVersion + 1
WHERE TerminalId = 'POS-01' AND FiscalYear = @anchor_year;

-- 5. Official Receipts + Canonical SHA-256 Integrity Hash Chain (byte-identical to CanonicalReceiptPayloadBuilder.vb)
SET @or1 = CONCAT('OR-', @anchor_year, '-000001');
SET @or2 = CONCAT('OR-', @anchor_year, '-000002');
SET @genesis = REPEAT('0', 64);

SET @payload1 = CONCAT(
    '{"ReceiptNumber":"', @or1,
    '","IssueDate":"', @anchor_iso,
    '","TransactionId":1,"BusinessTIN":"123-456-789-000","TotalAmount":"2500.0000","VatAmount":"267.8600","Items":[{"ProductId":1,"Qty":2,"UnitPrice":"1250.0000","LineTotal":"2500.0000"}]}'
);
SET @hash1 = LOWER(SHA2(CONCAT(@payload1, @genesis), 256));

SET @payload2 = CONCAT(
    '{"ReceiptNumber":"', @or2,
    '","IssueDate":"', @anchor2_iso,
    '","TransactionId":2,"BusinessTIN":"123-456-789-000","TotalAmount":"3900.0000","VatAmount":"0.0000","Items":[{"ProductId":11,"Qty":2,"UnitPrice":"1950.0000","LineTotal":"3900.0000"}]}'
);
SET @hash2 = LOWER(SHA2(CONCAT(@payload2, @hash1), 256));

INSERT INTO Pos_OfficialReceipts (Id, TransactionId, ReceiptNumber, BusinessName, BusinessAddress, BusinessTIN, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) VALUES
(1, 1, @or1, 'Villon Farm Supply', 'Cagayan de Oro City', '123-456-789-000', @anchor_utc,  2500.0000, 267.8600, 1, @hash1, 'cashier', @anchor_utc),
(2, 2, @or2, 'Villon Farm Supply', 'Cagayan de Oro City', '123-456-789-000', @anchor2_utc, 3900.0000,   0.0000, 1, @hash2, 'cashier', @anchor2_utc);

INSERT INTO Pos_ReceiptIntegrity (Id, ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) VALUES
(1, 1, @hash1, @genesis, DATE_ADD(@anchor_utc,  INTERVAL 10 YEAR), @payload1, 'cashier', @anchor_utc),
(2, 2, @hash2, @hash1,   DATE_ADD(@anchor2_utc, INTERVAL 10 YEAR), @payload2, 'cashier', @anchor2_utc);

UPDATE Pos_ReceiptSequence
SET NextValue = 3,
    LastIntegrityHash = @hash2,
    ModifiedBy = 'qa_fixture',
    ModifiedAt = @anchor2_utc,
    RowVersion = RowVersion + 1
WHERE Id = 1;

-- 6. Shrinkage & Operating expenses inside current open period
INSERT INTO Inv_ShrinkageRecords (Id, ProductId, StockBatchId, QuantityLost, UnitCost, TotalValue, Reason, Notes, RecordedDate, AuthorizedBy, CreatedBy, CreatedAt) VALUES
(1, 6, 3, 1, 360.0000, 360.0000, 'Expiry', 'QA Accounting seed shrinkage', @anchor2_utc, 'manager', 'inv_clerk', @anchor2_utc);

INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Description, Amount, SourceApp, SourceReferenceId, CreatedBy, CreatedAt) VALUES
(@anchor2_utc, 'Shrinkage', 'Expired Malathion 57 EC (1 bottle)', 360.0000,  'VISTA.Inventory',  1,    'inv_clerk',  @anchor2_utc),
(@anchor_utc,  'Operating', 'Store Electricity & Utilities',      2500.0000, 'VISTA.Accounting', NULL, 'accountant', @anchor_utc);

-- 7. Balanced General Ledger Entries matching Phase 2/3 GL-backed Accounting views
SET @period_id = (SELECT Id FROM Acc_FinancialPeriods WHERE PeriodType = 'Monthly' AND @anchor_utc >= StartDate AND @anchor_utc < EndDate LIMIT 1);

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-ACC-', @anchor_year, '-0001'), 1, 'VISTA.Accounting', 'OPEN-QA-0001', @period_id, @anchor_utc, 'QA Opening Capital & Initial Stock', 'qa_fixture', @anchor_utc);
SET @jeOpen = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeOpen, '1010',  50000.00, 0.00, 'Opening Cash on Hand'),
(@jeOpen, '1020', 250000.00, 0.00, 'Opening Cash in Bank'),
(@jeOpen, '1200',   1800.00, 0.00, 'Opening Batch #3 Inventory'),
(@jeOpen, '3010', 0.00, 301800.00, 'Opening Owner Capital');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-PUR-', @anchor_year, '-0001'), 2, 'VISTA.Procurement', CONCAT('GR-', @anchor_year, '-0001'), @period_id, @anchor_utc, 'QA Goods Receipt Intake', 'qa_fixture', @anchor_utc);
SET @jePur1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePur1, '1200', 38600.00, 0.00, 'Inventory intake'),
(@jePur1, '1150',  2400.00, 0.00, 'Input VAT'),
(@jePur1, '2010', 0.00, 41000.00, 'Accounts Payable');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-PUR-', @anchor_year, '-0002'), 2, 'VISTA.Procurement', 'AP-PAY-1', @period_id, @anchor2_utc, 'QA Partial AP Settlement', 'qa_fixture', @anchor2_utc);
SET @jePur2 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePur2, '2010', 10000.00, 0.00, 'AP payment'),
(@jePur2, '1020', 0.00, 10000.00, 'Bank transfer QA-BANK-0001');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-INV-', @anchor_year, '-0001'), 2, 'VISTA.Inventory', 'SHR-1', @period_id, @anchor2_utc, 'QA Expiry Shrinkage Write-Off', 'qa_fixture', @anchor2_utc);
SET @jeInv1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeInv1, '5020', 360.00, 0.00, 'Shrinkage expense'),
(@jeInv1, '1200', 0.00, 360.00, 'Batch #3 write-off');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-POS-', @anchor_year, '-0001'), 2, 'VISTA.PointOfSale', CONCAT('TXN-POS-01-', @anchor_year, '-000001'), @period_id, @anchor_utc, 'QA POS Sale #1', 'cashier', @anchor_utc);
SET @jePos1 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePos1, '1010', 2500.00, 0.00, 'Cash tender'),
(@jePos1, '4010', 0.00, 2232.14, 'Sales revenue'),
(@jePos1, '2110', 0.00,  267.86, 'Output VAT'),
(@jePos1, '5010', 2000.00, 0.00, 'COGS'),
(@jePos1, '1200', 0.00, 2000.00, 'Inventory deduction');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-POS-', @anchor_year, '-0002'), 2, 'VISTA.PointOfSale', CONCAT('TXN-POS-01-', @anchor_year, '-000002'), @period_id, @anchor2_utc, 'QA POS Sale #2', 'cashier', @anchor2_utc);
SET @jePos2 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jePos2, '1010', 3900.00, 0.00, 'Cash tender'),
(@jePos2, '4010', 0.00, 3900.00, 'Sales revenue'),
(@jePos2, '5010', 3100.00, 0.00, 'COGS'),
(@jePos2, '1200', 0.00, 3100.00, 'Inventory deduction');

INSERT INTO Acc_JournalEntries (JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt)
VALUES (CONCAT('JE-ACC-', @anchor_year, '-0002'), 2, 'VISTA.Accounting', 'OPEX-QA-0001', @period_id, @anchor_utc, 'QA Operating Expense', 'accountant', @anchor_utc);
SET @jeAcc2 = LAST_INSERT_ID();
INSERT INTO Acc_JournalEntryLines (JournalEntryId, AccountCode, Debit, Credit, LineMemo) VALUES
(@jeAcc2, '6010', 2500.00, 0.00, 'Store Electricity & Utilities'),
(@jeAcc2, '1020', 0.00, 2500.00, 'Bank payment');

UPDATE Acc_JournalSequences SET NextValue = 3 WHERE SourceApp = 'VISTA.Accounting'  AND FiscalYear = @anchor_year;
UPDATE Acc_JournalSequences SET NextValue = 3 WHERE SourceApp = 'VISTA.Procurement' AND FiscalYear = @anchor_year;
UPDATE Acc_JournalSequences SET NextValue = 2 WHERE SourceApp = 'VISTA.Inventory'   AND FiscalYear = @anchor_year;
UPDATE Acc_JournalSequences SET NextValue = 3 WHERE SourceApp = 'VISTA.PointOfSale' AND FiscalYear = @anchor_year;
