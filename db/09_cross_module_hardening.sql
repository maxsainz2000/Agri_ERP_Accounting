-- 09_cross_module_hardening.sql — Wave 2 additive columns & index (zero new tables/triggers/grants).

ALTER TABLE Acc_VatReturns
    ADD COLUMN IF NOT EXISTS ExternalFilingReference VARCHAR(128) NULL;

ALTER TABLE Pur_GoodsReceiptLines
    ADD COLUMN IF NOT EXISTS SupplierLotNumber VARCHAR(64) NULL;

ALTER TABLE Inv_StockBatches
    ADD COLUMN IF NOT EXISTS SupplierLotNumber VARCHAR(64) NULL;

ALTER TABLE Acc_JournalEntries
    ADD COLUMN IF NOT EXISTS ReversedJournalEntryId INT NULL;

DELIMITER $$

BEGIN NOT ATOMIC
    IF NOT EXISTS (
        SELECT 1
        FROM INFORMATION_SCHEMA.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Acc_JournalEntries'
          AND INDEX_NAME = 'IX_Acc_JournalEntries_ReversedJournalEntryId'
    ) THEN
        CREATE INDEX IX_Acc_JournalEntries_ReversedJournalEntryId
            ON Acc_JournalEntries (ReversedJournalEntryId);
    END IF;
END$$

DELIMITER ;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('09_cross_module_hardening.sql', UTC_TIMESTAMP(6));
