Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports VISTA.Accounting.Domain

Namespace Calculators
    ''' <summary>
    ''' Deterministic BIR Official Receipt canonical JSON serializer and SHA-256 chain verifier,
    ''' byte-identical to VISTA.PointOfSale.Calculators.CanonicalReceiptPayloadBuilder.
    ''' </summary>
    Public NotInheritable Class CanonicalReceiptPayloadBuilder
        Private Sub New()
        End Sub

        Public Shared Function BuildCanonicalPayload(
            receiptNumber As String,
            issueDateUtc As DateTime,
            transactionId As Integer,
            businessTin As String,
            totalAmount As Decimal,
            vatAmount As Decimal,
            lines As IReadOnlyList(Of ReceiptChainLineRow)) As String

            If lines Is Nothing Then Throw New ArgumentNullException(NameOf(lines))

            Dim utc As DateTime = AccountingDateNormalization.EnsureUtc(issueDateUtc)
            Dim normalizedIssueDate As String = utc.ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ", CultureInfo.InvariantCulture)
            Dim normalizedTin As String = If(String.IsNullOrWhiteSpace(businessTin), String.Empty, businessTin.Trim())

            Using ms As New MemoryStream()
                Using writer As New Utf8JsonWriter(ms, New JsonWriterOptions With {.Indented = False})
                    writer.WriteStartObject()
                    writer.WriteString("ReceiptNumber", If(receiptNumber, String.Empty))
                    writer.WriteString("IssueDate", normalizedIssueDate)
                    writer.WriteNumber("TransactionId", transactionId)
                    writer.WriteString("BusinessTIN", normalizedTin)
                    writer.WriteString("TotalAmount", totalAmount.ToString("0.0000", CultureInfo.InvariantCulture))
                    writer.WriteString("VatAmount", vatAmount.ToString("0.0000", CultureInfo.InvariantCulture))
                    writer.WriteStartArray("Items")

                    For Each line As ReceiptChainLineRow In lines.OrderBy(Function(l) l.ProductId)
                        writer.WriteStartObject()
                        writer.WriteNumber("ProductId", line.ProductId)
                        writer.WriteNumber("Qty", line.Quantity)
                        writer.WriteString("UnitPrice", line.UnitPrice.ToString("0.0000", CultureInfo.InvariantCulture))
                        writer.WriteString("LineTotal", line.LineTotal.ToString("0.0000", CultureInfo.InvariantCulture))
                        writer.WriteEndObject()
                    Next

                    writer.WriteEndArray()
                    writer.WriteEndObject()
                End Using

                Return Encoding.UTF8.GetString(ms.ToArray())
            End Using
        End Function

        Public Shared Function ComputeIntegrityHash(canonicalPayload As String, previousHash As String) As String
            If canonicalPayload Is Nothing Then Throw New ArgumentNullException(NameOf(canonicalPayload))
            If previousHash Is Nothing Then Throw New ArgumentNullException(NameOf(previousHash))

            Dim bytes As Byte() = SHA256.HashData(Encoding.UTF8.GetBytes(canonicalPayload & previousHash))
            Return Convert.ToHexString(bytes).ToLowerInvariant()
        End Function
    End Class
End Namespace
