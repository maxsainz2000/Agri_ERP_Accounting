Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Security
    ''' <summary>
    ''' Canonical 34 RBAC permission codes matching Sys_Permissions.PermissionCode.
    ''' </summary>
    Public NotInheritable Class PermissionCodes
        ' Procurement (8)
        Public Const PUR_VIEW As String = "PUR_VIEW"
        Public Const PUR_PO_DRAFT As String = "PUR_PO_DRAFT"
        Public Const PUR_PO_APPROVE As String = "PUR_PO_APPROVE"
        Public Const PUR_GOODS_RECEIVE As String = "PUR_GOODS_RECEIVE"
        Public Const PUR_AP_PAY As String = "PUR_AP_PAY"
        Public Const PUR_VENDOR_MANAGE As String = "PUR_VENDOR_MANAGE"
        Public Const PUR_REORDER_GENERATE As String = "PUR_REORDER_GENERATE"
        Public Const PUR_REORDER_MANAGE As String = "PUR_REORDER_MANAGE"

        ' Inventory (6)
        Public Const INV_VIEW As String = "INV_VIEW"
        Public Const INV_CATALOG_MANAGE As String = "INV_CATALOG_MANAGE"
        Public Const INV_AUDIT_POST As String = "INV_AUDIT_POST"
        Public Const INV_ALERT_MANAGE As String = "INV_ALERT_MANAGE"
        Public Const INV_LOSS_WRITE_OFF As String = "INV_LOSS_WRITE_OFF"
        Public Const INV_PRICE_OVERRIDE As String = "INV_PRICE_OVERRIDE"

        ' Point of Sale (6)
        Public Const POS_VIEW As String = "POS_VIEW"
        Public Const POS_CHECKOUT As String = "POS_CHECKOUT"
        Public Const POS_CREDIT_MANAGE As String = "POS_CREDIT_MANAGE"
        Public Const POS_RETURN_PROCESS As String = "POS_RETURN_PROCESS"
        Public Const POS_VOID_SALE As String = "POS_VOID_SALE"
        Public Const POS_VAT_CONFIG As String = "POS_VAT_CONFIG"
        Public Const POS_SHIFT_OPERATE As String = "POS_SHIFT_OPERATE"
        Public Const POS_SHIFT_OVERRIDE As String = "POS_SHIFT_OVERRIDE"

        ' Accounting (10)
        Public Const ACC_VIEW As String = "ACC_VIEW"
        Public Const ACC_OWNER_DASHBOARD As String = "ACC_OWNER_DASHBOARD"
        Public Const ACC_EXPENSE_POST As String = "ACC_EXPENSE_POST"
        Public Const ACC_PERIOD_MANAGE As String = "ACC_PERIOD_MANAGE"
        Public Const ACC_VAT_FILE As String = "ACC_VAT_FILE"
        Public Const ACC_TAMPER_AUDIT As String = "ACC_TAMPER_AUDIT"
        Public Const ACC_GL_POST As String = "ACC_GL_POST"
        Public Const ACC_COA_MANAGE As String = "ACC_COA_MANAGE"
        Public Const ACC_OPENING_POST As String = "ACC_OPENING_POST"
        Public Const ACC_YEAR_CLOSE As String = "ACC_YEAR_CLOSE"

        ' System / SuperAdmin (2)
        Public Const SYS_USER_MANAGE As String = "SYS_USER_MANAGE"
        Public Const SYS_PERMISSION_MANAGE As String = "SYS_PERMISSION_MANAGE"

        Public Shared ReadOnly AllCodes As IReadOnlyList(Of String) = New String() {
            PUR_VIEW, PUR_PO_DRAFT, PUR_PO_APPROVE, PUR_GOODS_RECEIVE,
            PUR_AP_PAY, PUR_VENDOR_MANAGE, PUR_REORDER_GENERATE, PUR_REORDER_MANAGE,
            INV_VIEW, INV_CATALOG_MANAGE, INV_AUDIT_POST, INV_ALERT_MANAGE,
            INV_LOSS_WRITE_OFF, INV_PRICE_OVERRIDE,
            POS_VIEW, POS_CHECKOUT, POS_CREDIT_MANAGE, POS_RETURN_PROCESS,
            POS_VOID_SALE, POS_VAT_CONFIG, POS_SHIFT_OPERATE, POS_SHIFT_OVERRIDE,
            ACC_VIEW, ACC_OWNER_DASHBOARD, ACC_EXPENSE_POST, ACC_PERIOD_MANAGE,
            ACC_VAT_FILE, ACC_TAMPER_AUDIT, ACC_GL_POST, ACC_COA_MANAGE,
            ACC_OPENING_POST, ACC_YEAR_CLOSE,
            SYS_USER_MANAGE, SYS_PERMISSION_MANAGE
        }

        Private Sub New()
        End Sub
    End Class
End Namespace
