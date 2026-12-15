-- 08_procurement_closed_loop.sql — Wave 1 Closed-Loop Procurement:
--   Pur_RestockRequests, Supplier TIN/PaymentTerms, PO Cancellation,
--   Receiving Supplier Invoice/DR #, AP CreditApplied, Pur_VendorReturns & Lines,
--   3 immutability triggers, and least-privilege grants.
-- Token placeholders (__VISTA_PUR_USER__, __VISTA_INV_USER__, __VISTA_POS_USER__, __VISTA_ACC_USER__)
-- are replaced in-memory by scripts/provision_db.ps1.

DELIMITER $$

BEGIN NOT ATOMIC
    IF '__VISTA_PUR_USER__' IN ('', CONCAT('__VISTA_', 'PUR_USER__'))
       OR '__VISTA_INV_USER__' IN ('', CONCAT('__VISTA_', 'INV_USER__'))
       OR '__VISTA_POS_USER__' IN ('', CONCAT('__VISTA_', 'POS_USER__'))
       OR '__VISTA_ACC_USER__' IN ('', CONCAT('__VISTA_', 'ACC_USER__')) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Unreplaced __VISTA_*_USER__ token in 08_procurement_closed_loop.sql. Run scripts/provision_db.ps1.';
    END IF;
END$$

DELIMITER ;

-- ============================================================================
-- 1. Pur_RestockRequests Table
-- ============================================================================

CREATE TABLE IF NOT EXISTS Pur_RestockRequests (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    RequestedQuantity INT NOT NULL,
    CurrentStockSnapshot INT NOT NULL,
    AvgDailySalesSnapshot DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    EstimatedDaysToStockout DECIMAL(18,2) NULL,
    Urgency VARCHAR(16) NOT NULL,
    Reason VARCHAR(500) NOT NULL,
    Status VARCHAR(32) NOT NULL DEFAULT 'Open',
    ConvertedToPOId INT NULL,
    RequestedBy VARCHAR(64) NOT NULL,
    RequestedAt DATETIME(6) NOT NULL,
    ReviewedBy VARCHAR(64) NULL,
    ReviewedAt DATETIME(6) NULL,
    ReviewNotes VARCHAR(500) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    CONSTRAINT CHK_Pur_RestockRequests_Qty CHECK (RequestedQuantity > 0),
    KEY IX_Pur_RestockRequests_Status_RequestedAt (Status, RequestedAt DESC),
    KEY IX_Pur_RestockRequests_ProductId_Status (ProductId, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================================================
-- 2. Idempotent Additive Columns
-- ============================================================================

ALTER TABLE Pur_Vendors
    ADD COLUMN IF NOT EXISTS TaxIdNumber VARCHAR(32) NULL,
    ADD COLUMN IF NOT EXISTS PaymentTermsDays INT NOT NULL DEFAULT 30;

ALTER TABLE Pur_PurchaseOrders
    ADD COLUMN IF NOT EXISTS CancelledBy VARCHAR(64) NULL,
    ADD COLUMN IF NOT EXISTS CancelledAt DATETIME(6) NULL,
    ADD COLUMN IF NOT EXISTS CancellationReason VARCHAR(500) NULL;

ALTER TABLE Pur_GoodsReceipts
    ADD COLUMN IF NOT EXISTS SupplierInvoiceNumber VARCHAR(128) NULL,
    ADD COLUMN IF NOT EXISTS SupplierDeliveryReceiptNumber VARCHAR(128) NULL;

ALTER TABLE Pur_AccountsPayable
    ADD COLUMN IF NOT EXISTS CreditApplied DECIMAL(18,4) NOT NULL DEFAULT 0.0000;

-- ============================================================================
-- 3. Pur_VendorReturns & Pur_VendorReturnLines Tables
-- ============================================================================

CREATE TABLE IF NOT EXISTS Pur_VendorReturns (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ReturnNumber VARCHAR(128) NOT NULL,
    GoodsReceiptId INT NOT NULL,
    PurchaseOrderId INT NOT NULL,
    VendorId INT NOT NULL,
    ReturnDate DATETIME(6) NOT NULL,
    Reason VARCHAR(64) NOT NULL,
    Notes TEXT NULL,
    SettlementMode VARCHAR(32) NOT NULL,
    SupplierCreditMemoRef VARCHAR(128) NULL,
    TotalGrossAmount DECIMAL(18,4) NOT NULL,
    TotalExVatAmount DECIMAL(18,4) NOT NULL,
    TotalVatAmount DECIMAL(18,4) NOT NULL,
    AuthorizedBy VARCHAR(64) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Pur_VendorReturns_ReturnNumber (ReturnNumber),
    KEY IX_Pur_VendorReturns_GoodsReceiptId (GoodsReceiptId),
    KEY IX_Pur_VendorReturns_VendorId_ReturnDate (VendorId, ReturnDate),
    CONSTRAINT FK_Pur_VendorReturns_GoodsReceiptId FOREIGN KEY (GoodsReceiptId) REFERENCES Pur_GoodsReceipts(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturns_PurchaseOrderId FOREIGN KEY (PurchaseOrderId) REFERENCES Pur_PurchaseOrders(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturns_VendorId FOREIGN KEY (VendorId) REFERENCES Pur_Vendors(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_VendorReturnLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    VendorReturnId INT NOT NULL,
    GoodsReceiptLineId INT NOT NULL,
    StockBatchId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    QuantityReturned INT NOT NULL,
    GrossUnitCost DECIMAL(18,4) NOT NULL,
    ExVatUnitCost DECIMAL(18,4) NOT NULL,
    VatClassification INT NOT NULL DEFAULT 0,
    GrossLineTotal DECIMAL(18,4) NOT NULL,
    VatableSalesReversal DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatAmountReversal DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    GlInventoryCostReversal DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    CONSTRAINT CHK_Pur_VendorReturnLines_Qty CHECK (QuantityReturned > 0),
    KEY IX_Pur_VendorReturnLines_VendorReturnId (VendorReturnId),
    KEY IX_Pur_VendorReturnLines_GoodsReceiptLineId (GoodsReceiptLineId),
    CONSTRAINT FK_Pur_VendorReturnLines_VendorReturnId FOREIGN KEY (VendorReturnId) REFERENCES Pur_VendorReturns(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturnLines_GoodsReceiptLineId FOREIGN KEY (GoodsReceiptLineId) REFERENCES Pur_GoodsReceiptLines(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_VendorReturnLines_StockBatchId FOREIGN KEY (StockBatchId) REFERENCES Inv_StockBatches(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- === TRIGGERS START ===
DELIMITER $$

DROP TRIGGER IF EXISTS trg_Pur_VendorReturns_NoDelete$$
CREATE TRIGGER trg_Pur_VendorReturns_NoDelete
BEFORE DELETE ON Pur_VendorReturns
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Pur_VendorReturns is immutable; DELETE is prohibited.';
END$$

DROP TRIGGER IF EXISTS trg_Pur_VendorReturnLines_NoUpdate$$
CREATE TRIGGER trg_Pur_VendorReturnLines_NoUpdate
BEFORE UPDATE ON Pur_VendorReturnLines
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Pur_VendorReturnLines is append-only; UPDATE is prohibited.';
END$$

DROP TRIGGER IF EXISTS trg_Pur_VendorReturnLines_NoDelete$$
CREATE TRIGGER trg_Pur_VendorReturnLines_NoDelete
BEFORE DELETE ON Pur_VendorReturnLines
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Pur_VendorReturnLines is append-only; DELETE is prohibited.';
END$$

DELIMITER ;
-- === TRIGGERS END ===

-- === GRANTS START ===
GRANT SELECT, INSERT, UPDATE ON Pur_VendorReturns TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Pur_VendorReturnLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, UPDATE ON Pur_RestockRequests TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, UPDATE ON Inv_StockAlertConfigs TO '__VISTA_PUR_USER__'@'%';
GRANT UPDATE ON Inv_StockBatches TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactionLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Pos_SalesReturns TO '__VISTA_PUR_USER__'@'%';

GRANT SELECT, INSERT, UPDATE ON Pur_RestockRequests TO '__VISTA_INV_USER__'@'%';

GRANT SELECT ON Pur_RestockRequests TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_VendorReturns TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_VendorReturnLines TO '__VISTA_ACC_USER__'@'%';
-- === GRANTS END ===

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('08_procurement_closed_loop.sql', UTC_TIMESTAMP(6));
FLUSH PRIVILEGES;
