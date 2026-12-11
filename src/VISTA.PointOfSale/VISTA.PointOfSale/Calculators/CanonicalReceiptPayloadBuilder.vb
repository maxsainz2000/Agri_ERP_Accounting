Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.Json
Imports VISTA.PointOfSale.Domain

Namespace Calculators
    ''' <summary>
    ''' Deterministic BIR Official Receipt canonical JSON serializer and SHA-256 chain hasher.
    ''' </summary>
    Public NotInheritable Class CanonicalReceiptPayloadBuilder
        Private Sub New()
        End Sub

        Public Shared Function BuildCanonicalPayload(
            receipt As OfficialReceipt,
            lines As IReadOnlyList(Of SalesTransactionLine)) As String

            If receipt Is Nothing Then Throw New ArgumentNullException(NameOf(receipt))
            If lines Is Nothing Then Throw New ArgumentNullException(NameOf(lines))

            Dim normalizedIssueDate As String = PosDateNormalization.FormatCanonicalIsoUtc(receipt.IssueDate)
            Dim normalizedTin As String = If(String.IsNullOrWhiteSpace(receipt.BusinessTIN), String.Empty, receipt.BusinessTIN.Trim())

            Using ms As New MemoryStream()
                Using writer As New Utf8JsonWriter(ms, New JsonWriterOptions With {.Indented = False})
                    writer.WriteStartObject()
                    writer.WriteString("ReceiptNumber", If(receipt.ReceiptNumber, String.Empty))
                    writer.WriteString("IssueDate", normalizedIssueDate)
                    writer.WriteNumber("TransactionId", receipt.TransactionId)
                    writer.WriteString("BusinessTIN", normalizedTin)
                    writer.WriteString("TotalAmount", receipt.TotalAmount.ToString("0.0000", CultureInfo.InvariantCulture))
                    writer.WriteString("VatAmount", receipt.VatAmount.ToString("0.0000", CultureInfo.InvariantCulture))
                    writer.WriteStartArray("Items")

                    For Each line As SalesTransactionLine In lines.OrderBy(Function(l) l.ProductId)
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
