-- 07_activity_logs.sql — Cross-app append-only Sys_ActivityLogs, Accountant POS_VAT_CONFIG grant, and Accounting backup SHOW VIEW grants.
-- Token placeholders (__VISTA_PUR_USER__, __VISTA_INV_USER__, __VISTA_POS_USER__, __VISTA_ACC_USER__) are replaced in-memory by scripts/provision_db.ps1.

DELIMITER $$

BEGIN NOT ATOMIC
    IF '__VISTA_PUR_USER__' IN ('', CONCAT('__VISTA_', 'PUR_USER__'))
       OR '__VISTA_INV_USER__' IN ('', CONCAT('__VISTA_', 'INV_USER__'))
       OR '__VISTA_POS_USER__' IN ('', CONCAT('__VISTA_', 'POS_USER__'))
       OR '__VISTA_ACC_USER__' IN ('', CONCAT('__VISTA_', 'ACC_USER__')) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Unreplaced __VISTA_*_USER__ token in 07_activity_logs.sql. Run scripts/provision_db.ps1.';
    END IF;
END$$

DELIMITER ;

-- ============================================================================
-- 1. Sys_ActivityLogs Table
-- ============================================================================

CREATE TABLE IF NOT EXISTS Sys_ActivityLogs (
    Id BIGINT NOT NULL AUTO_INCREMENT,
    OccurredAt DATETIME(6) NOT NULL,
    SourceApp VARCHAR(32) NOT NULL,
    UserId INT NULL,
    Username VARCHAR(64) NOT NULL,
    UserRole INT NULL,
    ActionType VARCHAR(64) NOT NULL,
    EntityType VARCHAR(64) NULL,
    EntityId VARCHAR(64) NULL,
    Summary VARCHAR(500) NOT NULL,
    MachineName VARCHAR(128) NOT NULL,
    IsSuccess TINYINT(1) NOT NULL DEFAULT 1,
    PRIMARY KEY (Id),
    KEY IX_Sys_ActivityLogs_OccurredAt (OccurredAt DESC, Id DESC),
    KEY IX_Sys_ActivityLogs_SourceAction (SourceApp, ActionType, OccurredAt DESC)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- === TRIGGERS START ===
DELIMITER $$

DROP TRIGGER IF EXISTS trg_Sys_ActivityLogs_NoUpdate$$
CREATE TRIGGER trg_Sys_ActivityLogs_NoUpdate
BEFORE UPDATE ON Sys_ActivityLogs
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Sys_ActivityLogs is append-only; UPDATE is prohibited.';
END$$

DROP TRIGGER IF EXISTS trg_Sys_ActivityLogs_NoDelete$$
CREATE TRIGGER trg_Sys_ActivityLogs_NoDelete
BEFORE DELETE ON Sys_ActivityLogs
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Sys_ActivityLogs is append-only; DELETE is prohibited.';
END$$

DELIMITER ;
-- === TRIGGERS END ===

-- ============================================================================
-- 2. Accountant POS_VAT_CONFIG Permission Seed
-- ============================================================================

INSERT IGNORE INTO Sys_RolePermissions (Role, PermissionId, IsAllowed, ModifiedBy, ModifiedAt)
SELECT 7, Id, 1, 'System', UTC_TIMESTAMP(6)
FROM Sys_Permissions
WHERE PermissionCode = 'POS_VAT_CONFIG';

-- === GRANTS START ===
GRANT INSERT ON Sys_ActivityLogs TO '__VISTA_PUR_USER__'@'%';
GRANT INSERT ON Sys_ActivityLogs TO '__VISTA_INV_USER__'@'%';
GRANT INSERT ON Sys_ActivityLogs TO '__VISTA_POS_USER__'@'%';
GRANT INSERT ON Sys_ActivityLogs TO '__VISTA_ACC_USER__'@'%';
GRANT SELECT ON Sys_ActivityLogs TO '__VISTA_ACC_USER__'@'%';

GRANT SELECT, UPDATE ON Pos_VatConfiguration TO '__VISTA_ACC_USER__'@'%';
GRANT SHOW VIEW ON v_CurrentStock TO '__VISTA_ACC_USER__'@'%';
GRANT SHOW VIEW ON v_ProductCatalog TO '__VISTA_ACC_USER__'@'%';
GRANT SHOW VIEW ON v_InventoryValuation TO '__VISTA_ACC_USER__'@'%';
-- === GRANTS END ===

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('07_activity_logs.sql', UTC_TIMESTAMP(6));
FLUSH PRIVILEGES;
