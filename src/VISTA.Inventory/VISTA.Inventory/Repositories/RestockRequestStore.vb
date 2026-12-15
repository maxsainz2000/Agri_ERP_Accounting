Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Data

Namespace Repositories
    Public NotInheritable Class RestockRequestStore
        Implements IRestockRequestStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function InsertRestockRequestAsync(
            tx As IInventoryTransaction,
            request As RestockRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IRestockRequestStore.InsertRestockRequestAsync

            Dim mysqlTx As MySqlInventoryTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pur_RestockRequests " &
                    "(ProductId, ProductName, RequestedQuantity, CurrentStockSnapshot, AvgDailySalesSnapshot, " &
                    "EstimatedDaysToStockout, Urgency, Reason, Status, RequestedBy, RequestedAt, RowVersion) " &
                    "VALUES (@pid, @pname, @qty, @stock, @avgSales, @days, @urgency, @reason, 'Open', @reqBy, @reqAt, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@pid", request.ProductId)
                cmd.Parameters.AddWithValue("@pname", request.ProductName)
                cmd.Parameters.AddWithValue("@qty", request.RequestedQuantity)
                cmd.Parameters.AddWithValue("@stock", request.CurrentStockSnapshot)
                cmd.Parameters.AddWithValue("@avgSales", request.AvgDailySalesSnapshot)
                cmd.Parameters.AddWithValue("@days", If(request.EstimatedDaysToStockout.HasValue, DirectCast(request.EstimatedDaysToStockout.Value, Object), DBNull.Value))
                cmd.Parameters.AddWithValue("@urgency", request.Urgency)
                cmd.Parameters.AddWithValue("@reason", request.Reason)
                cmd.Parameters.AddWithValue("@reqBy", request.RequestedBy)
                cmd.Parameters.AddWithValue("@reqAt", request.RequestedAt)
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetRestockRequestsAsync(
            Optional statusFilter As String = Nothing,
            Optional limit As Integer = 200,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IRestockRequestStore.GetRestockRequestsAsync

            Dim clampedLimit As Integer = Math.Max(1, Math.Min(500, limit))
            Dim results As New List(Of RestockRequest)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = If(String.IsNullOrWhiteSpace(statusFilter), String.Empty, "WHERE Status = @status ")
                    cmd.CommandText =
                        "SELECT Id, ProductId, ProductName, RequestedQuantity, CurrentStockSnapshot, AvgDailySalesSnapshot, " &
                        "EstimatedDaysToStockout, Urgency, Reason, Status, ConvertedToPOId, RequestedBy, RequestedAt, " &
                        "ReviewedBy, ReviewedAt, ReviewNotes, RowVersion " &
                        "FROM Pur_RestockRequests " &
                        whereSql &
                        "ORDER BY CASE WHEN Status = 'Open' THEN 0 ELSE 1 END ASC, RequestedAt DESC, Id DESC " &
                        "LIMIT @lim;"
                    If Not String.IsNullOrWhiteSpace(statusFilter) Then
                        cmd.Parameters.AddWithValue("@status", statusFilter.Trim())
                    End If
                    cmd.Parameters.AddWithValue("@lim", clampedLimit)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapRow(reader))
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function GetOpenRestockRequestForProductAsync(
            tx As IInventoryTransaction,
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of RestockRequest) Implements IRestockRequestStore.GetOpenRestockRequestForProductAsync

            Dim mysqlTx As MySqlInventoryTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, ProductId, ProductName, RequestedQuantity, CurrentStockSnapshot, AvgDailySalesSnapshot, " &
                    "EstimatedDaysToStockout, Urgency, Reason, Status, ConvertedToPOId, RequestedBy, RequestedAt, " &
                    "ReviewedBy, ReviewedAt, ReviewNotes, RowVersion " &
                    "FROM Pur_RestockRequests " &
                    "WHERE ProductId = @pid AND Status = 'Open' " &
                    "ORDER BY Id ASC LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@pid", productId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return MapRow(reader)
                    End If
                End Using
            End Using
            Return Nothing
        End Function

        Public Async Function CancelRestockRequestAsync(
            tx As IInventoryTransaction,
            requestId As Integer,
            expectedRowVersion As ULong,
            username As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IRestockRequestStore.CancelRestockRequestAsync

            Dim mysqlTx As MySqlInventoryTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_RestockRequests " &
                    "SET Status = 'Cancelled', ReviewedBy = @user, ReviewedAt = @utcNow, " &
                    "ReviewNotes = COALESCE(ReviewNotes, 'Cancelled by Inventory'), RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND Status = 'Open';"
                cmd.Parameters.AddWithValue("@user", username)
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                cmd.Parameters.AddWithValue("@id", requestId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Function MapRow(reader As MySqlDataReader) As RestockRequest
            Return New RestockRequest() With {
                .Id = reader.GetInt32Safe("Id"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                .RequestedQuantity = reader.GetInt32Safe("RequestedQuantity"),
                .CurrentStockSnapshot = reader.GetInt32Safe("CurrentStockSnapshot"),
                .AvgDailySalesSnapshot = reader.GetDecimalSafe("AvgDailySalesSnapshot"),
                .EstimatedDaysToStockout = reader.GetNullableDecimal("EstimatedDaysToStockout"),
                .Urgency = If(reader.GetNullableString("Urgency"), String.Empty),
                .Reason = If(reader.GetNullableString("Reason"), String.Empty),
                .Status = If(reader.GetNullableString("Status"), String.Empty),
                .ConvertedToPOId = reader.GetNullableInt32("ConvertedToPOId"),
                .RequestedBy = If(reader.GetNullableString("RequestedBy"), String.Empty),
                .RequestedAt = reader.GetUtcDateTime("RequestedAt"),
                .ReviewedBy = reader.GetNullableString("ReviewedBy"),
                .ReviewedAt = reader.GetNullableUtcDateTime("ReviewedAt"),
                .ReviewNotes = reader.GetNullableString("ReviewNotes"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function UnwrapTransaction(tx As IInventoryTransaction) As MySqlInventoryTransaction
            Dim mysqlTx = TryCast(tx, MySqlInventoryTransaction)
            If mysqlTx Is Nothing Then
                Throw New ArgumentException("Transaction must be a MySqlInventoryTransaction.", NameOf(tx))
            End If
            Return mysqlTx
        End Function
    End Class
End Namespace
