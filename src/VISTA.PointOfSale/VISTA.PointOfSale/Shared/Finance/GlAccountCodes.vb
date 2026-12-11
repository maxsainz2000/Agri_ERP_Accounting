Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Finance
    ''' <summary>
    ''' Canonical Chart of Accounts codes matching Acc_ChartOfAccounts system accounts.
    ''' </summary>
    Public NotInheritable Class GlAccountCodes
        Public Const CashOnHand As String = "1010"
        Public Const CashInBank As String = "1020"
        Public Const EWalletClearing As String = "1030"
        Public Const AccountsReceivable As String = "1120"
        Public Const InputVat As String = "1150"
        Public Const ExcessInputVatCarryover As String = "1155"
        Public Const Inventory As String = "1200"
        Public Const StoreEquipment As String = "1510"
        Public Const AccumulatedDepreciation As String = "1590"
        Public Const AccountsPayable As String = "2010"
        Public Const AccruedExpenses As String = "2020"
        Public Const OutputVat As String = "2110"
        Public Const PercentageTaxPayable As String = "2120"
        Public Const VatPayable As String = "2130"
        Public Const UnreconciledEWalletLiability As String = "2190"
        Public Const OwnersCapital As String = "3010"
        Public Const RetainedEarnings As String = "3020"
        Public Const SalesRevenue As String = "4010"
        Public Const SalesReturns As String = "4020"
        Public Const CostOfGoodsSold As String = "5010"
        Public Const ShrinkageExpense As String = "5020"
        Public Const AuditVariance As String = "5030"
        Public Const OperatingExpenses As String = "6010"
        Public Const PercentageTaxExpense As String = "6070"
        Public Const CashShortOver As String = "6080"

        Public Shared ReadOnly AllSystemCodes As IReadOnlyList(Of String) = New String() {
            CashOnHand, CashInBank, EWalletClearing, AccountsReceivable,
            InputVat, ExcessInputVatCarryover, Inventory, StoreEquipment, AccumulatedDepreciation,
            AccountsPayable, AccruedExpenses, OutputVat, PercentageTaxPayable, VatPayable, UnreconciledEWalletLiability,
            OwnersCapital, RetainedEarnings,
            SalesRevenue, SalesReturns,
            CostOfGoodsSold, ShrinkageExpense, AuditVariance, OperatingExpenses, PercentageTaxExpense, CashShortOver
        }

        Public Shared ReadOnly SubLedgerControlCodes As IReadOnlyList(Of String) = New String() {
            AccountsReceivable, Inventory, AccountsPayable
        }

        Public Shared Function IsSubLedgerControlAccount(accountCode As String) As Boolean
            If String.IsNullOrWhiteSpace(accountCode) Then
                Return False
            End If
            Dim trimmed As String = accountCode.Trim()
            Return String.Equals(trimmed, AccountsReceivable, StringComparison.Ordinal) OrElse
                   String.Equals(trimmed, Inventory, StringComparison.Ordinal) OrElse
                   String.Equals(trimmed, AccountsPayable, StringComparison.Ordinal)
        End Function
    End Class
End Namespace
