DELIMITER $$

DROP TRIGGER IF EXISTS tr_acc_tamper_no_update$$
CREATE TRIGGER tr_acc_tamper_no_update
BEFORE UPDATE ON Acc_TamperAuditLog
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'tamper-audit-immutable';
END$$

DROP TRIGGER IF EXISTS tr_acc_tamper_no_delete$$
CREATE TRIGGER tr_acc_tamper_no_delete
BEFORE DELETE ON Acc_TamperAuditLog
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'tamper-audit-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_receipts_no_update$$
CREATE TRIGGER tr_pos_receipts_no_update
BEFORE UPDATE ON Pos_OfficialReceipts
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-official-receipt-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_receipts_no_delete$$
CREATE TRIGGER tr_pos_receipts_no_delete
BEFORE DELETE ON Pos_OfficialReceipts
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-official-receipt-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_integrity_no_update$$
CREATE TRIGGER tr_pos_integrity_no_update
BEFORE UPDATE ON Pos_ReceiptIntegrity
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-receipt-integrity-immutable';
END$$

DROP TRIGGER IF EXISTS tr_pos_integrity_no_delete$$
CREATE TRIGGER tr_pos_integrity_no_delete
BEFORE DELETE ON Pos_ReceiptIntegrity
FOR EACH ROW
BEGIN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'BIR-receipt-integrity-immutable';
END$$

DELIMITER ;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('03_triggers.sql', UTC_TIMESTAMP(6));
