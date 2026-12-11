Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data

Namespace Repositories
    Public NotInheritable Class TamperAuditStore
        Implements ITamperAuditStore

        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function GetReceiptSpanAsync(
            Optional startUtc As DateTime? = Nothing,
            Optional endUtcExclusive As DateTime? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of (MinId As Long, MaxId As Long)?) Implements ITamperAuditStore.GetReceiptSpanAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim sql As New StringBuilder("SELECT MIN(Id) AS MinId, MAX(Id) AS MaxId FROM Pos_OfficialReceipts WHERE 1=1")
                    If startUtc.HasValue Then
                        sql.Append(" AND IssueDate >= @startUtc")
                        AddUtcDateTimeParam(cmd, "@startUtc", startUtc.Value)
                    End If
                    If endUtcExclusive.HasValue Then
                        sql.Append(" AND IssueDate < @endUtc")
                        AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive.Value)
                    End If
                    sql.Append(";")
                    cmd.CommandText = sql.ToString()

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Dim minId As Long? = reader.GetNullableInt64("MinId")
                            Dim maxId As Long? = reader.GetNullableInt64("MaxId")
                            If minId.HasValue AndAlso maxId.HasValue Then
                                Return (minId.Value, maxId.Value)
                            End If
                        End If
                    End Using
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function GetPredecessorIntegrityHashAsync(
            firstReceiptId As Long,
            Optional ct As CancellationToken = Nothing) As Task(Of String) Implements ITamperAuditStore.GetPredecessorIntegrityHashAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COALESCE(ri.IntegrityHash, r.IntegrityHash) AS EffectiveHash " &
                        "FROM Pos_OfficialReceipts r " &
                        "LEFT JOIN Pos_ReceiptIntegrity ri ON ri.ReceiptId = r.Id " &
                        "WHERE r.Id < @firstId " &
                        "ORDER BY r.Id DESC " &
                        "LIMIT 1;"
                    cmd.Parameters.AddWithValue("@firstId", firstReceiptId)

                    Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                    If raw IsNot Nothing AndAlso raw IsNot DBNull.Value Then
                        Dim hash As String = Convert.ToString(raw)
                        If Not String.IsNullOrWhiteSpace(hash) Then
                            Return hash
                        End If
                    End If
                End Using
            End Using

            Return New String("0"c, 64)
        End Function

        Public Async Function GetReceiptChainChunkAsync(
            afterReceiptId As Long,
            maxReceiptId As Long,
            pageSize As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReceiptChainRow)) Implements ITamperAuditStore.GetReceiptChainChunkAsync

            Dim rows As New List(Of ReceiptChainRow)()
            Dim txIds As New List(Of Integer)()
            Dim txSeen As New HashSet(Of Integer)()

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT r.Id AS ReceiptId, r.TransactionId, r.ReceiptNumber, r.BusinessTIN, r.IssueDate, " &
                        "r.TotalAmount, r.VatAmount, r.IntegrityHash AS ReceiptIntegrityHash, " &
                        "(ri.Id IS NOT NULL) AS HasIntegrityRecord, " &
                        "ri.IntegrityHash AS StoredIntegrityHash, ri.PreviousHash, ri.CanonicalPayload " &
                        "FROM Pos_OfficialReceipts r " &
                        "LEFT JOIN Pos_ReceiptIntegrity ri ON ri.ReceiptId = r.Id " &
                        "WHERE r.Id > @afterId AND r.Id <= @maxId " &
                        "ORDER BY r.Id ASC " &
                        "LIMIT @pageSize;"
                    cmd.Parameters.AddWithValue("@afterId", afterReceiptId)
                    cmd.Parameters.AddWithValue("@maxId", maxReceiptId)
                    cmd.Parameters.AddWithValue("@pageSize", pageSize)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim txId As Integer = reader.GetInt32Safe("TransactionId")
                            rows.Add(New ReceiptChainRow() With {
                                .ReceiptId = reader.GetInt64Safe("ReceiptId"),
                                .TransactionId = txId,
                                .ReceiptNumber = reader.GetString("ReceiptNumber"),
                                .BusinessTIN = reader.GetNullableString("BusinessTIN"),
                                .IssueDate = reader.GetUtcDateTime("IssueDate"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .ReceiptIntegrityHash = reader.GetString("ReceiptIntegrityHash"),
                                .HasIntegrityRecord = reader.GetBooleanSafe("HasIntegrityRecord"),
                                .StoredIntegrityHash = If(reader.GetNullableString("StoredIntegrityHash"), String.Empty),
                                .PreviousHash = If(reader.GetNullableString("PreviousHash"), String.Empty),
                                .StoredCanonicalPayload = If(reader.GetNullableString("CanonicalPayload"), String.Empty)
                            })
                            If txSeen.Add(txId) Then
                                txIds.Add(txId)
                            End If
                        End While
                    End Using
                End Using

                If rows.Count = 0 OrElse txIds.Count = 0 Then
                    Return rows
                End If

                Dim linesByTx As New Dictionary(Of Integer, List(Of ReceiptChainLineRow))()
                Using lineCmd As MySqlCommand = conn.CreateCommand()
                    Dim paramNames As New List(Of String)(txIds.Count)
                    For i As Integer = 0 To txIds.Count - 1
                        Dim pName As String = $"@tx{i}"
                        paramNames.Add(pName)
                        lineCmd.Parameters.AddWithValue(pName, txIds(i))
                    Next

                    lineCmd.CommandText =
                        "SELECT l.TransactionId, l.ProductId, l.Quantity, l.UnitPrice, l.LineTotal " &
                        "FROM Pos_SalesTransactionLines l " &
                        $"WHERE l.TransactionId IN ({String.Join(",", paramNames)}) " &
                        "ORDER BY l.TransactionId ASC, l.ProductId ASC, l.Id ASC;"

                    Using lineReader As MySqlDataReader = Await lineCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await lineReader.ReadAsync(ct).ConfigureAwait(False)
                            Dim txId As Integer = lineReader.GetInt32Safe("TransactionId")
                            Dim bucket As List(Of ReceiptChainLineRow) = Nothing
                            If Not linesByTx.TryGetValue(txId, bucket) Then
                                bucket = New List(Of ReceiptChainLineRow)()
                                linesByTx(txId) = bucket
                            End If
                            bucket.Add(New ReceiptChainLineRow() With {
                                .TransactionId = txId,
                                .ProductId = lineReader.GetInt32Safe("ProductId"),
                                .Quantity = lineReader.GetInt32Safe("Quantity"),
                                .UnitPrice = lineReader.GetDecimalSafe("UnitPrice"),
                                .LineTotal = lineReader.GetDecimalSafe("LineTotal")
                            })
                        End While
                    End Using
                End Using

                For Each row As ReceiptChainRow In rows
                    Dim bucket As List(Of ReceiptChainLineRow) = Nothing
                    If linesByTx.TryGetValue(row.TransactionId, bucket) Then
                        row.Lines = bucket
                    End If
                Next
            End Using

            Return rows
        End Function

        Public Async Function GetExistingTamperKeysForSpanAsync(
            minReceiptId As Long,
            maxReceiptId As Long,
            Optional ct As CancellationToken = Nothing) As Task(Of HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String))) Implements ITamperAuditStore.GetExistingTamperKeysForSpanAsync

            Dim keys As New HashSet(Of (ReceiptId As Long, TamperKind As String, ExpectedValue As String, ActualValue As String))()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT ReceiptId, TamperKind, COALESCE(ExpectedValue, '') AS ExpectedVal, COALESCE(ActualValue, '') AS ActualVal " &
                        "FROM Acc_TamperAuditLog " &
                        "WHERE ReceiptId >= @minId AND ReceiptId <= @maxId;"
                    cmd.Parameters.AddWithValue("@minId", minReceiptId)
                    cmd.Parameters.AddWithValue("@maxId", maxReceiptId)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            keys.Add((
                                reader.GetInt64Safe("ReceiptId"),
                                reader.GetString("TamperKind"),
                                reader.GetString("ExpectedVal"),
                                reader.GetString("ActualVal")))
                        End While
                    End Using
                End Using
            End Using

            Return keys
        End Function

        Public Async Function GetTamperAuditLogsAsync(
            Optional fromUtc As DateTime? = Nothing,
            Optional toUtcExclusive As DateTime? = Nothing,
            Optional tamperKind As String = Nothing,
            Optional limit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TamperAuditLogEntry)) Implements ITamperAuditStore.GetTamperAuditLogsAsync

            Dim entries As New List(Of TamperAuditLogEntry)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim sql As New StringBuilder(
                        "SELECT Id, DetectedAt, ReceiptId, ReceiptNumber, TamperKind, DetectedByService, " &
                        "ExpectedValue, ActualValue, AdditionalContextJson, SourceApp, MachineName, OperatingUser, CreatedAt, CreatedBy " &
                        "FROM Acc_TamperAuditLog WHERE 1=1")

                    If fromUtc.HasValue Then
                        sql.Append(" AND DetectedAt >= @fromUtc")
                        AddUtcDateTimeParam(cmd, "@fromUtc", fromUtc.Value)
                    End If
                    If toUtcExclusive.HasValue Then
                        sql.Append(" AND DetectedAt < @toUtc")
                        AddUtcDateTimeParam(cmd, "@toUtc", toUtcExclusive.Value)
                    End If
                    If Not String.IsNullOrWhiteSpace(tamperKind) Then
                        sql.Append(" AND TamperKind = @kind")
                        cmd.Parameters.AddWithValue("@kind", tamperKind.Trim())
                    End If

                    sql.Append(" ORDER BY DetectedAt DESC, Id DESC")
                    If limit.HasValue Then
                        sql.Append(" LIMIT @limit")
                        cmd.Parameters.AddWithValue("@limit", limit.Value)
                    End If
                    sql.Append(";")
                    cmd.CommandText = sql.ToString()

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            entries.Add(New TamperAuditLogEntry() With {
                                .Id = reader.GetInt64Safe("Id"),
                                .DetectedAt = reader.GetUtcDateTime("DetectedAt"),
                                .ReceiptId = reader.GetInt64Safe("ReceiptId"),
                                .ReceiptNumber = reader.GetString("ReceiptNumber"),
                                .TamperKind = reader.GetString("TamperKind"),
                                .DetectedByService = reader.GetString("DetectedByService"),
                                .ExpectedValue = reader.GetNullableString("ExpectedValue"),
                                .ActualValue = reader.GetNullableString("ActualValue"),
                                .AdditionalContextJson = reader.GetNullableString("AdditionalContextJson"),
                                .SourceApp = reader.GetString("SourceApp"),
                                .MachineName = reader.GetString("MachineName"),
                                .OperatingUser = reader.GetString("OperatingUser"),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                                .CreatedBy = reader.GetString("CreatedBy")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return entries
        End Function

        Public Async Function InsertTamperAuditLogAutocommitAsync(
            entry As TamperAuditLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements ITamperAuditStore.InsertTamperAuditLogAutocommitAsync

            If entry Is Nothing Then Throw New ArgumentNullException(NameOf(entry))

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "INSERT INTO Acc_TamperAuditLog " &
                        "(DetectedAt, ReceiptId, ReceiptNumber, TamperKind, DetectedByService, ExpectedValue, ActualValue, " &
                        "AdditionalContextJson, SourceApp, MachineName, OperatingUser, CreatedAt, CreatedBy) " &
                        "VALUES (@detectedAt, @receiptId, @receiptNumber, @tamperKind, @service, @expectedVal, @actualVal, " &
                        "@contextJson, 'VISTA.Accounting', @machine, @opUser, @createdAt, @createdBy);"

                    AddUtcDateTimeParam(cmd, "@detectedAt", entry.DetectedAt)
                    cmd.Parameters.AddWithValue("@receiptId", entry.ReceiptId)
                    cmd.Parameters.AddWithValue("@receiptNumber", entry.ReceiptNumber)
                    cmd.Parameters.AddWithValue("@tamperKind", entry.TamperKind)
                    cmd.Parameters.AddWithValue("@service", entry.DetectedByService)
                    cmd.Parameters.AddWithValue("@expectedVal", If(entry.ExpectedValue, CObj(DBNull.Value)))
                    cmd.Parameters.AddWithValue("@actualVal", If(entry.ActualValue, CObj(DBNull.Value)))
                    cmd.Parameters.AddWithValue("@contextJson", If(entry.AdditionalContextJson, CObj(DBNull.Value)))
                    cmd.Parameters.AddWithValue("@machine", entry.MachineName)
                    cmd.Parameters.AddWithValue("@opUser", entry.OperatingUser)
                    AddUtcDateTimeParam(cmd, "@createdAt", entry.CreatedAt)
                    cmd.Parameters.AddWithValue("@createdBy", entry.CreatedBy)

                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            End Using
        End Function
    End Class
End Namespace
