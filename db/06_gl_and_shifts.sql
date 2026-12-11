-- VISTA Phase 1A: Double-Entry General Ledger, Cashier Shifts, Payment Intents & AP Payments
-- Zero USE <db>; directives. Idempotent DDL + seeds + least-privilege grants.
-- Executed strictly after db/05_grants.sql via scripts/provision_db.ps1.

DELIMITER $$

BEGIN NOT ATOMIC
    IF '__VISTA_PUR_USER__' IN ('', CONCAT('__VISTA_', 'PUR_USER__'))
       OR '__VISTA_INV_USER__' IN ('', CONCAT('__VISTA_', 'INV_USER__'))
       OR '__VISTA_POS_USER__' IN ('', CONCAT('__VISTA_', 'POS_USER__'))
       OR '__VISTA_ACC_USER__' IN ('', CONCAT('__VISTA_', 'ACC_USER__'))
    THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Unreplaced __VISTA_*__ tokens in db/06_gl_and_shifts.sql; run scripts/provision_db.ps1.';
    END IF;
END$$

DELIMITER ;

-- ============================================================================
-- 1. New Tables (7 tables: 5 append-only/ledger + 2 mutable RowVersion)
-- ============================================================================

CREATE TABLE IF NOT EXISTS Acc_ChartOfAccounts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AccountCode VARCHAR(16) NOT NULL,
    AccountName VARCHAR(120) NOT NULL,
    AccountType ENUM('Asset','Liability','Equity','Revenue','Expense') NOT NULL,
    NormalBalance ENUM('Debit','Credit') NOT NULL,
    CashFlowCategory ENUM('Cash','OperatingWC','NonCashAdjustment','Investing','Financing','Excluded') NOT NULL,
    IsSystem TINYINT(1) NOT NULL DEFAULT 0,
    AllowManualEntry TINYINT(1) NOT NULL DEFAULT 1,
    IsActive TINYINT(1) NOT NULL DEFAULT 1,
    CreatedAt DATETIME(6) NOT NULL,
    UpdatedAt DATETIME(6) NULL,
    UNIQUE KEY UX_Acc_ChartOfAccounts_Code (AccountCode)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_JournalSequences (
    SourceApp VARCHAR(32) NOT NULL,
    FiscalYear INT NOT NULL,
    Prefix VARCHAR(16) NOT NULL,
    NextValue INT NOT NULL DEFAULT 1,
    PRIMARY KEY (SourceApp, FiscalYear)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_JournalEntries (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    JournalNumber VARCHAR(32) NOT NULL,
    EntryType TINYINT NOT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    SourceReference VARCHAR(80) NOT NULL,
    PeriodId INT NOT NULL,
    EntryDateUtc DATETIME(6) NOT NULL,
    Description VARCHAR(255) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    UNIQUE KEY UX_Acc_JournalEntries_JournalNumber (JournalNumber),
    KEY IX_AccJournalEntries_Period_Date (PeriodId, EntryDateUtc),
    KEY IX_AccJournalEntries_SourceRef (SourceReference),
    CONSTRAINT FK_Acc_JournalEntries_PeriodId FOREIGN KEY (PeriodId) REFERENCES Acc_FinancialPeriods(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Acc_JournalEntryLines (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    JournalEntryId INT NOT NULL,
    AccountCode VARCHAR(16) NOT NULL,
    Debit DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    Credit DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    LineMemo VARCHAR(200) NULL,
    CONSTRAINT CHK_Acc_JournalEntryLines_DebitNonNeg CHECK (Debit >= 0.00),
    CONSTRAINT CHK_Acc_JournalEntryLines_CreditNonNeg CHECK (Credit >= 0.00),
    CONSTRAINT CHK_Acc_JournalEntryLines_OneSide CHECK (NOT (Debit > 0.00 AND Credit > 0.00)),
    KEY IX_AccJournalLines_Account (AccountCode, JournalEntryId),
    CONSTRAINT FK_Acc_JournalEntryLines_JournalEntryId FOREIGN KEY (JournalEntryId) REFERENCES Acc_JournalEntries(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Acc_JournalEntryLines_AccountCode FOREIGN KEY (AccountCode) REFERENCES Acc_ChartOfAccounts(AccountCode) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_CashierShifts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TerminalId VARCHAR(32) NOT NULL,
    CashierUserId INT NOT NULL,
    Status TINYINT NOT NULL DEFAULT 1,
    ActiveTerminalId VARCHAR(32) GENERATED ALWAYS AS (IF(Status = 1, TerminalId, NULL)) VIRTUAL,
    OpeningFloat DECIMAL(18,2) NOT NULL,
    ExpectedCash DECIMAL(18,2) NULL,
    ClosingFloat DECIMAL(18,2) NULL,
    CashVariance DECIMAL(18,2) NULL,
    OpenedAtUtc DATETIME(6) NOT NULL,
    ClosedAtUtc DATETIME(6) NULL,
    ClosedByUserId INT NULL,
    Notes VARCHAR(255) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Pos_CashierShifts_ActiveTerminalId (ActiveTerminalId),
    KEY IX_Pos_CashierShifts_CashierUserId (CashierUserId),
    CONSTRAINT FK_Pos_CashierShifts_CashierUserId FOREIGN KEY (CashierUserId) REFERENCES Sys_UserAccounts(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pos_CashierShifts_ClosedByUserId FOREIGN KEY (ClosedByUserId) REFERENCES Sys_UserAccounts(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pos_PaymentIntents (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    TerminalId VARCHAR(32) NOT NULL,
    ShiftId INT NOT NULL,
    PaymentMethod INT NOT NULL,
    Amount DECIMAL(18,2) NOT NULL,
    CartSnapshotJson LONGTEXT NOT NULL,
    GatewayProvider VARCHAR(32) NOT NULL DEFAULT 'Xendit',
    GatewaySessionId VARCHAR(120) NULL,
    CheckoutUrl VARCHAR(512) NULL,
    GatewayReferenceNumber VARCHAR(120) NULL,
    Status ENUM('Pending','Paid','Completed','Failed','Expired','Cancelled','PaidUnreconciled','RefundingUnreconciled','RefundingVoid','Refunded') NOT NULL DEFAULT 'Pending',
    ExpiresAt DATETIME(6) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAtUtc DATETIME(6) NOT NULL,
    RefundPaymentMethod INT NULL,
    RefundShiftId INT NULL,
    VoidSalesTransactionId INT NULL,
    VoidReason VARCHAR(255) NULL,
    AuthorizedBy VARCHAR(64) NULL,
    OverrideReason VARCHAR(255) NULL,
    CancelledAt DATETIME(6) NULL,
    RowVersion BIGINT UNSIGNED NOT NULL DEFAULT 1,
    UNIQUE KEY UX_Pos_PaymentIntents_GatewaySessionId (GatewaySessionId),
    KEY IX_PaymentIntents_Shift_Status (ShiftId, Status),
    CONSTRAINT FK_Pos_PaymentIntents_ShiftId FOREIGN KEY (ShiftId) REFERENCES Pos_CashierShifts(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pos_PaymentIntents_RefundShiftId FOREIGN KEY (RefundShiftId) REFERENCES Pos_CashierShifts(Id) ON DELETE RESTRICT,
    CONSTRAINT FK_Pos_PaymentIntents_VoidSalesTransactionId FOREIGN KEY (VoidSalesTransactionId) REFERENCES Pos_SalesTransactions(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE IF NOT EXISTS Pur_AccountsPayablePayments (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    AccountsPayableId INT NOT NULL,
    PaymentMethod INT NOT NULL,
    AmountPaid DECIMAL(18,2) NOT NULL,
    ReferenceNumber VARCHAR(80) NULL,
    PaymentDateUtc DATETIME(6) NOT NULL,
    CreatedBy VARCHAR(64) NOT NULL,
    CreatedAt DATETIME(6) NOT NULL,
    CONSTRAINT CHK_Pur_ApPayments_Positive CHECK (AmountPaid > 0.00),
    KEY IX_ApPayments_ApId_Date (AccountsPayableId, PaymentDateUtc),
    CONSTRAINT FK_Pur_ApPayments_ApId FOREIGN KEY (AccountsPayableId) REFERENCES Pur_AccountsPayable(Id) ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ============================================================================
-- 2. Idempotent Additive Columns, Constraints & Backfills
-- ============================================================================

ALTER TABLE Inv_StockBatches
    ADD COLUMN IF NOT EXISTS InitialGlCost DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    ADD COLUMN IF NOT EXISTS RemainingGlCost DECIMAL(18,2) NOT NULL DEFAULT 0.00;

UPDATE Inv_StockBatches
SET InitialGlCost = ROUND(QuantityReceived * UnitCost, 2),
    RemainingGlCost = ROUND(QuantityRemaining * UnitCost, 2)
WHERE InitialGlCost = 0.00 AND QuantityReceived > 0;

ALTER TABLE Inv_SaleCogs
    ADD COLUMN IF NOT EXISTS GlCostDeducted DECIMAL(18,2) NOT NULL DEFAULT 0.00;

UPDATE Inv_SaleCogs
SET GlCostDeducted = ROUND(Cogs, 2)
WHERE GlCostDeducted = 0.00 AND Cogs > 0;

ALTER TABLE Pos_SalesTransactions
    ADD COLUMN IF NOT EXISTS ShiftId INT NULL,
    ADD COLUMN IF NOT EXISTS PaymentIntentId INT NULL;

ALTER TABLE Pos_CreditPayments
    ADD COLUMN IF NOT EXISTS ShiftId INT NULL;

ALTER TABLE Pos_SalesReturns
    ADD COLUMN IF NOT EXISTS ShiftId INT NULL,
    ADD COLUMN IF NOT EXISTS RefundPaymentMethod INT NULL,
    ADD COLUMN IF NOT EXISTS GlCostRestored DECIMAL(18,2) NOT NULL DEFAULT 0.00;

DELIMITER $$

BEGIN NOT ATOMIC
    IF NOT EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Pos_SalesTransactions'
          AND CONSTRAINT_NAME = 'UX_Pos_SalesTransactions_PaymentIntentId'
    ) THEN
        ALTER TABLE Pos_SalesTransactions
            ADD UNIQUE KEY UX_Pos_SalesTransactions_PaymentIntentId (PaymentIntentId);
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Pos_SalesTransactions'
          AND CONSTRAINT_NAME = 'FK_Pos_SalesTransactions_ShiftId'
    ) THEN
        ALTER TABLE Pos_SalesTransactions
            ADD CONSTRAINT FK_Pos_SalesTransactions_ShiftId
            FOREIGN KEY (ShiftId) REFERENCES Pos_CashierShifts(Id) ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Pos_SalesTransactions'
          AND CONSTRAINT_NAME = 'FK_Pos_SalesTransactions_PaymentIntentId'
    ) THEN
        ALTER TABLE Pos_SalesTransactions
            ADD CONSTRAINT FK_Pos_SalesTransactions_PaymentIntentId
            FOREIGN KEY (PaymentIntentId) REFERENCES Pos_PaymentIntents(Id) ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Pos_CreditPayments'
          AND CONSTRAINT_NAME = 'FK_Pos_CreditPayments_ShiftId'
    ) THEN
        ALTER TABLE Pos_CreditPayments
            ADD CONSTRAINT FK_Pos_CreditPayments_ShiftId
            FOREIGN KEY (ShiftId) REFERENCES Pos_CashierShifts(Id) ON DELETE RESTRICT;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Pos_SalesReturns'
          AND CONSTRAINT_NAME = 'FK_Pos_SalesReturns_ShiftId'
    ) THEN
        ALTER TABLE Pos_SalesReturns
            ADD CONSTRAINT FK_Pos_SalesReturns_ShiftId
            FOREIGN KEY (ShiftId) REFERENCES Pos_CashierShifts(Id) ON DELETE RESTRICT;
    END IF;
END$$

-- ============================================================================
-- 3. GL & Chart of Accounts Immutability Triggers (6 triggers)
-- ============================================================================

DROP TRIGGER IF EXISTS trg_Acc_JournalEntries_NoUpdate$$
CREATE TRIGGER trg_Acc_JournalEntries_NoUpdate
BEFORE UPDATE ON Acc_JournalEntries
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'GL journal entries are immutable and cannot be updated or deleted.';
END$$

DROP TRIGGER IF EXISTS trg_Acc_JournalEntries_NoDelete$$
CREATE TRIGGER trg_Acc_JournalEntries_NoDelete
BEFORE DELETE ON Acc_JournalEntries
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'GL journal entries are immutable and cannot be updated or deleted.';
END$$

DROP TRIGGER IF EXISTS trg_Acc_JournalEntryLines_NoUpdate$$
CREATE TRIGGER trg_Acc_JournalEntryLines_NoUpdate
BEFORE UPDATE ON Acc_JournalEntryLines
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'GL journal lines are immutable and cannot be updated or deleted.';
END$$

DROP TRIGGER IF EXISTS trg_Acc_JournalEntryLines_NoDelete$$
CREATE TRIGGER trg_Acc_JournalEntryLines_NoDelete
BEFORE DELETE ON Acc_JournalEntryLines
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'GL journal lines are immutable and cannot be updated or deleted.';
END$$

DROP TRIGGER IF EXISTS trg_Acc_ChartOfAccounts_ProtectSystem$$
CREATE TRIGGER trg_Acc_ChartOfAccounts_ProtectSystem
BEFORE UPDATE ON Acc_ChartOfAccounts
FOR EACH ROW
BEGIN
    IF OLD.IsSystem = 1 AND (
        NEW.AccountCode <> OLD.AccountCode
        OR NEW.AccountType <> OLD.AccountType
        OR NEW.NormalBalance <> OLD.NormalBalance
        OR NEW.CashFlowCategory <> OLD.CashFlowCategory
        OR NEW.IsSystem <> OLD.IsSystem
        OR NEW.AllowManualEntry <> OLD.AllowManualEntry
        OR NEW.IsActive = 0
    ) THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'System chart-of-accounts rows cannot be structurally altered or deactivated.';
    END IF;
END$$

DROP TRIGGER IF EXISTS trg_Acc_ChartOfAccounts_NoDelete$$
CREATE TRIGGER trg_Acc_ChartOfAccounts_NoDelete
BEFORE DELETE ON Acc_ChartOfAccounts
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Chart-of-accounts rows cannot be deleted.';
END$$

DELIMITER ;

-- ============================================================================
-- 4. Seeds: 25 System CoA Accounts, Journal Sequences, Permissions 29..34
-- ============================================================================

INSERT IGNORE INTO Acc_ChartOfAccounts
    (AccountCode, AccountName, AccountType, NormalBalance, CashFlowCategory, IsSystem, AllowManualEntry, IsActive, CreatedAt, UpdatedAt)
VALUES
('1010', 'Cash on Hand',                 'Asset',     'Debit',  'Cash',              1, 1, 1, UTC_TIMESTAMP(6), NULL),
('1020', 'Cash in Bank',                 'Asset',     'Debit',  'Cash',              1, 1, 1, UTC_TIMESTAMP(6), NULL),
('1030', 'E-Wallet Clearing',            'Asset',     'Debit',  'Cash',              1, 1, 1, UTC_TIMESTAMP(6), NULL),
('1120', 'Accounts Receivable',          'Asset',     'Debit',  'OperatingWC',       1, 0, 1, UTC_TIMESTAMP(6), NULL),
('1150', 'Input VAT',                    'Asset',     'Debit',  'OperatingWC',       1, 1, 1, UTC_TIMESTAMP(6), NULL),
('1155', 'Excess Input VAT Carryover',   'Asset',     'Debit',  'OperatingWC',       1, 1, 1, UTC_TIMESTAMP(6), NULL),
('1200', 'Inventory',                    'Asset',     'Debit',  'OperatingWC',       1, 0, 1, UTC_TIMESTAMP(6), NULL),
('1510', 'Store Equipment',              'Asset',     'Debit',  'Investing',         1, 1, 1, UTC_TIMESTAMP(6), NULL),
('1590', 'Accumulated Depreciation',     'Asset',     'Credit', 'NonCashAdjustment', 1, 1, 1, UTC_TIMESTAMP(6), NULL),
('2010', 'Accounts Payable',             'Liability', 'Credit', 'OperatingWC',       1, 0, 1, UTC_TIMESTAMP(6), NULL),
('2020', 'Accrued Expenses',             'Liability', 'Credit', 'OperatingWC',       1, 1, 1, UTC_TIMESTAMP(6), NULL),
('2110', 'Output VAT',                   'Liability', 'Credit', 'OperatingWC',       1, 1, 1, UTC_TIMESTAMP(6), NULL),
('2120', 'Percentage Tax Payable',       'Liability', 'Credit', 'OperatingWC',       1, 1, 1, UTC_TIMESTAMP(6), NULL),
('2130', 'VAT Payable',                  'Liability', 'Credit', 'OperatingWC',       1, 1, 1, UTC_TIMESTAMP(6), NULL),
('2190', 'Unreconciled E-Wallet Liability', 'Liability', 'Credit', 'OperatingWC',    1, 1, 1, UTC_TIMESTAMP(6), NULL),
('3010', 'Owner''s Capital',             'Equity',    'Credit', 'Financing',         1, 1, 1, UTC_TIMESTAMP(6), NULL),
('3020', 'Retained Earnings',            'Equity',    'Credit', 'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('4010', 'Sales Revenue',                'Revenue',   'Credit', 'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('4020', 'Sales Returns & Allowances',   'Revenue',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('5010', 'Cost of Goods Sold',           'Expense',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('5020', 'Inventory Shrinkage Expense',  'Expense',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('5030', 'Inventory Audit Variance',     'Expense',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('6010', 'Operating Expenses',           'Expense',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('6070', 'Percentage Tax Expense',       'Expense',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL),
('6080', 'Cash Short/Over',              'Expense',   'Debit',  'Excluded',          1, 1, 1, UTC_TIMESTAMP(6), NULL);

INSERT IGNORE INTO Acc_JournalSequences (SourceApp, FiscalYear, Prefix, NextValue) VALUES
('VISTA.Procurement', 2026, 'JE-PUR', 1),
('VISTA.Procurement', 2027, 'JE-PUR', 1),
('VISTA.Procurement', 2028, 'JE-PUR', 1),
('VISTA.Procurement', 2029, 'JE-PUR', 1),
('VISTA.Procurement', 2030, 'JE-PUR', 1),
('VISTA.Inventory',   2026, 'JE-INV', 1),
('VISTA.Inventory',   2027, 'JE-INV', 1),
('VISTA.Inventory',   2028, 'JE-INV', 1),
('VISTA.Inventory',   2029, 'JE-INV', 1),
('VISTA.Inventory',   2030, 'JE-INV', 1),
('VISTA.PointOfSale', 2026, 'JE-POS', 1),
('VISTA.PointOfSale', 2027, 'JE-POS', 1),
('VISTA.PointOfSale', 2028, 'JE-POS', 1),
('VISTA.PointOfSale', 2029, 'JE-POS', 1),
('VISTA.PointOfSale', 2030, 'JE-POS', 1),
('VISTA.Accounting',  2026, 'JE-ACC', 1),
('VISTA.Accounting',  2027, 'JE-ACC', 1),
('VISTA.Accounting',  2028, 'JE-ACC', 1),
('VISTA.Accounting',  2029, 'JE-ACC', 1),
('VISTA.Accounting',  2030, 'JE-ACC', 1);

INSERT IGNORE INTO Sys_Permissions (Id, PermissionCode, ModuleName, DisplayName, Description, CreatedAt) VALUES
(29, 'ACC_GL_POST',        'Accounting',  'Post Manual GL Entries',           'Post manual adjusting and GL clearing journal entries.', UTC_TIMESTAMP(6)),
(30, 'ACC_COA_MANAGE',     'Accounting',  'Manage Chart of Accounts',         'Create, edit, or deactivate non-system chart-of-accounts entries.', UTC_TIMESTAMP(6)),
(31, 'ACC_OPENING_POST',   'Accounting',  'Post Opening Balances',            'Post one-time opening balance journal entries.', UTC_TIMESTAMP(6)),
(32, 'ACC_YEAR_CLOSE',     'Accounting',  'Close Fiscal Year',                'Execute fiscal year-end closing entries into Retained Earnings.', UTC_TIMESTAMP(6)),
(33, 'POS_SHIFT_OPERATE',  'PointOfSale', 'Operate Cashier Shifts',           'Open and close cashier shifts and generate X/Z-Reading reports.', UTC_TIMESTAMP(6)),
(34, 'POS_SHIFT_OVERRIDE', 'PointOfSale', 'Override Shift / E-Wallet Holds',  'Authorize manager shift-close Pending-intent overrides and unreconciled cash payouts.', UTC_TIMESTAMP(6));

-- Role 1: Manager (25 -> 31)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(1, 29, 1, 'System', UTC_TIMESTAMP(6)),
(1, 30, 1, 'System', UTC_TIMESTAMP(6)),
(1, 31, 1, 'System', UTC_TIMESTAMP(6)),
(1, 32, 1, 'System', UTC_TIMESTAMP(6)),
(1, 33, 1, 'System', UTC_TIMESTAMP(6)),
(1, 34, 1, 'System', UTC_TIMESTAMP(6));

-- Role 2: Owner remains strictly read-only (5 permissions total, 0 of 29..34)

-- Role 3: SuperAdmin (27 -> 33)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(3, 29, 1, 'System', UTC_TIMESTAMP(6)),
(3, 30, 1, 'System', UTC_TIMESTAMP(6)),
(3, 31, 1, 'System', UTC_TIMESTAMP(6)),
(3, 32, 1, 'System', UTC_TIMESTAMP(6)),
(3, 33, 1, 'System', UTC_TIMESTAMP(6)),
(3, 34, 1, 'System', UTC_TIMESTAMP(6));

-- Role 6: Cashier (3 -> 4)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(6, 33, 1, 'System', UTC_TIMESTAMP(6));

-- Role 7: Accountant (5 -> 9)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(7, 29, 1, 'System', UTC_TIMESTAMP(6)),
(7, 30, 1, 'System', UTC_TIMESTAMP(6)),
(7, 31, 1, 'System', UTC_TIMESTAMP(6)),
(7, 32, 1, 'System', UTC_TIMESTAMP(6));

-- ============================================================================
-- 5. Least-Privilege MariaDB Grants for New Tables
-- ============================================================================

-- 1. VISTA.Procurement (__VISTA_PUR_USER__)
GRANT SELECT ON Acc_ChartOfAccounts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_JournalSequences TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntries TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntryLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Pur_AccountsPayablePayments TO '__VISTA_PUR_USER__'@'%';

-- 2. VISTA.Inventory (__VISTA_INV_USER__)
GRANT SELECT ON Acc_ChartOfAccounts TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_JournalSequences TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntries TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntryLines TO '__VISTA_INV_USER__'@'%';

-- 3. VISTA.PointOfSale (__VISTA_POS_USER__)
GRANT SELECT ON Acc_ChartOfAccounts TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_JournalSequences TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pos_CashierShifts TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pos_PaymentIntents TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntries TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntryLines TO '__VISTA_POS_USER__'@'%';

-- 4. VISTA.Accounting (__VISTA_ACC_USER__)
GRANT SELECT ON Pos_CashierShifts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_PaymentIntents TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_AccountsPayablePayments TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_ChartOfAccounts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_JournalSequences TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntries TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT ON Acc_JournalEntryLines TO '__VISTA_ACC_USER__'@'%';

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('06_gl_and_shifts.sql', UTC_TIMESTAMP(6));
FLUSH PRIVILEGES;
