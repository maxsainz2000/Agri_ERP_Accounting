-- VISTA Centralized MariaDB Schema (vista_central / vista_test)
-- 40 tables: 18 mutable (RowVersion BIGINT UNSIGNED) + 22 append-only/system
-- 26 ON DELETE RESTRICT foreign keys (25 intra-prefix + 1 cross-prefix)
-- Zero USE <db>; directives, zero stored routines, zero events.

-- ============================================================================
-- 1. Purchasing Tables (Pur_*, 11 tables)
-- ============================================================================

CREATE TABLE IF NOT EXISTS Pur_Vendors (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    ActiveName VARCHAR(255) GENERATED ALWAYS AS (IF(IsDeleted = 0, Name, NULL)) VIRTUAL,
    ContactPerson VARCHAR(255) NOT NULL,
    Phone VARCHAR(64) NOT NULL,
    Email VARCHAR(255) NULL,
    Address VARCHAR(512) NOT NULL,
    DefaultLeadTimeDays INT NOT NULL,
    Notes TEXT NULL,
    IsDeleted TINYINT(1) NOT NULL DEFAULT 0,
    DeletedBy VARCHAR(64) NULL,
    DeletedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Pur_Vendors_ActiveName (ActiveName),
    KEY IX_Pur_Vendors_Name (Name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_PurchaseOrders (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    OrderNumber VARCHAR(128) NOT NULL,
    VendorId INT NOT NULL,
    Status INT NOT NULL,
    OrderDate DATETIME(6) NOT NULL,
    ExpectedDeliveryDate DATETIME(6) NULL,
    TotalAmount DECIMAL(18,4) NOT NULL,
    Notes TEXT NULL,
    IsDeleted TINYINT(1) NOT NULL DEFAULT 0,
    DeletedBy VARCHAR(64) NULL,
    DeletedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Pur_PurchaseOrders_OrderNumber (OrderNumber),
    KEY IX_Pur_PurchaseOrders_VendorId (VendorId),
    CONSTRAINT FK_Pur_PurchaseOrders_VendorId FOREIGN KEY (VendorId) REFERENCES Pur_Vendors(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_PurchaseOrderLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    PurchaseOrderId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    QuantityOrdered INT NOT NULL,
    UnitCost DECIMAL(18,4) NOT NULL,
    LineTotal DECIMAL(18,4) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    KEY IX_Pur_PurchaseOrderLines_PurchaseOrderId (PurchaseOrderId),
    CONSTRAINT FK_Pur_PurchaseOrderLines_PurchaseOrderId FOREIGN KEY (PurchaseOrderId) REFERENCES Pur_PurchaseOrders(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_GoodsReceipts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    PurchaseOrderId INT NOT NULL,
    ReceiptNumber VARCHAR(128) NOT NULL,
    ReceivedDate DATETIME(6) NOT NULL,
    ReceivedBy VARCHAR(64) NULL,
    Notes TEXT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    UNIQUE KEY IX_Pur_GoodsReceipts_ReceiptNumber (ReceiptNumber),
    KEY IX_Pur_GoodsReceipts_PurchaseOrderId (PurchaseOrderId),
    KEY IX_Pur_GoodsReceipts_ReceivedDate (ReceivedDate),
    CONSTRAINT FK_Pur_GoodsReceipts_PurchaseOrderId FOREIGN KEY (PurchaseOrderId) REFERENCES Pur_PurchaseOrders(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_GoodsReceiptLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    GoodsReceiptId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    QuantityOrdered INT NOT NULL,
    QuantityReceived INT NOT NULL,
    UnitCost DECIMAL(18,4) NOT NULL,
    ExpiryDate DATETIME(6) NULL,
    HasDiscrepancy TINYINT(1) NOT NULL DEFAULT 0,
    DiscrepancyNotes TEXT NULL,
    VatClassification INT NOT NULL DEFAULT 0,
    VatableSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Pur_GoodsReceiptLines_GoodsReceiptId (GoodsReceiptId),
    CONSTRAINT FK_Pur_GoodsReceiptLines_GoodsReceiptId FOREIGN KEY (GoodsReceiptId) REFERENCES Pur_GoodsReceipts(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_AccountsPayable (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    PurchaseOrderId INT NOT NULL,
    VendorId INT NOT NULL,
    InvoiceNumber VARCHAR(128) NULL,
    InvoiceDate DATETIME(6) NOT NULL,
    DueDate DATETIME(6) NOT NULL,
    TotalAmount DECIMAL(18,4) NOT NULL,
    AmountPaid DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    Balance DECIMAL(18,4) NOT NULL,
    IsPaid TINYINT(1) NOT NULL DEFAULT 0,
    Notes TEXT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Pur_AccountsPayable_PurchaseOrderId (PurchaseOrderId),
    KEY IX_Pur_AccountsPayable_VendorId_IsPaid (VendorId, IsPaid),
    CONSTRAINT FK_Pur_AccountsPayable_PurchaseOrderId FOREIGN KEY (PurchaseOrderId) REFERENCES Pur_PurchaseOrders(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pur_AccountsPayable_VendorId FOREIGN KEY (VendorId) REFERENCES Pur_Vendors(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_VendorProducts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    VendorId INT NOT NULL,
    ProductId INT NOT NULL,
    ActiveVendorId INT GENERATED ALWAYS AS (IF(IsDeleted = 0, VendorId, NULL)) VIRTUAL,
    ActiveProductId INT GENERATED ALWAYS AS (IF(IsDeleted = 0, ProductId, NULL)) VIRTUAL,
    ProductName VARCHAR(255) NOT NULL,
    LastUnitCost DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    Notes TEXT NULL,
    IsDeleted TINYINT(1) NOT NULL DEFAULT 0,
    DeletedBy VARCHAR(64) NULL,
    DeletedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Pur_VendorProducts_Active_Vendor_Product (ActiveVendorId, ActiveProductId),
    KEY IX_Pur_VendorProducts_VendorId (VendorId),
    CONSTRAINT FK_Pur_VendorProducts_VendorId FOREIGN KEY (VendorId) REFERENCES Pur_Vendors(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_ReorderConfigs (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    PreferredVendorId INT NULL,
    MinimumThreshold INT NOT NULL,
    SafetyStock INT NOT NULL,
    DefaultOrderQuantity INT NOT NULL,
    LeadTimeDays INT NOT NULL,
    IsSeasonalItem TINYINT(1) NOT NULL DEFAULT 0,
    SeasonalMultiplier DECIMAL(18,4) NOT NULL DEFAULT 1.0000,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Pur_ReorderConfigs_ProductId (ProductId),
    KEY IX_Pur_ReorderConfigs_IsActive (IsActive),
    KEY IX_Pur_ReorderConfigs_PreferredVendorId (PreferredVendorId),
    CONSTRAINT FK_Pur_ReorderConfigs_PreferredVendorId FOREIGN KEY (PreferredVendorId) REFERENCES Pur_Vendors(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_ReorderSuggestions (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    CurrentStock INT NOT NULL,
    ReorderPoint INT NOT NULL,
    SuggestedQuantity INT NOT NULL,
    PreferredVendorId INT NULL,
    PreferredVendorName VARCHAR(255) NULL,
    EstimatedLeadTimeDays INT NOT NULL,
    IsSeasonalAdjusted TINYINT(1) NOT NULL DEFAULT 0,
    Status VARCHAR(64) NOT NULL,
    ConvertedToPOId INT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    KEY IX_Pur_ReorderSuggestions_Status (Status),
    KEY IX_Pur_ReorderSuggestions_ProductId_Status (ProductId, Status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_PriceChangeAlerts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    VendorId INT NOT NULL,
    VendorName VARCHAR(255) NOT NULL,
    PreviousUnitCost DECIMAL(18,4) NOT NULL,
    NewUnitCost DECIMAL(18,4) NOT NULL,
    ChangePercent DECIMAL(18,4) NOT NULL,
    ChangeDirection VARCHAR(32) NOT NULL,
    GoodsReceiptId INT NOT NULL,
    IsAcknowledged TINYINT(1) NOT NULL DEFAULT 0,
    AcknowledgedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    KEY IX_Pur_PriceChangeAlerts_ProductId (ProductId),
    KEY IX_Pur_PriceChangeAlerts_IsAcknowledged (IsAcknowledged)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_OrderSequences (
    SeqKey VARCHAR(16) PRIMARY KEY,
    NextValue INT NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================================================
-- 2. Inventory Tables (Inv_*, 9 tables)
-- ============================================================================

CREATE TABLE IF NOT EXISTS Inv_ProductCategories (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    ActiveName VARCHAR(255) GENERATED ALWAYS AS (IF(IsDeleted = 0, Name, NULL)) VIRTUAL,
    Description TEXT NULL,
    IsDeleted TINYINT(1) NOT NULL DEFAULT 0,
    DeletedBy VARCHAR(64) NULL,
    DeletedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Inv_ProductCategories_ActiveName (ActiveName),
    KEY IX_Inv_ProductCategories_Name (Name)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_Products (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    Sku VARCHAR(128) NOT NULL,
    ActiveSku VARCHAR(128) GENERATED ALWAYS AS (IF(IsDeleted = 0, Sku, NULL)) VIRTUAL,
    CategoryId INT NOT NULL,
    Description TEXT NULL,
    RetailPrice DECIMAL(18,4) NOT NULL,
    DefaultVatTreatment INT NOT NULL DEFAULT 0,
    Unit VARCHAR(64) NULL,
    HasExpiry TINYINT(1) NOT NULL DEFAULT 0,
    MinimumThreshold INT NOT NULL,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    IsDeleted TINYINT(1) NOT NULL DEFAULT 0,
    DeletedBy VARCHAR(64) NULL,
    DeletedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Inv_Products_ActiveSku (ActiveSku),
    KEY IX_Inv_Products_Sku (Sku),
    KEY IX_Inv_Products_Name (Name),
    KEY IX_Inv_Products_CategoryId (CategoryId),
    CONSTRAINT FK_Inv_Products_CategoryId FOREIGN KEY (CategoryId) REFERENCES Inv_ProductCategories(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_ProductPriceHistory (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    OldPrice DECIMAL(18,4) NOT NULL,
    NewPrice DECIMAL(18,4) NOT NULL,
    ChangedAt DATETIME(6) NOT NULL,
    ChangedBy VARCHAR(64) NOT NULL,
    AuthorizedBy VARCHAR(64) NULL,
    Reason TEXT NULL,
    KEY IX_Inv_ProductPriceHistory_ProductId_ChangedAt (ProductId, ChangedAt),
    CONSTRAINT FK_Inv_ProductPriceHistory_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_StockAlertConfigs (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    MinimumThreshold INT NOT NULL,
    ExpiryAlertDays INT NOT NULL,
    IsAlertEnabled TINYINT(1) NOT NULL DEFAULT 1,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Inv_StockAlertConfigs_ProductId (ProductId),
    CONSTRAINT FK_Inv_StockAlertConfigs_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_StockBatches (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    QuantityReceived INT NOT NULL,
    QuantityRemaining INT NOT NULL,
    UnitCost DECIMAL(18,4) NOT NULL,
    ReceiptDate DATETIME(6) NOT NULL,
    ExpiryDate DATETIME(6) NULL,
    SourcePurchaseOrderId INT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    CONSTRAINT CHK_Inv_StockBatches_QtyNonNegative CHECK (QuantityRemaining >= 0),
    KEY IX_Inv_StockBatches_ProductId_ReceiptDate (ProductId, ReceiptDate, Id),
    KEY IX_Inv_StockBatches_Product_Rem_Exp_Cost (ProductId, QuantityRemaining, ExpiryDate, UnitCost),
    CONSTRAINT FK_Inv_StockBatches_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_StockMovements (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    MovementType VARCHAR(64) NOT NULL,
    Quantity INT NOT NULL,
    OccurredAt DATETIME(6) NOT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Inv_StockMovements_ProductId_OccurredAt (ProductId, OccurredAt),
    CONSTRAINT FK_Inv_StockMovements_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_SaleCogs (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TransactionId INT NOT NULL,
    ProductId INT NOT NULL,
    BatchId INT NOT NULL,
    QuantityDeducted INT NOT NULL,
    UnitCost DECIMAL(18,4) NOT NULL,
    Cogs DECIMAL(18,4) NOT NULL,
    DeductedAt DATETIME(6) NOT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    KEY IX_Inv_SaleCogs_Tx_Product (TransactionId, ProductId),
    KEY IX_Inv_SaleCogs_Batch (BatchId),
    CONSTRAINT FK_Inv_SaleCogs_BatchId FOREIGN KEY (BatchId) REFERENCES Inv_StockBatches(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_ShrinkageRecords (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    StockBatchId INT NULL,
    QuantityLost INT NOT NULL,
    UnitCost DECIMAL(18,4) NOT NULL,
    TotalValue DECIMAL(18,4) NOT NULL,
    Reason VARCHAR(255) NOT NULL,
    Notes TEXT NULL,
    RecordedDate DATETIME(6) NOT NULL,
    AuthorizedBy VARCHAR(64) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Inv_ShrinkageRecords_RecordedDate (RecordedDate),
    KEY IX_Inv_ShrinkageRecords_ProductId (ProductId),
    KEY IX_Inv_ShrinkageRecords_StockBatchId (StockBatchId),
    CONSTRAINT FK_Inv_ShrinkageRecords_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Inv_ShrinkageRecords_BatchId FOREIGN KEY (StockBatchId) REFERENCES Inv_StockBatches(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Inv_StockAuditRecords (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ProductId INT NOT NULL,
    ExpectedQuantity INT NOT NULL,
    PhysicalCount INT NOT NULL,
    Variance INT NOT NULL,
    Reason VARCHAR(255) NOT NULL,
    Notes TEXT NULL,
    PerformedBy VARCHAR(64) NOT NULL,
    AuditedAt DATETIME(6) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Inv_StockAuditRecords_ProductId (ProductId),
    KEY IX_Inv_StockAuditRecords_AuditedAt (AuditedAt),
    CONSTRAINT FK_Inv_StockAuditRecords_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================================================
-- 3. Point of Sale Tables (Pos_*, 10 tables)
-- ============================================================================

CREATE TABLE IF NOT EXISTS Pos_CreditAccounts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    CustomerName VARCHAR(255) NOT NULL,
    Phone VARCHAR(64) NULL,
    Address VARCHAR(512) NULL,
    CurrentBalance DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    TotalCreditExtended DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    TotalPaymentsReceived DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    IsBlocked TINYINT(1) NOT NULL DEFAULT 0,
    LastTransactionDate DATETIME(6) NULL,
    Notes TEXT NULL,
    IsDeleted TINYINT(1) NOT NULL DEFAULT 0,
    DeletedBy VARCHAR(64) NULL,
    DeletedAt DATETIME(6) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    CONSTRAINT CHK_Pos_CreditAccounts_BalanceNonNegative CHECK (CurrentBalance >= 0),
    KEY IX_Pos_CreditAccounts_IsBlocked (IsBlocked)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_CreditPayments (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    CreditAccountId INT NOT NULL,
    PaymentAmount DECIMAL(18,4) NOT NULL,
    PaymentDate DATETIME(6) NOT NULL,
    PaymentMethod INT NOT NULL,
    Notes TEXT NULL,
    ReceivedBy VARCHAR(64) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Pos_CreditPayments_CreditAccountId (CreditAccountId),
    CONSTRAINT FK_Pos_CreditPayments_CreditAccountId FOREIGN KEY (CreditAccountId) REFERENCES Pos_CreditAccounts(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_VatConfiguration (
    Id INT PRIMARY KEY,
    IsVatRegistered TINYINT(1) NOT NULL DEFAULT 0,
    VatRate DECIMAL(18,4) NOT NULL DEFAULT 0.1200,
    NonVatPercentageTaxRate DECIMAL(18,4) NOT NULL DEFAULT 0.0300,
    EffectiveFrom DATETIME(6) NOT NULL,
    BusinessTIN VARCHAR(64) NULL,
    BusinessName VARCHAR(255) NULL,
    BusinessAddress VARCHAR(512) NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    CONSTRAINT CHK_Pos_VatConfiguration_Singleton CHECK (Id = 1)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_ReceiptSequence (
    Id INT PRIMARY KEY,
    FiscalYear INT NOT NULL,
    NextValue INT NOT NULL,
    LastIntegrityHash CHAR(64) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    CONSTRAINT CHK_Pos_ReceiptSequence_Singleton CHECK (Id = 1)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_TransactionSequences (
    TerminalId VARCHAR(64) NOT NULL,
    FiscalYear INT NOT NULL,
    NextValue INT NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    PRIMARY KEY (TerminalId, FiscalYear)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_SalesTransactions (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TransactionNumber VARCHAR(128) NOT NULL,
    TerminalId VARCHAR(64) NOT NULL,
    TransactionDate DATETIME(6) NOT NULL,
    CustomerName VARCHAR(255) NULL,
    PaymentMethod INT NOT NULL,
    SubTotal DECIMAL(18,4) NOT NULL,
    DiscountAmount DECIMAL(18,4) NOT NULL,
    VatAmount DECIMAL(18,4) NOT NULL,
    TotalAmount DECIMAL(18,4) NOT NULL,
    AmountTendered DECIMAL(18,4) NOT NULL,
    ChangeAmount DECIMAL(18,4) NOT NULL,
    VatableSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatExemptSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    ZeroRatedSales DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatRateSnapshot DECIMAL(18,4) NOT NULL DEFAULT 0.1200,
    IsVatRegisteredSnapshot TINYINT(1) NOT NULL DEFAULT 0,
    IsVoided TINYINT(1) NOT NULL DEFAULT 0,
    VoidReason TEXT NULL,
    CreditAccountId INT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Pos_SalesTransactions_TransactionNumber (TransactionNumber),
    KEY IX_Pos_SalesTransactions_TransactionDate (TransactionDate),
    KEY IX_Pos_SalesTransactions_CreditAccountId (CreditAccountId),
    CONSTRAINT FK_Pos_SalesTransactions_CreditAccountId FOREIGN KEY (CreditAccountId) REFERENCES Pos_CreditAccounts(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_SalesTransactionLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TransactionId INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,4) NOT NULL,
    DiscountAmount DECIMAL(18,4) NOT NULL,
    LineTotal DECIMAL(18,4) NOT NULL,
    Treatment INT NOT NULL DEFAULT 0,
    VatableAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatExemptAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    ZeroRatedAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    OutputVat DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Pos_SalesTransactionLines_TransactionId (TransactionId),
    CONSTRAINT FK_Pos_SalesTransactionLines_TransactionId FOREIGN KEY (TransactionId) REFERENCES Pos_SalesTransactions(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_SalesReturns (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    OriginalTransactionId INT NOT NULL,
    ReturnDate DATETIME(6) NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    QuantityReturned INT NOT NULL,
    UnitPrice DECIMAL(18,4) NOT NULL,
    RefundAmount DECIMAL(18,4) NOT NULL,
    Reason VARCHAR(255) NOT NULL,
    IsRestocked TINYINT(1) NOT NULL DEFAULT 0,
    AuthorizedBy VARCHAR(64) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Pos_SalesReturns_OriginalTransactionId (OriginalTransactionId),
    KEY IX_Pos_SalesReturns_ReturnDate (ReturnDate),
    CONSTRAINT FK_Pos_SalesReturns_OriginalTransactionId FOREIGN KEY (OriginalTransactionId) REFERENCES Pos_SalesTransactions(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_OfficialReceipts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TransactionId INT NOT NULL,
    ReceiptNumber VARCHAR(128) NOT NULL,
    BusinessName VARCHAR(255) NOT NULL,
    BusinessAddress VARCHAR(512) NULL,
    BusinessTIN VARCHAR(64) NULL,
    IssueDate DATETIME(6) NOT NULL,
    TotalAmount DECIMAL(18,4) NOT NULL,
    VatAmount DECIMAL(18,4) NOT NULL,
    IsVatRegistered TINYINT(1) NOT NULL DEFAULT 0,
    IntegrityHash CHAR(64) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    UNIQUE KEY IX_Pos_OfficialReceipts_TransactionId (TransactionId),
    UNIQUE KEY IX_Pos_OfficialReceipts_ReceiptNumber (ReceiptNumber),
    KEY IX_OfficialReceipts_IssueDate (IssueDate),
    CONSTRAINT FK_Pos_OfficialReceipts_TransactionId FOREIGN KEY (TransactionId) REFERENCES Pos_SalesTransactions(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_ReceiptIntegrity (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ReceiptId INT NOT NULL,
    IntegrityHash CHAR(64) NOT NULL,
    PreviousHash CHAR(64) NOT NULL,
    RetentionExpiresAt DATETIME(6) NOT NULL,
    CanonicalPayload LONGTEXT NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    UNIQUE KEY IX_Pos_ReceiptIntegrity_ReceiptId (ReceiptId),
    UNIQUE KEY UX_Pos_ReceiptIntegrity_PreviousHash (PreviousHash),
    KEY IX_Pos_ReceiptIntegrity_RetentionExpiresAt (RetentionExpiresAt),
    CONSTRAINT FK_Pos_ReceiptIntegrity_ReceiptId FOREIGN KEY (ReceiptId) REFERENCES Pos_OfficialReceipts(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================================================
-- 4. Accounting Tables (Acc_*, 6 tables)
-- ============================================================================

CREATE TABLE IF NOT EXISTS Acc_FinancialPeriods (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    PeriodType VARCHAR(64) NOT NULL,
    StartDate DATETIME(6) NOT NULL,
    EndDate DATETIME(6) NOT NULL,
    IsClosed TINYINT(1) NOT NULL DEFAULT 0,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Acc_FinancialPeriods_Type_Start (PeriodType, StartDate),
    KEY IX_Acc_FinancialPeriods_Range_Closed (StartDate, EndDate, IsClosed)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_ExpenseRecords (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    RecordDate DATETIME(6) NOT NULL,
    Category VARCHAR(128) NOT NULL,
    Description TEXT NULL,
    Amount DECIMAL(18,4) NOT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    SourceReferenceId INT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    CONSTRAINT CHK_Acc_ExpenseRecords_Category CHECK (Category IN ('Shrinkage', 'Operating')),
    KEY IX_Acc_ExpenseRecords_RecordDate_Category (RecordDate, Category)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_RevenueRecords (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    RecordDate DATETIME(6) NOT NULL,
    SourceTransactionId INT NOT NULL,
    PaymentMethod INT NOT NULL,
    ProductId INT NOT NULL,
    ProductName VARCHAR(255) NOT NULL,
    QuantitySold INT NOT NULL,
    GrossAmount DECIMAL(18,4) NOT NULL,
    DiscountAmount DECIMAL(18,4) NOT NULL,
    NetAmount DECIMAL(18,4) NOT NULL,
    VatableAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatExemptAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    ZeroRatedAmount DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    OutputVat DECIMAL(18,4) NOT NULL DEFAULT 0.0000,
    VatTreatment INT NOT NULL DEFAULT 0,
    COGS DECIMAL(18,4) NOT NULL,
    GrossProfit DECIMAL(18,4) NOT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    KEY IX_Acc_RevenueRecords_RecordDate (RecordDate),
    KEY IX_Acc_RevenueRecords_ProductId (ProductId),
    KEY IX_Acc_RevenueRecords_SourceTransactionId (SourceTransactionId),
    CONSTRAINT FK_Acc_RevenueRecords_ProductId FOREIGN KEY (ProductId) REFERENCES Inv_Products(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_VatReturns (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Year INT NOT NULL,
    Period INT NOT NULL,
    PeriodType INT NOT NULL,
    FormType INT NOT NULL,
    AmendmentNumber INT NOT NULL DEFAULT 0,
    TotalVatableSales DECIMAL(18,2) NOT NULL,
    TotalVatExemptSales DECIMAL(18,2) NOT NULL,
    TotalZeroRatedSales DECIMAL(18,2) NOT NULL,
    TotalOutputVat DECIMAL(18,2) NOT NULL,
    TotalVatablePurchases DECIMAL(18,2) NOT NULL,
    TotalInputVat DECIMAL(18,2) NOT NULL,
    VatPayable DECIMAL(18,2) NOT NULL,
    FilingStatus INT NOT NULL,
    FiledAt DATETIME(6) NULL,
    FiledBy VARCHAR(256) NULL,
    GeneratedAt DATETIME(6) NOT NULL,
    IsVatRegisteredSnapshot TINYINT(1) NOT NULL DEFAULT 0,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Acc_VatReturns_Year_Period_Type_Form_Amend (Year, Period, PeriodType, FormType, AmendmentNumber)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_VatReturnLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    VatReturnId INT NOT NULL,
    SourceModule VARCHAR(128) NOT NULL,
    SourceTable VARCHAR(128) NOT NULL,
    SourceRowId BIGINT NOT NULL,
    TransactionDate DATETIME(6) NOT NULL,
    VatableAmount DECIMAL(18,2) NOT NULL,
    VatExemptAmount DECIMAL(18,2) NOT NULL,
    ZeroRatedAmount DECIMAL(18,2) NOT NULL,
    OutputVat DECIMAL(18,2) NOT NULL,
    InputVat DECIMAL(18,2) NOT NULL,
    Treatment INT NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    KEY IX_Acc_VatReturnLines_VatReturnId (VatReturnId),
    KEY IX_Acc_VatReturnLines_SourceModule_SourceTable_SourceRowId (SourceModule, SourceTable, SourceRowId),
    CONSTRAINT FK_Acc_VatReturnLines_VatReturnId FOREIGN KEY (VatReturnId) REFERENCES Acc_VatReturns(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_TamperAuditLog (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    DetectedAt DATETIME(6) NOT NULL,
    ReceiptId BIGINT NOT NULL,
    ReceiptNumber VARCHAR(128) NOT NULL,
    TamperKind VARCHAR(128) NOT NULL,
    DetectedByService VARCHAR(255) NOT NULL,
    ExpectedValue VARCHAR(512) NULL,
    ActualValue VARCHAR(512) NULL,
    AdditionalContextJson LONGTEXT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    MachineName VARCHAR(255) NOT NULL,
    OperatingUser VARCHAR(255) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    KEY IX_Acc_TamperAuditLog_DetectedAt_TamperKind (DetectedAt, TamperKind)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================================================
-- 5. Security, Permissions & Migration Tracking Tables (4 tables)
-- ============================================================================

CREATE TABLE IF NOT EXISTS Sys_UserAccounts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Username VARCHAR(255) NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role INT NOT NULL,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    FailedLoginAttempts INT NOT NULL DEFAULT 0,
    LockedUntil DATETIME(6) NULL,
    LastPasswordChangeAt DATETIME(6) NULL,
    CreatedAt DATETIME(6) NOT NULL,
    ModifiedAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY IX_Sys_UserAccounts_Username (Username)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Sys_Permissions (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    PermissionCode VARCHAR(64) NOT NULL,
    ModuleName VARCHAR(32) NOT NULL,
    DisplayName VARCHAR(128) NOT NULL,
    Description VARCHAR(255) NULL,
    CreatedAt DATETIME(6) NOT NULL,
    UNIQUE KEY UX_Sys_Permissions_Code (PermissionCode),
    KEY IX_Sys_Permissions_Module (ModuleName)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Sys_RolePermissions (
    Role INT NOT NULL,
    PermissionId INT NOT NULL,
    IsAllowed TINYINT(1) NOT NULL DEFAULT 1,
    ModifiedBy VARCHAR(64) NULL,
    ModifiedAt DATETIME(6) NULL,
    PRIMARY KEY (Role, PermissionId),
    KEY IX_Sys_RolePermissions_PermissionId (PermissionId),
    CONSTRAINT FK_Sys_RolePermissions_PermissionId FOREIGN KEY (PermissionId) REFERENCES Sys_Permissions(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS __SchemaMigrations (
    ScriptName VARCHAR(128) PRIMARY KEY,
    AppliedAt DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('01_schema.sql', UTC_TIMESTAMP(6));
