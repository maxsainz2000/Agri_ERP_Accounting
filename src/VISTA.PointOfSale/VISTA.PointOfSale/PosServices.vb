Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Services
Imports VISTA.Shared.Security

''' <summary>
''' Composition container bundling TerminalId, POS services, authentication, and receipt printer.
''' </summary>
Public NotInheritable Class PosServices
    Public ReadOnly Property TerminalId As String
    Public ReadOnly Property Checkout As CheckoutService
    Public ReadOnly Property Credit As CreditManagementService
    Public ReadOnly Property SalesReturn As SalesReturnService
    Public ReadOnly Property VoidTransaction As VoidTransactionService
    Public ReadOnly Property ReceiptIntegrity As ReceiptIntegrityService
    Public ReadOnly Property DailySummary As DailySummaryService
    Public ReadOnly Property VatSettings As VatSettingsService
    Public ReadOnly Property CashierShift As CashierShiftService
    Public ReadOnly Property PaymentIntent As PaymentIntentService
    Public ReadOnly Property Notifications As PosNotificationQueryService
    Public ReadOnly Property Auth As AuthenticationService
    Public ReadOnly Property Printer As WinFormsReceiptPrinter

    Public Sub New(
        terminalId As String,
        checkout As CheckoutService,
        credit As CreditManagementService,
        salesReturn As SalesReturnService,
        voidTransaction As VoidTransactionService,
        receiptIntegrity As ReceiptIntegrityService,
        dailySummary As DailySummaryService,
        vatSettings As VatSettingsService,
        cashierShift As CashierShiftService,
        auth As AuthenticationService,
        printer As WinFormsReceiptPrinter,
        Optional paymentIntent As PaymentIntentService = Nothing,
        Optional notifications As PosNotificationQueryService = Nothing)

        If String.IsNullOrWhiteSpace(terminalId) Then Throw New ArgumentException("TerminalId is required.", NameOf(terminalId))
        If checkout Is Nothing Then Throw New ArgumentNullException(NameOf(checkout))
        If credit Is Nothing Then Throw New ArgumentNullException(NameOf(credit))
        If salesReturn Is Nothing Then Throw New ArgumentNullException(NameOf(salesReturn))
        If voidTransaction Is Nothing Then Throw New ArgumentNullException(NameOf(voidTransaction))
        If receiptIntegrity Is Nothing Then Throw New ArgumentNullException(NameOf(receiptIntegrity))
        If dailySummary Is Nothing Then Throw New ArgumentNullException(NameOf(dailySummary))
        If vatSettings Is Nothing Then Throw New ArgumentNullException(NameOf(vatSettings))
        If cashierShift Is Nothing Then Throw New ArgumentNullException(NameOf(cashierShift))
        If auth Is Nothing Then Throw New ArgumentNullException(NameOf(auth))
        If printer Is Nothing Then Throw New ArgumentNullException(NameOf(printer))

        Me.TerminalId = terminalId.Trim()
        Me.Checkout = checkout
        Me.Credit = credit
        Me.SalesReturn = salesReturn
        Me.VoidTransaction = voidTransaction
        Me.ReceiptIntegrity = receiptIntegrity
        Me.DailySummary = dailySummary
        Me.VatSettings = vatSettings
        Me.CashierShift = cashierShift
        Me.PaymentIntent = paymentIntent
        Me.Notifications = notifications
        Me.Auth = auth
        Me.Printer = printer
    End Sub
End Class
