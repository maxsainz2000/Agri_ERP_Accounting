Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Text.Json
Imports System.Threading
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class ReceiptIntegrityService
        Private ReadOnly _receiptStore As IPosReceiptAndVatStore

        Public Sub New(receiptStore As IPosReceiptAndVatStore)
            If receiptStore Is Nothing Then Throw New ArgumentNullException(NameOf(receiptStore))
            _receiptStore = receiptStore
        End Sub

        Public Async Function VerifyReceiptForInspectionOrReprintAsync(
            receiptId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of ReceiptIntegrityCheckResult)

            If receiptId <= 0 Then
                Throw New ArgumentException("ReceiptId must be greater than zero.", NameOf(receiptId))
            End If

            Dim bundle = Await _receiptStore.GetReceiptIntegrityBundleAsync(receiptId, ct).ConfigureAwait(False)
            If bundle.Receipt Is Nothing OrElse bundle.Transaction Is Nothing Then
                Throw New InvalidOperationException($"Official Receipt #{receiptId} was not found.")
            End If

            Dim receipt As OfficialReceipt = bundle.Receipt
            Dim txRecord As SalesTransaction = bundle.Transaction
            Dim integrity As ReceiptIntegrity = bundle.Integrity
            Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
            Dim currentUser As String = If(String.IsNullOrWhiteSpace(SessionContext.CurrentUsername), "System", SessionContext.CurrentUsername)

            If integrity Is Nothing Then
                Dim ctxJson As String = JsonSerializer.Serialize(New With {.transactionId = receipt.TransactionId})
                Await _receiptStore.InsertTamperAuditLogAutocommitAsync(New TamperAuditInsertDto() With {
                    .DetectedAt = utcNow,
                    .ReceiptId = CLng(receipt.Id),
                    .ReceiptNumber = receipt.ReceiptNumber,
                    .TamperKind = "MissingIntegrityRecord",
                    .DetectedByService = NameOf(ReceiptIntegrityService),
                    .ExpectedValue = receipt.IntegrityHash,
                    .ActualValue = Nothing,
                    .AdditionalContextJson = ctxJson,
                    .SourceApp = "VISTA.PointOfSale",
                    .MachineName = Environment.MachineName,
                    .OperatingUser = currentUser,
                    .CreatedAt = utcNow,
                    .CreatedBy = currentUser
                }, ct).ConfigureAwait(False)

                Return New ReceiptIntegrityCheckResult() With {
                    .ReceiptId = receipt.Id,
                    .ReceiptNumber = receipt.ReceiptNumber,
                    .IsValid = False,
                    .FailureKind = "MissingIntegrityRecord",
                    .ExpectedHash = receipt.IntegrityHash,
                    .ActualHash = String.Empty,
                    .TamperLogged = True
                }
            End If

            Dim storedExpectedHash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(integrity.CanonicalPayload, integrity.PreviousHash)
            If Not String.Equals(receipt.IntegrityHash, storedExpectedHash, StringComparison.Ordinal) OrElse
               Not String.Equals(integrity.IntegrityHash, storedExpectedHash, StringComparison.Ordinal) Then

                Dim actualStored As String = If(Not String.Equals(receipt.IntegrityHash, storedExpectedHash, StringComparison.Ordinal), receipt.IntegrityHash, integrity.IntegrityHash)
                Dim ctxJson As String = JsonSerializer.Serialize(New With {
                    .transactionId = receipt.TransactionId,
                    .receiptIntegrityHash = receipt.IntegrityHash,
                    .storedIntegrityHash = integrity.IntegrityHash
                })
                Await _receiptStore.InsertTamperAuditLogAutocommitAsync(New TamperAuditInsertDto() With {
                    .DetectedAt = utcNow,
                    .ReceiptId = CLng(receipt.Id),
                    .ReceiptNumber = receipt.ReceiptNumber,
                    .TamperKind = "HashMismatch",
                    .DetectedByService = NameOf(ReceiptIntegrityService),
                    .ExpectedValue = storedExpectedHash,
                    .ActualValue = actualStored,
                    .AdditionalContextJson = ctxJson,
                    .SourceApp = "VISTA.PointOfSale",
                    .MachineName = Environment.MachineName,
                    .OperatingUser = currentUser,
                    .CreatedAt = utcNow,
                    .CreatedBy = currentUser
                }, ct).ConfigureAwait(False)

                Return New ReceiptIntegrityCheckResult() With {
                    .ReceiptId = receipt.Id,
                    .ReceiptNumber = receipt.ReceiptNumber,
                    .IsValid = False,
                    .FailureKind = "HashMismatch",
                    .ExpectedHash = storedExpectedHash,
                    .ActualHash = actualStored,
                    .TamperLogged = True
                }
            End If

            Dim liveCanonical As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, txRecord.Lines)
            Dim liveHash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(liveCanonical, integrity.PreviousHash)
            If Not String.Equals(liveHash, integrity.IntegrityHash, StringComparison.Ordinal) Then
                Dim ctxJson As String = JsonSerializer.Serialize(New With {
                    .transactionId = receipt.TransactionId,
                    .liveTotalAmount = receipt.TotalAmount.ToString("0.0000", CultureInfo.InvariantCulture)
                })
                Await _receiptStore.InsertTamperAuditLogAutocommitAsync(New TamperAuditInsertDto() With {
                    .DetectedAt = utcNow,
                    .ReceiptId = CLng(receipt.Id),
                    .ReceiptNumber = receipt.ReceiptNumber,
                    .TamperKind = "PayloadMismatch",
                    .DetectedByService = NameOf(ReceiptIntegrityService),
                    .ExpectedValue = integrity.IntegrityHash,
                    .ActualValue = liveHash,
                    .AdditionalContextJson = ctxJson,
                    .SourceApp = "VISTA.PointOfSale",
                    .MachineName = Environment.MachineName,
                    .OperatingUser = currentUser,
                    .CreatedAt = utcNow,
                    .CreatedBy = currentUser
                }, ct).ConfigureAwait(False)

                Return New ReceiptIntegrityCheckResult() With {
                    .ReceiptId = receipt.Id,
                    .ReceiptNumber = receipt.ReceiptNumber,
                    .IsValid = False,
                    .FailureKind = "PayloadMismatch",
                    .ExpectedHash = integrity.IntegrityHash,
                    .ActualHash = liveHash,
                    .TamperLogged = True
                }
            End If

            Return New ReceiptIntegrityCheckResult() With {
                .ReceiptId = receipt.Id,
                .ReceiptNumber = receipt.ReceiptNumber,
                .IsValid = True,
                .FailureKind = String.Empty,
                .ExpectedHash = integrity.IntegrityHash,
                .ActualHash = liveHash,
                .TamperLogged = False
            }
        End Function

        Public Async Function PrepareReceiptPreviewAsync(
            receiptId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of (Integrity As ReceiptIntegrityCheckResult, PrintModel As ReceiptPrintModel))

            Dim integrityResult As ReceiptIntegrityCheckResult = Await VerifyReceiptForInspectionOrReprintAsync(receiptId, ct).ConfigureAwait(False)
            Dim bundle = Await _receiptStore.GetReceiptIntegrityBundleAsync(receiptId, ct).ConfigureAwait(False)
            If bundle.Receipt Is Nothing OrElse bundle.Transaction Is Nothing Then
                Throw New InvalidOperationException($"Official Receipt #{receiptId} was not found.")
            End If

            Dim model As ReceiptPrintModel = BirCompliantReceiptBodyComposer.Compose(bundle.Receipt, bundle.Transaction)
            Return (integrityResult, model)
        End Function
    End Class
End Namespace
