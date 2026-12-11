-- VISTA QA Fixture: inv_ready
-- Standalone fixture for VISTA.Inventory (FIFO, expiry alerts, shrinkage write-offs, low-stock)

DELIMITER $$
BEGIN NOT ATOMIC
    IF DATABASE() <> 'vista_test' THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'QA fixture refused: target database must be vista_test.';
    END IF;
END$$
DELIMITER ;

SET @now_utc = UTC_TIMESTAMP(6);

-- 1. Active vendor-product links
INSERT IGNORE INTO Pur_VendorProducts (VendorId, ProductId, ProductName, LastUnitCost, Notes, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, 1,  'Complete Fertilizer 14-14-14', 1050.0000, 'QA fixture link', 0, 'qa_fixture', @now_utc),
(1, 6,  'Malathion 57 EC',              380.0000,  'QA fixture link', 0, 'qa_fixture', @now_utc),
(1, 7,  'Cypermethrin 10 EC',           410.0000,  'QA fixture link', 0, 'qa_fixture', @now_utc),
(2, 11, 'Hybrid Rice RC222',            1500.0000, 'QA fixture link', 0, 'qa_fixture', @now_utc);

-- 2. FIFO, unexpired, near-expiry, expired, and low-stock batches
INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt) VALUES
(1,  15, 15, 1000.0000, 15000.00, 15000.00, DATE_SUB(@now_utc, INTERVAL 20 DAY), NULL,                                 NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(1,  20, 20, 1050.0000, 21000.00, 21000.00, DATE_SUB(@now_utc, INTERVAL 5 DAY),  NULL,                                 NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,  12, 12, 380.0000,   4560.00,  4560.00, DATE_SUB(@now_utc, INTERVAL 30 DAY), DATE_ADD(@now_utc, INTERVAL 180 DAY), NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,   6,  6, 370.0000,   2220.00,  2220.00, DATE_SUB(@now_utc, INTERVAL 60 DAY), DATE_ADD(@now_utc, INTERVAL 10 DAY),  NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,   4,  4, 360.0000,   1440.00,  1440.00, DATE_SUB(@now_utc, INTERVAL 90 DAY), DATE_SUB(@now_utc, INTERVAL 5 DAY),   NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc),
(11,  3,  3, 1500.0000,  4500.00,  4500.00, DATE_SUB(@now_utc, INTERVAL 10 DAY), DATE_ADD(@now_utc, INTERVAL 90 DAY),  NULL, 'VISTA.Procurement', 'qa_fixture', @now_utc);

-- 3. Matching positive Receipt movements so movement ledger equals batch remaining
INSERT INTO Inv_StockMovements (ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) VALUES
(1,  'Receipt', 15, DATE_SUB(@now_utc, INTERVAL 20 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(1,  'Receipt', 20, DATE_SUB(@now_utc, INTERVAL 5 DAY),  'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,  'Receipt', 12, DATE_SUB(@now_utc, INTERVAL 30 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,  'Receipt',  6, DATE_SUB(@now_utc, INTERVAL 60 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(6,  'Receipt',  4, DATE_SUB(@now_utc, INTERVAL 90 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc),
(11, 'Receipt',  3, DATE_SUB(@now_utc, INTERVAL 10 DAY), 'VISTA.Procurement', 'qa_fixture', @now_utc);
