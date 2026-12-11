Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Enums

Namespace Domain
    ''' <summary>
    ''' Singleton store VAT & BIR registration settings (Pos_VatConfiguration, Id = 1).
    ''' </summary>
    Public NotInheritable Class VatConfiguration
        Public Property Id As Integer
        Public Property IsVatRegistered As Boolean
        Public Property VatRate As Decimal
        Public Property NonVatPercentageTaxRate As Decimal
        Public Property EffectiveFrom As DateTime
        Public Property BusinessTIN As String
        Public Property BusinessName As String = String.Empty
        Public Property BusinessAddress As String
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    ''' <summary>
    ''' Customer utang store credit account (Pos_CreditAccounts).
    ''' </summary>
    Public NotInheritable Class CreditAccount
        Public Property Id As Integer
        Public Property CustomerName As String = String.Empty
        Public Property Phone As String
        Public Property Address As String
        Public Property CurrentBalance As Decimal
        Public Property TotalCreditExtended As Decimal
        Public Property TotalPaymentsReceived As Decimal
        Public Property IsBlocked As Boolean
        Public Property LastTransactionDate As DateTime?
        Public Property Notes As String
        Public Property IsDeleted As Boolean
        Public Property DeletedBy As String
        Public Property DeletedAt As DateTime?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
    End Class

    ''' <summary>
    ''' Append-only non-credit customer utang settlement record (Pos_CreditPayments).
    ''' </summary>
    Public NotInheritable Class CreditPayment
        Public Property Id As Integer
        Public Property CreditAccountId As Integer
        Public Property ShiftId As Integer?
        Public Property PaymentAmount As Decimal
        Public Property PaymentDate As DateTime
        Public Property PaymentMethod As PaymentMethod
        Public Property Notes As String
        Public Property ReceivedBy As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    ''' <summary>
    ''' Counter sale transaction header (Pos_SalesTransactions).
    ''' </summary>
    Public NotInheritable Class SalesTransaction
        Public Property Id As Integer
        Public Property TransactionNumber As String = String.Empty
        Public Property TerminalId As String = String.Empty
        Public Property ShiftId As Integer?
        Public Property PaymentIntentId As Integer?
        Public Property TransactionDate As DateTime
        Public Property CustomerName As String
        Public Property PaymentMethod As PaymentMethod
        Public Property SubTotal As Decimal
        Public Property DiscountAmount As Decimal
        Public Property VatAmount As Decimal
        Public Property TotalAmount As Decimal
        Public Property AmountTendered As Decimal
        Public Property ChangeAmount As Decimal
        Public Property VatableSales As Decimal
        Public Property VatExemptSales As Decimal
        Public Property ZeroRatedSales As Decimal
        Public Property VatRateSnapshot As Decimal
        Public Property IsVatRegisteredSnapshot As Boolean
        Public Property IsVoided As Boolean
        Public Property VoidReason As String
        Public Property CreditAccountId As Integer?
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
        Public Property ModifiedBy As String
        Public Property ModifiedAt As DateTime?
        Public Property RowVersion As ULong
        Public Property Lines As IReadOnlyList(Of SalesTransactionLine) = Array.Empty(Of SalesTransactionLine)()
    End Class

    ''' <summary>
    ''' Append-only line item belonging to a POS sales transaction (Pos_SalesTransactionLines).
    ''' </summary>
    Public NotInheritable Class SalesTransactionLine
        Public Property Id As Integer
        Public Property TransactionId As Integer
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property Quantity As Integer
        Public Property UnitPrice As Decimal
        Public Property DiscountAmount As Decimal
        Public Property LineTotal As Decimal
        Public Property Treatment As VatTreatment
        Public Property VatableAmount As Decimal
        Public Property VatExemptAmount As Decimal
        Public Property ZeroRatedAmount As Decimal
        Public Property OutputVat As Decimal
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    ''' <summary>
    ''' Append-only manager-authorized customer sales return record (Pos_SalesReturns).
    ''' </summary>
    Public NotInheritable Class SalesReturn
        Public Property Id As Integer
        Public Property OriginalTransactionId As Integer
        Public Property ShiftId As Integer?
        Public Property ReturnDate As DateTime
        Public Property ProductId As Integer
        Public Property ProductName As String = String.Empty
        Public Property QuantityReturned As Integer
        Public Property UnitPrice As Decimal
        Public Property RefundAmount As Decimal
        Public Property RefundPaymentMethod As PaymentMethod?
        Public Property GlCostRestored As Decimal
        Public Property Reason As String = String.Empty
        Public Property IsRestocked As Boolean
        Public Property AuthorizedBy As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    ''' <summary>
    ''' Trigger-immutable BIR Official Receipt snapshot (Pos_OfficialReceipts).
    ''' </summary>
    Public NotInheritable Class OfficialReceipt
        Public Property Id As Integer
        Public Property TransactionId As Integer
        Public Property ReceiptNumber As String = String.Empty
        Public Property BusinessName As String = String.Empty
        Public Property BusinessAddress As String
        Public Property BusinessTIN As String
        Public Property IssueDate As DateTime
        Public Property TotalAmount As Decimal
        Public Property VatAmount As Decimal
        Public Property IsVatRegistered As Boolean
        Public Property IntegrityHash As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    ''' <summary>
    ''' Trigger-immutable SHA-256 hash-chain record for an Official Receipt (Pos_ReceiptIntegrity).
    ''' </summary>
    Public NotInheritable Class ReceiptIntegrity
        Public Property Id As Integer
        Public Property ReceiptId As Integer
        Public Property IntegrityHash As String = String.Empty
        Public Property PreviousHash As String = String.Empty
        Public Property RetentionExpiresAt As DateTime
        Public Property CanonicalPayload As String = String.Empty
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAt As DateTime
    End Class

    ''' <summary>
    ''' Cashier shift cash-drawer accountability session (Pos_CashierShifts).
    ''' </summary>
    Public NotInheritable Class CashierShift
        Public Property Id As Integer
        Public Property TerminalId As String = String.Empty
        Public Property CashierUserId As Integer
        Public Property CashierUsername As String = String.Empty
        Public Property Status As CashierShiftStatus
        Public Property OpeningFloat As Decimal
        Public Property ExpectedCash As Decimal?
        Public Property ClosingFloat As Decimal?
        Public Property CashVariance As Decimal?
        Public Property OpenedAtUtc As DateTime
        Public Property ClosedAtUtc As DateTime?
        Public Property ClosedByUserId As Integer?
        Public Property ClosedByUsername As String
        Public Property Notes As String
        Public Property RowVersion As ULong
    End Class

    ''' <summary>
    ''' Lock-free e-wallet / QRPh payment intent lifecycle record (Pos_PaymentIntents).
    ''' </summary>
    Public NotInheritable Class PaymentIntent
        Public Property Id As Integer
        Public Property TerminalId As String = String.Empty
        Public Property ShiftId As Integer
        Public Property PaymentMethod As PaymentMethod
        Public Property Amount As Decimal
        Public Property CartSnapshotJson As String = String.Empty
        Public Property GatewayProvider As String = "Xendit"
        Public Property GatewaySessionId As String
        Public Property CheckoutUrl As String
        Public Property GatewayReferenceNumber As String
        Public Property Status As PaymentIntentStatus
        Public Property ExpiresAt As DateTime
        Public Property CreatedBy As String = String.Empty
        Public Property CreatedAtUtc As DateTime
        Public Property RefundPaymentMethod As PaymentMethod?
        Public Property RefundShiftId As Integer?
        Public Property VoidSalesTransactionId As Integer?
        Public Property VoidReason As String
        Public Property AuthorizedBy As String
        Public Property OverrideReason As String
        Public Property CancelledAt As DateTime?
        Public Property RowVersion As ULong
    End Class
End Namespace
