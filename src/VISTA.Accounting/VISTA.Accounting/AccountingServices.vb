Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Accounting.Services

Public NotInheritable Class AccountingServices
    Public ReadOnly Property Dashboard As FinancialDashboardService
    Public ReadOnly Property IncomeStatement As IncomeStatementService
    Public ReadOnly Property VatReporting As VatReportingService
    Public ReadOnly Property TamperAudit As ReceiptChainAuditService
    Public ReadOnly Property UserAdmin As UserAdministrationService
    Public ReadOnly Property GeneralLedger As GeneralLedgerService
    Public ReadOnly Property FinancialStatements As FinancialStatementsService
    Public ReadOnly Property Notifications As AccountingNotificationQueryService
    Public ReadOnly Property VatSettings As AccountingVatSettingsService
    Public ReadOnly Property ActivityLogQuery As ActivityLogQueryService
    Public ReadOnly Property DatabaseBackup As DatabaseBackupService

    Public Sub New(
        dashboard As FinancialDashboardService,
        incomeStatement As IncomeStatementService,
        vatReporting As VatReportingService,
        tamperAudit As ReceiptChainAuditService,
        userAdmin As UserAdministrationService,
        Optional generalLedger As GeneralLedgerService = Nothing,
        Optional financialStatements As FinancialStatementsService = Nothing,
        Optional notifications As AccountingNotificationQueryService = Nothing,
        Optional vatSettings As AccountingVatSettingsService = Nothing,
        Optional activityLogQuery As ActivityLogQueryService = Nothing,
        Optional databaseBackup As DatabaseBackupService = Nothing)

        Me.Dashboard = dashboard
        Me.IncomeStatement = incomeStatement
        Me.VatReporting = vatReporting
        Me.TamperAudit = tamperAudit
        Me.UserAdmin = userAdmin
        Me.GeneralLedger = generalLedger
        Me.FinancialStatements = financialStatements
        Me.Notifications = notifications
        Me.VatSettings = vatSettings
        Me.ActivityLogQuery = activityLogQuery
        Me.DatabaseBackup = databaseBackup
    End Sub
End Class
