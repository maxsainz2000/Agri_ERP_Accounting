-- VISTA QA Fixture: pos_ready_vat
-- Standalone fixture for VISTA.PointOfSale in 12% VAT-Registered (2550M/2550Q) mode

DELIMITER $$
BEGIN NOT ATOMIC
    IF DATABASE() <> 'vista_test' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'QA fixture refused: target database must be vista_test.';
    END IF;
END$$
DELIMITER ;

SET @now_utc = UTC_TIMESTAMP(6);

-- 1. 12% VAT-Registered configuration with valid BIR TIN
UPDATE Pos_VatConfiguration
SET IsVatRegistered = 1,
    VatRate = 0.1200,
    NonVatPercentageTaxRate = 0.0300,
    BusinessTIN = '123-456-789-000',
    BusinessName = 'Villon Farm Supply',
    BusinessAddress = 'Cagayan de Oro City',
    ModifiedBy = 'qa_fixture',
    ModifiedAt = @now_utc,
    RowVersion = RowVersion + 1
WHERE Id = 1;

-- 2. Sellable mixed Vatable (FERT-001, PEST-001) + VAT-Exempt (SEED-001, FEED-001) FIFO batches
INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt) VALUES
(1,  20, 20, 1000.0000, 20000.00, 20000.00, DATE_SUB(@now_utc, INTERVAL 15 DAY), NULL,                                 NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(1,  25, 25, 1050.0000, 26250.00, 26250.00, DATE_SUB(@now_utc, INTERVAL 5 DAY),  NULL,                                 NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,  30, 30, 380.0000,  11400.00, 11400.00, DATE_SUB(@now_utc, INTERVAL 10 DAY), DATE_ADD(@now_utc, INTERVAL 180 DAY), NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(11, 25, 25, 1500.0000, 37500.00, 37500.00, DATE_SUB(@now_utc, INTERVAL 10 DAY), DATE_ADD(@now_utc, INTERVAL 180 DAY), NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(16, 30, 30, 1080.0000, 32400.00, 32400.00, DATE_SUB(@now_utc, INTERVAL 10 DAY), DATE_ADD(@now_utc, INTERVAL 180 DAY), NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc);

INSERT INTO Inv_StockMovements (ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) VALUES
(1,  'Receipt', 20, DATE_SUB(@now_utc, INTERVAL 15 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(1,  'Receipt', 25, DATE_SUB(@now_utc, INTERVAL 5 DAY),  'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,  'Receipt', 30, DATE_SUB(@now_utc, INTERVAL 10 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(11, 'Receipt', 25, DATE_SUB(@now_utc, INTERVAL 10 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(16, 'Receipt', 30, DATE_SUB(@now_utc, INTERVAL 10 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc);

-- 3. Active & Blocked utang accounts (Id=1 active, Id=2 blocked with open balance)
UPDATE Pos_CreditAccounts
SET CurrentBalance = 0.0000,
    TotalCreditExtended = 0.0000,
    TotalPaymentsReceived = 0.0000,
    IsBlocked = 0,
    ModifiedBy = 'qa_fixture',
    ModifiedAt = @now_utc,
    RowVersion = RowVersion + 1
WHERE Id = 1;

UPDATE Pos_CreditAccounts
SET CurrentBalance = 1250.0000,
    TotalCreditExtended = 1250.0000,
    TotalPaymentsReceived = 0.0000,
    IsBlocked = 1,
    LastTransactionDate = DATE_SUB(@now_utc, INTERVAL 10 DAY),
    Notes = 'QA fixture blocked customer with open balance',
    ModifiedBy = 'qa_fixture',
    ModifiedAt = @now_utc,
    RowVersion = RowVersion + 1
WHERE Id = 2;

-- 4. Pre-opened cashier shift on terminal POS-01 for seeded cashier (UserId = 6)
INSERT INTO Pos_CashierShifts (TerminalId, CashierUserId, Status, OpeningFloat, OpenedAtUtc, Notes, RowVersion)
VALUES ('POS-01', 6, 1, 2000.00, @now_utc, 'QA fixture pre-opened shift for POS-01', 1);
