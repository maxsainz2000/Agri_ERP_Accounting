Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Text.Json
Imports System.Threading
Imports VISTA.Accounting.Calculators
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class ReceiptChainAuditService
        Private Const ChunkSize As Integer = 500
        Private ReadOnly _auditStore As ITamperAuditStore

        Public Sub New(auditStore As ITamperAuditStore)
            If auditStore Is Nothing Then Throw New ArgumentNullException(NameOf(auditStore))
            _auditStore = auditStore
        End Sub

        Public Async Function GetTamperAuditLogsAsync(
            Optional fromUtc As DateTime? = Nothing,
            Optional toUtcExclusive As DateTime? = Nothing,
            Optional tamperKind As String = Nothing,
            Optional limit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TamperAuditLogEntry))

            AccountingRoleGuard.AssertCanRead()
            Return Await _auditStore.GetTamperAuditLogsAsync(fromUtc, toUtcExclusive, tamperKind, limit, ct).ConfigureAwait(False)
        End Function

        Public Async Function VerifyChainAndPersistTamperAsync(
            Optional fiscalYear As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of ChainAuditRunResult)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.ACC_TAMPER_AUDIT,
                UserRole.Accountant, UserRole.Manager, UserRole.SuperAdmin)

            Dim startUtc As DateTime? = Nothing
            Dim endUtc As DateTime? = Nothing
            Dim scopeLabel As String = "All Years"

            If fiscalYear.HasValue Then
                Dim bounds = AccountingDateNormalization.GetManilaYearBoundsUtc(fiscalYear.Value)
                startUtc = bounds.StartUtc
                endUtc = bounds.EndUtcExclusive
                scopeLabel = fiscalYear.Value.ToString(CultureInfo.InvariantCulture)
            End If

            Dim span = Await _auditStore.GetReceiptSpanAsync(startUtc, endUtc, ct).ConfigureAwait(False)
            If Not span.HasValue Then
                Return New ChainAuditRunResult() With {.ScopeLabel = scopeLabel}
            End If

            Dim minId As Long = span.Value.MinId
            Dim maxId As Long = span.Value.MaxId
            Dim expectedPrevHash As String = Await _auditStore.GetPredecessorIntegrityHashAsync(minId, ct).ConfigureAwait(False)
            Dim existingKeys = Await _auditStore.GetExistingTamperKeysForSpanAsync(minId, maxId, ct).ConfigureAwait(False)

            Dim result As New ChainAuditRunResult() With {.ScopeLabel = scopeLabel}
            Dim detected As New List(Of TamperAuditLogEntry)()

            Dim cursorId As Long = minId - 1L
            Dim currentUser As String = SessionContext.CurrentUsername
            Dim machineName As String = Environment.MachineName

            While cursorId < maxId
                ct.ThrowIfCancellationRequested()
                Dim chunk As IReadOnlyList(Of ReceiptChainRow) = Await _auditStore.GetReceiptChainChunkAsync(cursorId, maxId, ChunkSize, ct).ConfigureAwait(False)
                If chunk Is Nothing OrElse chunk.Count = 0 Then Exit While

                For Each row As ReceiptChainRow In chunk
                    result.TotalReceiptsScanned += 1

                    Dim tamperKind As String = Nothing
                    Dim expectedVal As String = Nothing
                    Dim actualVal As String = Nothing

                    If Not row.HasIntegrityRecord Then
                        tamperKind = "MissingIntegrityRecord"
                        expectedVal = row.ReceiptIntegrityHash
                        actualVal = Nothing
                        result.MissingIntegrityCount += 1
                    ElseIf Not String.Equals(row.PreviousHash, expectedPrevHash, StringComparison.Ordinal) Then
                        tamperKind = "ChainBreak"
                        expectedVal = expectedPrevHash
                        actualVal = row.PreviousHash
                        result.ChainBreakCount += 1
                    Else
                        Dim storedRecomputed As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(row.StoredCanonicalPayload, row.PreviousHash)
                        If Not String.Equals(row.ReceiptIntegrityHash, row.StoredIntegrityHash, StringComparison.Ordinal) OrElse
                           Not String.Equals(storedRecomputed, row.StoredIntegrityHash, StringComparison.Ordinal) Then
                            tamperKind = "HashMismatch"
                            expectedVal = storedRecomputed
                            actualVal = If(
                                Not String.Equals(row.ReceiptIntegrityHash, storedRecomputed, StringComparison.Ordinal),
                                row.ReceiptIntegrityHash,
                                row.StoredIntegrityHash)
                            result.HashMismatchCount += 1
                        Else
                            Dim liveCanonical As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(
                                row.ReceiptNumber,
                                row.IssueDate,
                                row.TransactionId,
                                row.BusinessTIN,
                                row.TotalAmount,
                                row.VatAmount,
                                row.Lines)
                            Dim liveHash As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(liveCanonical, row.PreviousHash)
                            If Not String.Equals(liveHash, row.StoredIntegrityHash, StringComparison.Ordinal) Then
                                tamperKind = "PayloadMismatch"
                                expectedVal = row.StoredIntegrityHash
                                actualVal = liveHash
                                result.PayloadMismatchCount += 1
                            End If
                        End If
                    End If

                    If tamperKind IsNot Nothing Then
                        Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                        Dim contextJson As String = JsonSerializer.Serialize(New With {
                            .transactionId = row.TransactionId,
                            .expectedPreviousHash = expectedPrevHash,
                            .actualPreviousHash = row.PreviousHash,
                            .receiptIntegrityHash = row.ReceiptIntegrityHash,
                            .storedIntegrityHash = row.StoredIntegrityHash,
                            .liveTotalAmount = row.TotalAmount.ToString("0.0000", CultureInfo.InvariantCulture)
                        })

                        Dim entry As New TamperAuditLogEntry() With {
                            .DetectedAt = utcNow,
                            .ReceiptId = row.ReceiptId,
                            .ReceiptNumber = row.ReceiptNumber,
                            .TamperKind = tamperKind,
                            .DetectedByService = NameOf(ReceiptChainAuditService),
                            .ExpectedValue = expectedVal,
                            .ActualValue = actualVal,
                            .AdditionalContextJson = contextJson,
                            .SourceApp = "VISTA.Accounting",
                            .MachineName = machineName,
                            .OperatingUser = currentUser,
                            .CreatedAt = utcNow,
                            .CreatedBy = currentUser
                        }
                        detected.Add(entry)

                        Dim dedupKey = (row.ReceiptId, tamperKind, If(expectedVal, String.Empty), If(actualVal, String.Empty))
                        If existingKeys.Add(dedupKey) Then
                            Await _auditStore.InsertTamperAuditLogAutocommitAsync(entry, ct).ConfigureAwait(False)
                            result.IncidentsLoggedCount += 1
                        End If
                    End If

                    expectedPrevHash = If(row.HasIntegrityRecord, row.StoredIntegrityHash, row.ReceiptIntegrityHash)
                    cursorId = row.ReceiptId
                Next
            End While

            result.ValidCount = result.TotalReceiptsScanned - (result.MissingIntegrityCount + result.ChainBreakCount + result.HashMismatchCount + result.PayloadMismatchCount)
            result.DetectedIncidents = detected
            Return result
        End Function
    End Class
End Namespace
