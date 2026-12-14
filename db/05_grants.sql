DELIMITER $$

BEGIN NOT ATOMIC
    IF '__VISTA_PUR_USER__' IN ('', CONCAT('__VISTA_', 'PUR_USER__'))
       OR '__VISTA_INV_USER__' IN ('', CONCAT('__VISTA_', 'INV_USER__'))
       OR '__VISTA_POS_USER__' IN ('', CONCAT('__VISTA_', 'POS_USER__'))
       OR '__VISTA_ACC_USER__' IN ('', CONCAT('__VISTA_', 'ACC_USER__'))
       OR '__VISTA_PUR_PWD__' IN ('', CONCAT('__VISTA_', 'PUR_PWD__'))
       OR '__VISTA_INV_PWD__' IN ('', CONCAT('__VISTA_', 'INV_PWD__'))
       OR '__VISTA_POS_PWD__' IN ('', CONCAT('__VISTA_', 'POS_PWD__'))
       OR '__VISTA_ACC_PWD__' IN ('', CONCAT('__VISTA_', 'ACC_PWD__'))
    THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Unreplaced __VISTA_*__ tokens in db/05_grants.sql; run scripts/provision_db.ps1.';
    END IF;
END$$

DELIMITER ;

DROP USER IF EXISTS ''@'localhost', ''@'127.0.0.1';

CREATE USER IF NOT EXISTS '__VISTA_PUR_USER__'@'%' IDENTIFIED BY '__VISTA_PUR_PWD__';
ALTER USER '__VISTA_PUR_USER__'@'%' IDENTIFIED BY '__VISTA_PUR_PWD__';
CREATE USER IF NOT EXISTS '__VISTA_INV_USER__'@'%' IDENTIFIED BY '__VISTA_INV_PWD__';
ALTER USER '__VISTA_INV_USER__'@'%' IDENTIFIED BY '__VISTA_INV_PWD__';
CREATE USER IF NOT EXISTS '__VISTA_POS_USER__'@'%' IDENTIFIED BY '__VISTA_POS_PWD__';
ALTER USER '__VISTA_POS_USER__'@'%' IDENTIFIED BY '__VISTA_POS_PWD__';
CREATE USER IF NOT EXISTS '__VISTA_ACC_USER__'@'%' IDENTIFIED BY '__VISTA_ACC_PWD__';
ALTER USER '__VISTA_ACC_USER__'@'%' IDENTIFIED BY '__VISTA_ACC_PWD__';

-- 1. VISTA.Procurement (__VISTA_PUR_USER__)
GRANT SELECT, INSERT, UPDATE ON Pur_Vendors TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_VendorProducts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_ReorderConfigs TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_ReorderSuggestions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_PurchaseOrders TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE ON Pur_PurchaseOrderLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_AccountsPayable TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_PriceChangeAlerts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pur_OrderSequences TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Pur_GoodsReceipts TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Pur_GoodsReceiptLines TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, UPDATE ON Inv_Products TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Inv_ProductCategories TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockBatches TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockMovements TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT, INSERT ON Inv_ProductPriceHistory TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Pos_VatConfiguration TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Acc_FinancialPeriods TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Acc_VatReturns TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON v_CurrentStock TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Sys_RolePermissions TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_PUR_USER__'@'%';
GRANT SELECT ON Sys_UserAccounts TO '__VISTA_PUR_USER__'@'%';
GRANT UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)
    ON Sys_UserAccounts TO '__VISTA_PUR_USER__'@'%';

-- 2. VISTA.Inventory (__VISTA_INV_USER__)
GRANT SELECT, INSERT, UPDATE ON Inv_ProductCategories TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Inv_Products TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Inv_StockBatches TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Inv_StockAlertConfigs TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockMovements TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_ShrinkageRecords TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockAuditRecords TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Inv_ProductPriceHistory TO '__VISTA_INV_USER__'@'%';
GRANT SELECT, INSERT ON Acc_ExpenseRecords TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Inv_SaleCogs TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactions TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactionLines TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_SalesReturns TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Pos_VatConfiguration TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Acc_FinancialPeriods TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON v_CurrentStock TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON v_ProductCatalog TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON v_InventoryValuation TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Sys_RolePermissions TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_INV_USER__'@'%';
GRANT SELECT ON Sys_UserAccounts TO '__VISTA_INV_USER__'@'%';
GRANT UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)
    ON Sys_UserAccounts TO '__VISTA_INV_USER__'@'%';

-- 3. VISTA.PointOfSale (__VISTA_POS_USER__)
GRANT SELECT, INSERT, UPDATE ON Pos_CreditAccounts TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, UPDATE ON Pos_VatConfiguration TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, UPDATE ON Pos_ReceiptSequence TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pos_TransactionSequences TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, UPDATE ON Inv_StockBatches TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Pos_SalesTransactions TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_SalesTransactionLines TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_CreditPayments TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_SalesReturns TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_OfficialReceipts TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Pos_ReceiptIntegrity TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Inv_StockMovements TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Inv_SaleCogs TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Acc_RevenueRecords TO '__VISTA_POS_USER__'@'%';
GRANT SELECT, INSERT ON Acc_TamperAuditLog TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Inv_Products TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Inv_ProductCategories TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Acc_FinancialPeriods TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Acc_VatReturns TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON v_ProductCatalog TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Sys_RolePermissions TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_POS_USER__'@'%';
GRANT SELECT ON Sys_UserAccounts TO '__VISTA_POS_USER__'@'%';
GRANT UPDATE (PasswordHash, FailedLoginAttempts, LockedUntil, LastPasswordChangeAt, ModifiedAt, RowVersion)
    ON Sys_UserAccounts TO '__VISTA_POS_USER__'@'%';

-- 4. VISTA.Accounting (__VISTA_ACC_USER__ — Option A SuperAdmin host)
GRANT SELECT ON Pur_Vendors TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_VendorProducts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_ReorderConfigs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_ReorderSuggestions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_PurchaseOrders TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_PurchaseOrderLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_GoodsReceipts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_GoodsReceiptLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_AccountsPayable TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_PriceChangeAlerts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pur_OrderSequences TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_ProductCategories TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_Products TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_ProductPriceHistory TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockAlertConfigs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockBatches TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockMovements TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_SaleCogs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_ShrinkageRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Inv_StockAuditRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_CreditAccounts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_CreditPayments TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, UPDATE ON Pos_VatConfiguration TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_ReceiptSequence TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_TransactionSequences TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_SalesTransactionLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_SalesReturns TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_OfficialReceipts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Pos_ReceiptIntegrity TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_FinancialPeriods TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Acc_VatReturns TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE ON Acc_VatReturnLines TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT ON Acc_ExpenseRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT ON Acc_TamperAuditLog TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Acc_RevenueRecords TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, SHOW VIEW ON v_CurrentStock TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, SHOW VIEW ON v_ProductCatalog TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, SHOW VIEW ON v_InventoryValuation TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Sys_Permissions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Sys_RolePermissions TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT, INSERT, UPDATE ON Sys_UserAccounts TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON __SchemaMigrations TO '__VISTA_ACC_USER__'@'%';

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('05_grants.sql', UTC_TIMESTAMP(6));
FLUSH PRIVILEGES;
