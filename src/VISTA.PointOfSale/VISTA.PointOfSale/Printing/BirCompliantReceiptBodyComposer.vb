Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Enums

Namespace Printing
    ''' <summary>
    ''' Formats BIR-compliant Official Receipt lines from immutable receipt and transaction snapshots.
    ''' </summary>
    Public NotInheritable Class BirCompliantReceiptBodyComposer
        Private Const Divider As String = "----------------------------------------"

        Private Sub New()
        End Sub

        Public Shared Function Compose(
            receipt As OfficialReceipt,
            transaction As SalesTransaction) As ReceiptPrintModel

            If receipt Is Nothing Then Throw New ArgumentNullException(NameOf(receipt))
            If transaction Is Nothing Then Throw New ArgumentNullException(NameOf(transaction))
            If transaction.Lines Is Nothing Then Throw New ArgumentNullException(NameOf(transaction.Lines))

            If receipt.IsVatRegistered AndAlso String.IsNullOrWhiteSpace(receipt.BusinessTIN) Then
                Throw New InvalidOperationException("BusinessTIN is required on VAT-registered Official Receipts.")
            End If

            Dim headerLines As New List(Of String)()
            If transaction.IsVoided Then
                headerLines.Add("*** VOIDED ***")
                If Not String.IsNullOrWhiteSpace(transaction.VoidReason) Then
                    headerLines.Add($"Reason: {transaction.VoidReason.Trim()}")
                End If
            End If

            headerLines.Add(receipt.BusinessName)
            If Not String.IsNullOrWhiteSpace(receipt.BusinessAddress) Then
                headerLines.Add(receipt.BusinessAddress.Trim())
            End If
            If Not String.IsNullOrWhiteSpace(receipt.BusinessTIN) Then
                headerLines.Add($"TIN: {receipt.BusinessTIN.Trim()}")
            End If
            headerLines.Add(Divider)
            headerLines.Add($"OR #: {receipt.ReceiptNumber}")
            headerLines.Add($"TX #: {transaction.TransactionNumber}")
            headerLines.Add($"Terminal: {transaction.TerminalId}")
            Dim manilaIssue As DateTime = PosDateNormalization.ToManilaDateTime(receipt.IssueDate)
            headerLines.Add($"Date: {manilaIssue.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} PHT")
            If Not String.IsNullOrWhiteSpace(transaction.CustomerName) Then
                headerLines.Add($"Customer: {transaction.CustomerName.Trim()}")
            End If
            headerLines.Add(Divider)

            Dim itemLines As New List(Of String)()
            For Each line As SalesTransactionLine In transaction.Lines
                itemLines.Add(line.ProductName)
                itemLines.Add(FormatPair($"  {line.Quantity} x {line.UnitPrice.ToString("N2", CultureInfo.InvariantCulture)}", line.LineTotal.ToString("N2", CultureInfo.InvariantCulture)))
            Next

            Dim totalsBlock As New List(Of String)()
            totalsBlock.Add(Divider)
            totalsBlock.Add(FormatPair("Subtotal:", $"₱{transaction.SubTotal.ToString("N2", CultureInfo.InvariantCulture)}"))
            totalsBlock.Add(FormatPair("Discount:", $"₱{transaction.DiscountAmount.ToString("N2", CultureInfo.InvariantCulture)}"))
            totalsBlock.Add(FormatPair("Total Due:", $"₱{receipt.TotalAmount.ToString("N2", CultureInfo.InvariantCulture)}"))
            totalsBlock.Add(FormatPair("Payment Method:", FormatPaymentMethod(transaction.PaymentMethod)))
            totalsBlock.Add(FormatPair("Amount Tendered:", $"₱{transaction.AmountTendered.ToString("N2", CultureInfo.InvariantCulture)}"))
            totalsBlock.Add(FormatPair("Change:", $"₱{transaction.ChangeAmount.ToString("N2", CultureInfo.InvariantCulture)}"))

            Dim vatBlock As New List(Of String)()
            vatBlock.Add(Divider)
            If receipt.IsVatRegistered Then
                Dim vatPctText As String = Math.Round(transaction.VatRateSnapshot * 100D, 2, MidpointRounding.ToEven).ToString("0.##", CultureInfo.InvariantCulture)
                vatBlock.Add(FormatPair("Vatable Sales:", $"₱{transaction.VatableSales.ToString("N2", CultureInfo.InvariantCulture)}"))
                vatBlock.Add(FormatPair("VAT-Exempt Sales:", $"₱{transaction.VatExemptSales.ToString("N2", CultureInfo.InvariantCulture)}"))
                vatBlock.Add(FormatPair("Zero-Rated Sales:", $"₱{transaction.ZeroRatedSales.ToString("N2", CultureInfo.InvariantCulture)}"))
                vatBlock.Add(FormatPair($"Output VAT ({vatPctText}%):", $"₱{receipt.VatAmount.ToString("N2", CultureInfo.InvariantCulture)}"))
            Else
                vatBlock.Add("NON-VAT REGISTERED")
                vatBlock.Add(FormatPair("Total Exempt Sales:", $"₱{transaction.VatExemptSales.ToString("N2", CultureInfo.InvariantCulture)}"))
            End If

            Dim footerLines As New List(Of String)()
            footerLines.Add(Divider)
            footerLines.Add($"Cashier: {receipt.CreatedBy}")
            footerLines.Add("Thank you for your purchase!")
            footerLines.Add("THIS SERVES AS YOUR OFFICIAL RECEIPT")

            Return New ReceiptPrintModel() With {
                .ReceiptId = receipt.Id,
                .ReceiptNumber = receipt.ReceiptNumber,
                .IsVoided = transaction.IsVoided,
                .HeaderLines = headerLines,
                .ItemLines = itemLines,
                .TotalsBlock = totalsBlock,
                .VatDisclosureBlock = vatBlock,
                .FooterLines = footerLines
            }
        End Function

        Private Shared Function FormatPair(leftLabel As String, rightValue As String) As String
            Const width As Integer = 40
            Dim gap As Integer = Math.Max(1, width - leftLabel.Length - rightValue.Length)
            Return leftLabel & New String(" "c, gap) & rightValue
        End Function

        Private Shared Function FormatPaymentMethod(method As PaymentMethod) As String
            Select Case method
                Case PaymentMethod.Cash
                    Return "Cash"
                Case PaymentMethod.GCash
                    Return "GCash"
                Case PaymentMethod.BankTransfer
                    Return "Bank Transfer"
                Case PaymentMethod.Credit
                    Return "Credit (Utang)"
                Case Else
                    Return method.ToString()
            End Select
        End Function
    End Class
End Namespace
