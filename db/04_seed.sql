-- VISTA Idempotent Reference, Sequence, Period, User & RBAC Seeds
-- Zero USE <db>; directives. Uses INSERT IGNORE throughout.

-- 1. Inv_ProductCategories (4 rows)
INSERT IGNORE INTO Inv_ProductCategories (Id, Name, Description, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, 'Fertilizers', 'Soil nutrients and plant growth supplements.', 0, 'System', UTC_TIMESTAMP(6)),
(2, 'Pesticides/Chemicals', 'Insecticides, herbicides, and fungicides.', 0, 'System', UTC_TIMESTAMP(6)),
(3, 'Seeds', 'Planting seeds for various crops.', 0, 'System', UTC_TIMESTAMP(6)),
(4, 'Animal Feeds', 'Feeds for hogs, poultry, and aquaculture.', 0, 'System', UTC_TIMESTAMP(6));

-- 2. Pur_Vendors (3 rows)
INSERT IGNORE INTO Pur_Vendors (Id, Name, ContactPerson, Phone, Email, Address, DefaultLeadTimeDays, Notes, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, 'AgriChem Supplies', 'Juan dela Cruz', '09171234567', 'sales@agrichemsupplies.ph', '123 Magsaysay Ave, Cagayan de Oro City', 5, 'Pesticides and chemicals supplier.', 0, 'System', UTC_TIMESTAMP(6)),
(2, 'FarmFresh Seeds Corp.', 'Maria Santos', '09189876543', 'orders@farmfreshseeds.ph', '456 National Highway, Bukidnon', 7, 'Seeds and planting materials supplier.', 0, 'System', UTC_TIMESTAMP(6)),
(3, 'Golden Feeds Trading', 'Pedro Reyes', '09205551234', 'info@goldenfeedstrading.ph', '789 Rizal Street, Iligan City', 3, 'Animal feeds and livestock supplies.', 0, 'System', UTC_TIMESTAMP(6));

-- 3. Inv_Products (20 rows)
INSERT IGNORE INTO Inv_Products (Id, CategoryId, Sku, Name, Unit, RetailPrice, DefaultVatTreatment, HasExpiry, MinimumThreshold, IsActive, IsDeleted, CreatedBy, CreatedAt) VALUES
(1,  1, 'FERT-001', 'Complete Fertilizer 14-14-14', 'bag',    1250.0000, 0, 0, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(2,  1, 'FERT-002', 'Urea 46-0-0',                  'bag',    1450.0000, 0, 0, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(3,  1, 'FERT-003', 'Ammonium Sulfate',             'bag',    1100.0000, 0, 0, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(4,  1, 'FERT-004', 'Muriate of Potash 0-0-60',     'bag',    1600.0000, 0, 0,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(5,  1, 'FERT-005', 'Calcium Nitrate',              'bag',    1800.0000, 0, 0,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(6,  2, 'PEST-001', 'Malathion 57 EC',              'bottle',  480.0000, 0, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(7,  2, 'PEST-002', 'Cypermethrin 10 EC',           'bottle',  520.0000, 0, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(8,  2, 'PEST-003', 'Lambda-Cyhalothrin 2.5 EC',    'bottle',  650.0000, 0, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(9,  2, 'PEST-004', 'Glyphosate 48 SL',             'bottle',  390.0000, 0, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(10, 2, 'PEST-005', 'Mancozeb 80 WP',               'pack',    280.0000, 0, 1, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(11, 3, 'SEED-001', 'Hybrid Rice RC222',            'kg',     1950.0000, 1, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(12, 3, 'SEED-002', 'Corn Yellow Hybrid',           'kg',     1200.0000, 1, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(13, 3, 'SEED-003', 'Eggplant Seeds',               'pack',     85.0000, 1, 1, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(14, 3, 'SEED-004', 'Tomato Seeds',                 'pack',     95.0000, 1, 1, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(15, 3, 'SEED-005', 'Ampalaya Seeds',               'pack',     75.0000, 1, 1, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(16, 4, 'FEED-001', 'Hog Grower Pellets',           'bag',    1350.0000, 1, 1, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(17, 4, 'FEED-002', 'Poultry Layer Mash',           'bag',    1280.0000, 1, 1, 10, 1, 0, 'System', UTC_TIMESTAMP(6)),
(18, 4, 'FEED-003', 'Hog Starter Crumble',          'bag',    1420.0000, 1, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(19, 4, 'FEED-004', 'Broiler Starter Mash',         'bag',    1300.0000, 1, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6)),
(20, 4, 'FEED-005', 'Tilapia Pellets',              'bag',     980.0000, 1, 1,  5, 1, 0, 'System', UTC_TIMESTAMP(6));

-- 4. Pos_CreditAccounts (3 rows, 0.0000 opening balances)
INSERT IGNORE INTO Pos_CreditAccounts (Id, CustomerName, Phone, Address, CurrentBalance, TotalCreditExtended, TotalPaymentsReceived, IsBlocked, Notes, IsDeleted, CreatedBy, CreatedAt) VALUES
(1, 'Juan Dela Cruz', '', '', 0.0000, 0.0000, 0.0000, 0, 'Farmer', 0, 'System', UTC_TIMESTAMP(6)),
(2, 'Maria Santos',   '', '', 0.0000, 0.0000, 0.0000, 0, 'Farmer', 0, 'System', UTC_TIMESTAMP(6)),
(3, 'Pedro Reyes',    '', '', 0.0000, 0.0000, 0.0000, 0, 'Farmer', 0, 'System', UTC_TIMESTAMP(6));

-- 5. Pos_VatConfiguration (singleton Id = 1)
INSERT IGNORE INTO Pos_VatConfiguration (Id, IsVatRegistered, VatRate, NonVatPercentageTaxRate, EffectiveFrom, BusinessTIN, BusinessName, BusinessAddress, CreatedBy, CreatedAt) VALUES
(1, 0, 0.1200, 0.0300, '2026-01-01 00:00:00.000000', NULL, 'Villon Farm Supply', NULL, 'System', UTC_TIMESTAMP(6));

-- 6. Fiscal Sequence Anchors
INSERT IGNORE INTO Pos_ReceiptSequence (Id, FiscalYear, NextValue, LastIntegrityHash, CreatedBy, CreatedAt) VALUES
(1, 2026, 1, REPEAT('0', 64), 'System', UTC_TIMESTAMP(6));

INSERT IGNORE INTO Pos_TransactionSequences (TerminalId, FiscalYear, NextValue, CreatedBy, CreatedAt) VALUES
('POS-01', 2026, 1, 'System', UTC_TIMESTAMP(6)),
('POS-02', 2026, 1, 'System', UTC_TIMESTAMP(6)),
('POS-03', 2026, 1, 'System', UTC_TIMESTAMP(6)),
('POS-04', 2026, 1, 'System', UTC_TIMESTAMP(6)),
('POS-01', 2027, 1, 'System', UTC_TIMESTAMP(6)),
('POS-02', 2027, 1, 'System', UTC_TIMESTAMP(6)),
('POS-03', 2027, 1, 'System', UTC_TIMESTAMP(6)),
('POS-04', 2027, 1, 'System', UTC_TIMESTAMP(6));

INSERT IGNORE INTO Pur_OrderSequences (SeqKey, NextValue, CreatedBy, CreatedAt) VALUES
('PO-2026', 1, 'System', UTC_TIMESTAMP(6)),
('GR-2026', 1, 'System', UTC_TIMESTAMP(6)),
('PO-2027', 1, 'System', UTC_TIMESTAMP(6)),
('GR-2027', 1, 'System', UTC_TIMESTAMP(6));

-- 7. Acc_FinancialPeriods (60 Monthly rows: 2026-01 through 2030-12 in Asia/Manila UTC+8)
INSERT IGNORE INTO Acc_FinancialPeriods (PeriodType, StartDate, EndDate, IsClosed, CreatedBy, CreatedAt) VALUES
('Monthly', '2025-12-31 16:00:00.000000', '2026-01-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-01-31 16:00:00.000000', '2026-02-28 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-02-28 16:00:00.000000', '2026-03-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-03-31 16:00:00.000000', '2026-04-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-04-30 16:00:00.000000', '2026-05-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-05-31 16:00:00.000000', '2026-06-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-06-30 16:00:00.000000', '2026-07-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-07-31 16:00:00.000000', '2026-08-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-08-31 16:00:00.000000', '2026-09-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-09-30 16:00:00.000000', '2026-10-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-10-31 16:00:00.000000', '2026-11-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-11-30 16:00:00.000000', '2026-12-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2026-12-31 16:00:00.000000', '2027-01-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-01-31 16:00:00.000000', '2027-02-28 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-02-28 16:00:00.000000', '2027-03-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-03-31 16:00:00.000000', '2027-04-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-04-30 16:00:00.000000', '2027-05-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-05-31 16:00:00.000000', '2027-06-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-06-30 16:00:00.000000', '2027-07-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-07-31 16:00:00.000000', '2027-08-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-08-31 16:00:00.000000', '2027-09-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-09-30 16:00:00.000000', '2027-10-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-10-31 16:00:00.000000', '2027-11-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-11-30 16:00:00.000000', '2027-12-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2027-12-31 16:00:00.000000', '2028-01-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-01-31 16:00:00.000000', '2028-02-29 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-02-29 16:00:00.000000', '2028-03-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-03-31 16:00:00.000000', '2028-04-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-04-30 16:00:00.000000', '2028-05-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-05-31 16:00:00.000000', '2028-06-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-06-30 16:00:00.000000', '2028-07-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-07-31 16:00:00.000000', '2028-08-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-08-31 16:00:00.000000', '2028-09-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-09-30 16:00:00.000000', '2028-10-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-10-31 16:00:00.000000', '2028-11-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-11-30 16:00:00.000000', '2028-12-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2028-12-31 16:00:00.000000', '2029-01-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-01-31 16:00:00.000000', '2029-02-28 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-02-28 16:00:00.000000', '2029-03-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-03-31 16:00:00.000000', '2029-04-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-04-30 16:00:00.000000', '2029-05-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-05-31 16:00:00.000000', '2029-06-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-06-30 16:00:00.000000', '2029-07-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-07-31 16:00:00.000000', '2029-08-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-08-31 16:00:00.000000', '2029-09-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-09-30 16:00:00.000000', '2029-10-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-10-31 16:00:00.000000', '2029-11-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-11-30 16:00:00.000000', '2029-12-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2029-12-31 16:00:00.000000', '2030-01-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-01-31 16:00:00.000000', '2030-02-28 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-02-28 16:00:00.000000', '2030-03-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-03-31 16:00:00.000000', '2030-04-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-04-30 16:00:00.000000', '2030-05-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-05-31 16:00:00.000000', '2030-06-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-06-30 16:00:00.000000', '2030-07-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-07-31 16:00:00.000000', '2030-08-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-08-31 16:00:00.000000', '2030-09-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-09-30 16:00:00.000000', '2030-10-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-10-31 16:00:00.000000', '2030-11-30 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6)),
('Monthly', '2030-11-30 16:00:00.000000', '2030-12-31 16:00:00.000000', 0, 'System', UTC_TIMESTAMP(6));

-- 8. Sys_UserAccounts (7 rows, distinct-salt Argon2id hashes for 'Vista2026!')
INSERT IGNORE INTO Sys_UserAccounts (Id, Username, PasswordHash, Role, IsActive, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, CreatedAt) VALUES
(1, 'manager',    '$argon2id$v=19$m=19456,t=2,p=1$kvQi3/D5fw6+d3U+l6jDqQ$CGb0u3oIiYVbIAxGE8iqVlDNUOxCIUrmqQPYPOk0PzU', 1, 1, 0, NULL, NULL, UTC_TIMESTAMP(6)),
(2, 'owner',      '$argon2id$v=19$m=19456,t=2,p=1$TeNzoUc5NGqx+M5Nk9+aCA$wBaSewyKqvNJSM4yQ4OI0osSyujiDvYL5mZLBcZV4U8', 2, 1, 0, NULL, NULL, UTC_TIMESTAMP(6)),
(3, 'superadmin', '$argon2id$v=19$m=19456,t=2,p=1$W8/HZZ/A/X4oQMS7Gh/ESg$AsS8wWiQs7VNly69IyQUVHbQuqeg41O2q+UhSgAINTk', 3, 1, 0, NULL, NULL, UTC_TIMESTAMP(6)),
(4, 'p_clerk',    '$argon2id$v=19$m=19456,t=2,p=1$VdDpRXK3gh7KFee9nFkRlw$wG0Qgqaj6PXyK92kP5HpYM0sh/wGbEf0HS2kzhsWaE8', 4, 1, 0, NULL, NULL, UTC_TIMESTAMP(6)),
(5, 'inv_clerk',  '$argon2id$v=19$m=19456,t=2,p=1$c+10iR+YEaxcYHUaCNHQKQ$eb80O5pD+CnDoZk/B4wLF3jBS9sp1FaZq79uz2H3JIo', 5, 1, 0, NULL, NULL, UTC_TIMESTAMP(6)),
(6, 'cashier',    '$argon2id$v=19$m=19456,t=2,p=1$iE7LUxX0tzvYNF8+XL551A$AxVBTNZBpTo4KSW3R5UVzhwEeOg4dcOmLkBFxyxnaMA', 6, 1, 0, NULL, NULL, UTC_TIMESTAMP(6)),
(7, 'accountant', '$argon2id$v=19$m=19456,t=2,p=1$Qp+TKUJuPU6oo32oaNDjUA$BoSUfcPJJT9BjViGwYkWZC5SaNfT9vt0T4pvM7LyGMY', 7, 1, 0, NULL, NULL, UTC_TIMESTAMP(6));

-- 9. Sys_Permissions (28 canonical permissions matching PermissionCodes.vb)
INSERT IGNORE INTO Sys_Permissions (Id, PermissionCode, ModuleName, DisplayName, Description, CreatedAt) VALUES
(1,  'PUR_VIEW',              'Procurement',  'View Procurement',           'Read-only access to suppliers, POs, AP, and reorder views.', UTC_TIMESTAMP(6)),
(2,  'PUR_PO_DRAFT',          'Procurement',  'Draft Purchase Orders',      'Create, edit, and submit draft purchase orders.', UTC_TIMESTAMP(6)),
(3,  'PUR_PO_APPROVE',        'Procurement',  'Approve & Close POs',        'Approve, verify, close, or delete draft purchase orders and acknowledge cost alerts.', UTC_TIMESTAMP(6)),
(4,  'PUR_GOODS_RECEIVE',     'Procurement',  'Receive Goods',              'Post goods receipts and intake stock batches.', UTC_TIMESTAMP(6)),
(5,  'PUR_AP_PAY',            'Procurement',  'Pay Accounts Payable',       'Record supplier AP settlements.', UTC_TIMESTAMP(6)),
(6,  'PUR_VENDOR_MANAGE',     'Procurement',  'Manage Vendors',             'Create, update, and soft-delete vendor records and vendor products.', UTC_TIMESTAMP(6)),
(7,  'PUR_REORDER_GENERATE',  'Procurement',  'Generate Reorders',          'Run reorder suggestion generation.', UTC_TIMESTAMP(6)),
(8,  'PUR_REORDER_MANAGE',    'Procurement',  'Manage Reorder Configs',     'Configure reorder thresholds, safety stock, and suggestion conversion.', UTC_TIMESTAMP(6)),
(9,  'INV_VIEW',              'Inventory',    'View Inventory',             'Read-only access to stock, batches, velocity, and expiry views.', UTC_TIMESTAMP(6)),
(10, 'INV_CATALOG_MANAGE',    'Inventory',    'Manage Product Catalog',     'Create and update product categories and catalog items.', UTC_TIMESTAMP(6)),
(11, 'INV_AUDIT_POST',        'Inventory',    'Post Cycle Audits',          'Record physical stock counts and cycle audit variances.', UTC_TIMESTAMP(6)),
(12, 'INV_ALERT_MANAGE',      'Inventory',    'Manage Stock Alerts',        'Configure per-product low-stock and expiry alert thresholds.', UTC_TIMESTAMP(6)),
(13, 'INV_LOSS_WRITE_OFF',    'Inventory',    'Write Off Shrinkage/Expiry', 'Record expired or damaged stock shrinkage write-offs.', UTC_TIMESTAMP(6)),
(14, 'INV_PRICE_OVERRIDE',    'Inventory',    'Override Retail Price',      'Authorize retail price overrides with price history audit.', UTC_TIMESTAMP(6)),
(15, 'POS_VIEW',              'PointOfSale',  'View Point of Sale',         'Read-only access to POS sales history, utang balances, and summaries.', UTC_TIMESTAMP(6)),
(16, 'POS_CHECKOUT',          'PointOfSale',  'Process Checkout',           'Scan items, hold/recall carts, and complete counter checkouts.', UTC_TIMESTAMP(6)),
(17, 'POS_CREDIT_MANAGE',     'PointOfSale',  'Manage Utang Credit',        'Create credit accounts and record customer utang payments.', UTC_TIMESTAMP(6)),
(18, 'POS_RETURN_PROCESS',    'PointOfSale',  'Process Sales Returns',      'Process customer sales returns and restocking.', UTC_TIMESTAMP(6)),
(19, 'POS_VOID_SALE',         'PointOfSale',  'Void Sales Transactions',    'Void completed sales transactions.', UTC_TIMESTAMP(6)),
(20, 'POS_VAT_CONFIG',        'PointOfSale',  'Configure VAT Settings',     'Update store VAT registration and BIR tax rates.', UTC_TIMESTAMP(6)),
(21, 'ACC_VIEW',              'Accounting',   'View Accounting',            'Read-only access to financial overviews, P&L, sales, and BIR previews.', UTC_TIMESTAMP(6)),
(22, 'ACC_OWNER_DASHBOARD',   'Accounting',   'View Owner Dashboard',       'Access the executive Owner cross-department dashboard.', UTC_TIMESTAMP(6)),
(23, 'ACC_EXPENSE_POST',      'Accounting',   'Post Operating Expenses',    'Record operating expenses in open financial periods.', UTC_TIMESTAMP(6)),
(24, 'ACC_PERIOD_MANAGE',     'Accounting',   'Manage Financial Periods',   'Create and close monthly financial periods.', UTC_TIMESTAMP(6)),
(25, 'ACC_VAT_FILE',          'Accounting',   'File BIR VAT Returns',       'Generate, file, and amend BIR 2550M/2550Q/2551Q returns.', UTC_TIMESTAMP(6)),
(26, 'ACC_TAMPER_AUDIT',      'Accounting',   'Run Receipt Tamper Audit',   'Execute SHA-256 receipt integrity chain audits.', UTC_TIMESTAMP(6)),
(27, 'SYS_USER_MANAGE',       'System',       'Manage User Accounts',       'Create, activate/deactivate, and reset user accounts.', UTC_TIMESTAMP(6)),
(28, 'SYS_PERMISSION_MANAGE', 'System',       'Manage Role Permissions',    'Modify role-to-permission grants in Sys_RolePermissions.', UTC_TIMESTAMP(6));

-- 10. Sys_RolePermissions (7 roles, 73 default grants)
-- Role 1: Manager (25 operational permissions)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(1, 1,  1, 'System', UTC_TIMESTAMP(6)), (1, 2,  1, 'System', UTC_TIMESTAMP(6)), (1, 3,  1, 'System', UTC_TIMESTAMP(6)),
(1, 4,  1, 'System', UTC_TIMESTAMP(6)), (1, 5,  1, 'System', UTC_TIMESTAMP(6)), (1, 6,  1, 'System', UTC_TIMESTAMP(6)),
(1, 7,  1, 'System', UTC_TIMESTAMP(6)), (1, 8,  1, 'System', UTC_TIMESTAMP(6)),
(1, 9,  1, 'System', UTC_TIMESTAMP(6)), (1, 10, 1, 'System', UTC_TIMESTAMP(6)), (1, 11, 1, 'System', UTC_TIMESTAMP(6)),
(1, 12, 1, 'System', UTC_TIMESTAMP(6)), (1, 13, 1, 'System', UTC_TIMESTAMP(6)), (1, 14, 1, 'System', UTC_TIMESTAMP(6)),
(1, 15, 1, 'System', UTC_TIMESTAMP(6)), (1, 16, 1, 'System', UTC_TIMESTAMP(6)), (1, 17, 1, 'System', UTC_TIMESTAMP(6)),
(1, 18, 1, 'System', UTC_TIMESTAMP(6)), (1, 19, 1, 'System', UTC_TIMESTAMP(6)), (1, 20, 1, 'System', UTC_TIMESTAMP(6)),
(1, 21, 1, 'System', UTC_TIMESTAMP(6)), (1, 23, 1, 'System', UTC_TIMESTAMP(6)), (1, 24, 1, 'System', UTC_TIMESTAMP(6)),
(1, 25, 1, 'System', UTC_TIMESTAMP(6)), (1, 26, 1, 'System', UTC_TIMESTAMP(6));

-- Role 2: Owner (5 read-only permissions)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(2, 1,  1, 'System', UTC_TIMESTAMP(6)),
(2, 9,  1, 'System', UTC_TIMESTAMP(6)),
(2, 15, 1, 'System', UTC_TIMESTAMP(6)),
(2, 21, 1, 'System', UTC_TIMESTAMP(6)),
(2, 22, 1, 'System', UTC_TIMESTAMP(6));

-- Role 3: SuperAdmin (27 permissions: all except ACC_OWNER_DASHBOARD)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(3, 1,  1, 'System', UTC_TIMESTAMP(6)), (3, 2,  1, 'System', UTC_TIMESTAMP(6)), (3, 3,  1, 'System', UTC_TIMESTAMP(6)),
(3, 4,  1, 'System', UTC_TIMESTAMP(6)), (3, 5,  1, 'System', UTC_TIMESTAMP(6)), (3, 6,  1, 'System', UTC_TIMESTAMP(6)),
(3, 7,  1, 'System', UTC_TIMESTAMP(6)), (3, 8,  1, 'System', UTC_TIMESTAMP(6)),
(3, 9,  1, 'System', UTC_TIMESTAMP(6)), (3, 10, 1, 'System', UTC_TIMESTAMP(6)), (3, 11, 1, 'System', UTC_TIMESTAMP(6)),
(3, 12, 1, 'System', UTC_TIMESTAMP(6)), (3, 13, 1, 'System', UTC_TIMESTAMP(6)), (3, 14, 1, 'System', UTC_TIMESTAMP(6)),
(3, 15, 1, 'System', UTC_TIMESTAMP(6)), (3, 16, 1, 'System', UTC_TIMESTAMP(6)), (3, 17, 1, 'System', UTC_TIMESTAMP(6)),
(3, 18, 1, 'System', UTC_TIMESTAMP(6)), (3, 19, 1, 'System', UTC_TIMESTAMP(6)), (3, 20, 1, 'System', UTC_TIMESTAMP(6)),
(3, 21, 1, 'System', UTC_TIMESTAMP(6)), (3, 23, 1, 'System', UTC_TIMESTAMP(6)), (3, 24, 1, 'System', UTC_TIMESTAMP(6)),
(3, 25, 1, 'System', UTC_TIMESTAMP(6)), (3, 26, 1, 'System', UTC_TIMESTAMP(6)),
(3, 27, 1, 'System', UTC_TIMESTAMP(6)), (3, 28, 1, 'System', UTC_TIMESTAMP(6));

-- Role 4: ProcurementClerk (4 permissions)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(4, 1, 1, 'System', UTC_TIMESTAMP(6)),
(4, 2, 1, 'System', UTC_TIMESTAMP(6)),
(4, 4, 1, 'System', UTC_TIMESTAMP(6)),
(4, 7, 1, 'System', UTC_TIMESTAMP(6));

-- Role 5: InventoryClerk (4 permissions)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(5, 9,  1, 'System', UTC_TIMESTAMP(6)),
(5, 10, 1, 'System', UTC_TIMESTAMP(6)),
(5, 11, 1, 'System', UTC_TIMESTAMP(6)),
(5, 12, 1, 'System', UTC_TIMESTAMP(6));

-- Role 6: Cashier (3 permissions)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(6, 15, 1, 'System', UTC_TIMESTAMP(6)),
(6, 16, 1, 'System', UTC_TIMESTAMP(6)),
(6, 17, 1, 'System', UTC_TIMESTAMP(6));

-- Role 7: Accountant (5 permissions)
INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt) VALUES
(7, 21, 1, 'System', UTC_TIMESTAMP(6)),
(7, 23, 1, 'System', UTC_TIMESTAMP(6)),
(7, 24, 1, 'System', UTC_TIMESTAMP(6)),
(7, 25, 1, 'System', UTC_TIMESTAMP(6)),
(7, 26, 1, 'System', UTC_TIMESTAMP(6));

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('04_seed.sql', UTC_TIMESTAMP(6));
