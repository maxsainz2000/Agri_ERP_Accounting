Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance

Namespace Domain
    Public Class FinancialPeriod
        Public Property Id As Integer
        Public Property PeriodType As String = "Monthly"
        Public Property StartDate As DateTime
        Public Property EndDate As DateTime
        Public Property IsClosed As Boolean
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    Public Class ExpenseRecord
        Public Property Id As Integer
        Public Property RecordDate As DateTime
        Public Property Category As String = String.Empty
        Public Property Description As String = String.Empty
        Public Property Amount As Decimal
        Public Property SourceApp As String = String.Empty
        Public Property SourceReferenceId As Integer?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    Public Class VatReturn
        Public Property Id As Integer
        Public Property Year As Integer
        Public Property Period As Integer
        Public Property PeriodType As VatReturnPeriodType
        Public Property FormType As BirFormType
        Public Property AmendmentNumber As Integer
        Public Property TotalVatableSales As Decimal
        Public Property TotalVatExemptSales As Decimal
        Public Property TotalZeroRatedSales As Decimal
        Public Property TotalOutputVat As Decimal
        Public Property TotalVatablePurchases As Decimal
        Public Property TotalInputVat As Decimal
        Public Property VatPayable As Decimal
        Public Property FilingStatus As VatFilingStatus
        Public Property FiledAt As DateTime?
        Public Property FiledBy As String
        Public Property ExternalFilingReference As String
        Public Property GeneratedAt As DateTime
        Public Property IsVatRegisteredSnapshot As Boolean
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
        Public Property TotalLineCount As Integer
        Public Property MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal) = Array.Empty(Of VatReturnMonthSubtotal)()
        Public Property Lines As IReadOnlyList(Of VatReturnLine) = Array.Empty(Of VatReturnLine)()
    End Class

    Public Class VatReturnLine
        Public Property Id As Integer
        Public Property VatReturnId As Integer
        Public Property SourceModule As String = String.Empty
        Public Property SourceTable As String = String.Empty
        Public Property SourceRowId As Long
        Public Property TransactionDate As DateTime
        Public Property VatableAmount As Decimal
        Public Property VatExemptAmount As Decimal
        Public Property ZeroRatedAmount As Decimal
        Public Property OutputVat As Decimal
        Public Property InputVat As Decimal
        Public Property Treatment As VatTreatment
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
    End Class

    Public Class TamperAuditLogEntry
        Public Property Id As Long
        Public Property DetectedAt As DateTime
        Public Property ReceiptId As Long
        Public Property ReceiptNumber As String = String.Empty
        Public Property TamperKind As String = String.Empty
        Public Property DetectedByService As String = String.Empty
        Public Property ExpectedValue As String
        Public Property ActualValue As String
        Public Property AdditionalContextJson As String
        Public Property SourceApp As String = String.Empty
        Public Property MachineName As String = String.Empty
        Public Property OperatingUser As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property CreatedBy As String = String.Empty
    End Class

    Public Class VatConfigurationSnapshot
        Public Property Id As Integer
        Public Property IsVatRegistered As Boolean
        Public Property VatRate As Decimal
        Public Property NonVatPercentageTaxRate As Decimal
        Public Property EffectiveFrom As DateTime
        Public Property BusinessTIN As String
        Public Property BusinessName As String
        Public Property BusinessAddress As String
        Public Property RowVersion As ULong
    End Class

    Public Class ReceiptChainLineRow
        Public Property TransactionId As Integer
        Public Property ProductId As Integer
        Public Property Quantity As Integer
        Public Property UnitPrice As Decimal
        Public Property LineTotal As Decimal
    End Class

    Public Class ReceiptChainRow
        Public Property ReceiptId As Long
        Public Property TransactionId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property BusinessTIN As String
        Public Property IssueDate As DateTime
        Public Property TotalAmount As Decimal
        Public Property VatAmount As Decimal
        Public Property ReceiptIntegrityHash As String = String.Empty
        Public Property HasIntegrityRecord As Boolean
        Public Property StoredIntegrityHash As String = String.Empty
        Public Property PreviousHash As String = String.Empty
        Public Property StoredCanonicalPayload As String = String.Empty
        Public Property Lines As IReadOnlyList(Of ReceiptChainLineRow) = Array.Empty(Of ReceiptChainLineRow)()
    End Class

    Public Class ChartOfAccount
        Public Property Id As Integer
        Public Property AccountCode As String = String.Empty
        Public Property AccountName As String = String.Empty
        Public Property AccountType As GlAccountType
        Public Property NormalBalance As GlNormalBalance
        Public Property CashFlowCategory As GlCashFlowCategory
        Public Property IsSystem As Boolean
        Public Property AllowManualEntry As Boolean = True
        Public Property IsActive As Boolean = True
        Public Property CreatedAt As DateTime
        Public Property UpdatedAt As DateTime?
    End Class

    Public Class JournalEntry
        Public Property Id As Integer
        Public Property JournalNumber As String = String.Empty
        Public Property EntryType As JournalEntryType
        Public Property SourceApp As String = String.Empty
        Public Property SourceReference As String = String.Empty
        Public Property PeriodId As Integer
        Public Property EntryDateUtc As DateTime
        Public Property Description As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property TotalDebit As Decimal
        Public Property TotalCredit As Decimal
        Public Property ReversedJournalEntryId As Integer?
        Public Property IsReversed As Boolean
        Public Property Lines As IReadOnlyList(Of JournalEntryLine) = Array.Empty(Of JournalEntryLine)()
    End Class

    Public Class JournalEntryLine
        Public Property Id As Integer
        Public Property JournalEntryId As Integer
        Public Property AccountCode As String = String.Empty
        Public Property AccountName As String = String.Empty
        Public Property Debit As Decimal
        Public Property Credit As Decimal
        Public Property LineMemo As String
    End Class
End Namespace
