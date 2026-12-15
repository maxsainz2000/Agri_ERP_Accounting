Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Repositories
    Public NotInheritable Class PurchaseOrderIntakeStore
        Implements IPurchaseOrderIntakeStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function AllocateNextSequenceAsync(
            tx As IPurchasingTransaction,
            prefix As String,
            manilaYear As Integer,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPurchaseOrderIntakeStore.AllocateNextSequenceAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim seqKey As String = $"{prefix}-{manilaYear}"
            Dim allocated As Integer? = Await SelectSequenceForUpdateAsync(mysqlTx, seqKey, ct).ConfigureAwait(False)

            If Not allocated.HasValue Then
                Using insCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    insCmd.Transaction = mysqlTx.Transaction
                    insCmd.CommandText =
                        "INSERT IGNORE INTO Pur_OrderSequences (SeqKey, NextValue, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@seqKey, 1, @user, @utcNow, 1);"
                    insCmd.Parameters.AddWithValue("@seqKey", seqKey)
                    insCmd.Parameters.AddWithValue("@user", user)
                    insCmd.Parameters.AddWithValue("@utcNow", utcNow)
                    Await insCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using

                allocated = Await SelectSequenceForUpdateAsync(mysqlTx, seqKey, ct).ConfigureAwait(False)
                If Not allocated.HasValue Then
                    Throw New InvalidOperationException($"Failed to allocate sequence '{seqKey}'.")
                End If
            End If

            Using updCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                updCmd.Transaction = mysqlTx.Transaction
                updCmd.CommandText =
                    "UPDATE Pur_OrderSequences " &
                    "SET NextValue = NextValue + 1, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE SeqKey = @seqKey;"
                updCmd.Parameters.AddWithValue("@user", user)
                updCmd.Parameters.AddWithValue("@utcNow", utcNow)
                updCmd.Parameters.AddWithValue("@seqKey", seqKey)
                Dim affected As Integer = Await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                If affected <> 1 Then
                    Throw New InvalidOperationException($"Sequence '{seqKey}' update affected {affected} rows.")
                End If
            End Using

            Return $"{seqKey}-{allocated.Value:D4}"
        End Function

        Private Shared Async Function SelectSequenceForUpdateAsync(
            mysqlTx As MySqlPurchasingTransaction,
            seqKey As String,
            ct As CancellationToken) As Task(Of Integer?)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText = "SELECT NextValue FROM Pur_OrderSequences WHERE SeqKey = @seqKey FOR UPDATE;"
                cmd.Parameters.AddWithValue("@seqKey", seqKey)
                Dim scalar As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                If scalar Is Nothing OrElse scalar Is DBNull.Value Then
                    Return Nothing
                End If
                Return Convert.ToInt32(scalar, CultureInfo.InvariantCulture)
            End Using
        End Function

        Public Async Function GetPurchaseOrdersAsync(
            Optional status As PurchaseOrderStatus? = Nothing,
            Optional searchTerm As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder)) Implements IPurchaseOrderIntakeStore.GetPurchaseOrdersAsync

            Dim results As New List(Of PurchaseOrder)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim clauses As New List(Of String) From {"po.IsDeleted = 0"}
                    If status.HasValue Then
                        clauses.Add("po.Status = @status")
                        cmd.Parameters.AddWithValue("@status", CInt(status.Value))
                    End If
                    If Not String.IsNullOrWhiteSpace(searchTerm) Then
                        clauses.Add("(po.OrderNumber LIKE @term OR v.Name LIKE @term)")
                        cmd.Parameters.AddWithValue("@term", $"%{searchTerm.Trim()}%")
                    End If

                    cmd.CommandText =
                        "SELECT po.Id, po.OrderNumber, po.VendorId, COALESCE(v.Name, '') AS VendorName, " &
                        "po.Status, po.OrderDate, po.ExpectedDeliveryDate, po.TotalAmount, po.Notes, " &
                        "po.CancelledBy, po.CancelledAt, po.CancellationReason, " &
                        "po.IsDeleted, po.DeletedBy, po.DeletedAt, po.CreatedBy, po.CreatedAt, " &
                        "po.ModifiedBy, po.ModifiedAt, po.RowVersion " &
                        "FROM Pur_PurchaseOrders po " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = po.VendorId " &
                        $"WHERE {String.Join(" AND ", clauses)} " &
                        "ORDER BY po.OrderDate DESC, po.Id DESC;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapPurchaseOrder(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetPurchaseOrderByIdAsync(
            id As Integer,
            Optional tx As IPurchasingTransaction = Nothing,
            Optional lockForUpdate As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder) Implements IPurchaseOrderIntakeStore.GetPurchaseOrderByIdAsync

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Return Await ReadPurchaseOrderWithLinesAsync(mysqlTx.Connection, mysqlTx.Transaction, id, lockForUpdate, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadPurchaseOrderWithLinesAsync(conn, Nothing, id, False, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadPurchaseOrderWithLinesAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            id As Integer,
            lockForUpdate As Boolean,
            ct As CancellationToken) As Task(Of PurchaseOrder)

            Dim po As PurchaseOrder = Nothing
            Dim lockSuffix As String = If(lockForUpdate, " FOR UPDATE", String.Empty)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, OrderNumber, VendorId, Status, OrderDate, ExpectedDeliveryDate, TotalAmount, Notes, " &
                    "CancelledBy, CancelledAt, CancellationReason, " &
                    "IsDeleted, DeletedBy, DeletedAt, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    $"FROM Pur_PurchaseOrders WHERE Id = @id LIMIT 1{lockSuffix};"
                cmd.Parameters.AddWithValue("@id", id)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        po = New PurchaseOrder() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                            .VendorId = reader.GetInt32Safe("VendorId"),
                            .Status = CType(reader.GetInt32Safe("Status"), PurchaseOrderStatus),
                            .OrderDate = reader.GetUtcDateTime("OrderDate"),
                            .ExpectedDeliveryDate = reader.GetNullableUtcDateTime("ExpectedDeliveryDate"),
                            .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                            .Notes = reader.GetNullableString("Notes"),
                            .CancelledBy = reader.GetNullableString("CancelledBy"),
                            .CancelledAt = reader.GetNullableUtcDateTime("CancelledAt"),
                            .CancellationReason = reader.GetNullableString("CancellationReason"),
                            .IsDeleted = reader.GetBooleanSafe("IsDeleted"),
                            .DeletedBy = reader.GetNullableString("DeletedBy"),
                            .DeletedAt = reader.GetNullableUtcDateTime("DeletedAt"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                            .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                            .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                            .RowVersion = reader.GetUInt64Safe("RowVersion")
                        }
                    End If
                End Using
            End Using

            If po Is Nothing Then
                Return Nothing
            End If

            Using vCmd As MySqlCommand = conn.CreateCommand()
                vCmd.Transaction = tx
                vCmd.CommandText = "SELECT Name FROM Pur_Vendors WHERE Id = @vendorId LIMIT 1;"
                vCmd.Parameters.AddWithValue("@vendorId", po.VendorId)
                Dim vName As Object = Await vCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                po.VendorName = If(vName IsNot Nothing AndAlso vName IsNot DBNull.Value, Convert.ToString(vName, CultureInfo.InvariantCulture), String.Empty)
            End Using

            Using lineCmd As MySqlCommand = conn.CreateCommand()
                lineCmd.Transaction = tx
                lineCmd.CommandText =
                    "SELECT l.Id, l.PurchaseOrderId, l.ProductId, l.ProductName, l.QuantityOrdered, l.UnitCost, l.LineTotal, " &
                    "COALESCE(p.DefaultVatTreatment, 0) AS DefaultVatTreatment, COALESCE(p.HasExpiry, 0) AS HasExpiry, " &
                    "l.CreatedBy, l.CreatedAt, l.ModifiedBy, l.ModifiedAt " &
                    "FROM Pur_PurchaseOrderLines l " &
                    "LEFT JOIN Inv_Products p ON p.Id = l.ProductId " &
                    "WHERE l.PurchaseOrderId = @poId ORDER BY l.Id ASC;"
                lineCmd.Parameters.AddWithValue("@poId", po.Id)

                Using reader As MySqlDataReader = Await lineCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        po.Lines.Add(New PurchaseOrderLine() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                            .ProductId = reader.GetInt32Safe("ProductId"),
                            .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                            .QuantityOrdered = reader.GetInt32Safe("QuantityOrdered"),
                            .UnitCost = reader.GetDecimalSafe("UnitCost"),
                            .LineTotal = reader.GetDecimalSafe("LineTotal"),
                            .DefaultVatTreatment = CType(reader.GetInt32Safe("DefaultVatTreatment"), VatTreatment),
                            .HasExpiry = reader.GetBooleanSafe("HasExpiry"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                            .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                            .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt")
                        })
                    End While
                End Using
            End Using

            Return po
        End Function

        Public Async Function InsertPurchaseOrderWithLinesAsync(
            tx As IPurchasingTransaction,
            po As PurchaseOrder,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertPurchaseOrderWithLinesAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim poId As Integer

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pur_PurchaseOrders " &
                    "(OrderNumber, VendorId, Status, OrderDate, ExpectedDeliveryDate, TotalAmount, Notes, IsDeleted, CreatedBy, CreatedAt, RowVersion) " &
                    "VALUES (@orderNumber, @vendorId, @status, @orderDate, @expDate, @totalAmount, @notes, 0, @createdBy, @createdAt, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@orderNumber", po.OrderNumber)
                cmd.Parameters.AddWithValue("@vendorId", po.VendorId)
                cmd.Parameters.AddWithValue("@status", CInt(po.Status))
                cmd.Parameters.AddWithValue("@orderDate", po.OrderDate)
                cmd.Parameters.AddWithValue("@expDate", ToDbValue(po.ExpectedDeliveryDate))
                cmd.Parameters.AddWithValue("@totalAmount", po.TotalAmount)
                cmd.Parameters.AddWithValue("@notes", ToDbValue(po.Notes))
                cmd.Parameters.AddWithValue("@createdBy", po.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", po.CreatedAt)
                poId = Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using

            Await InsertPurchaseOrderLinesAsync(mysqlTx, poId, po.Lines, ct).ConfigureAwait(False)
            Return poId
        End Function

        Public Async Function UpdateDraftPurchaseOrderWithLinesAsync(
            tx As IPurchasingTransaction,
            po As PurchaseOrder,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateDraftPurchaseOrderWithLinesAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim affected As Integer

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_PurchaseOrders " &
                    "SET VendorId = @vendorId, ExpectedDeliveryDate = @expDate, TotalAmount = @totalAmount, Notes = @notes, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0 AND Status = 1;"
                cmd.Parameters.AddWithValue("@vendorId", po.VendorId)
                cmd.Parameters.AddWithValue("@expDate", ToDbValue(po.ExpectedDeliveryDate))
                cmd.Parameters.AddWithValue("@totalAmount", po.TotalAmount)
                cmd.Parameters.AddWithValue("@notes", ToDbValue(po.Notes))
                cmd.Parameters.AddWithValue("@modBy", ToDbValue(po.ModifiedBy))
                cmd.Parameters.AddWithValue("@modAt", ToDbValue(po.ModifiedAt))
                cmd.Parameters.AddWithValue("@id", po.Id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                affected = Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using

            If affected = 0 Then
                Return 0
            End If

            Using delCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                delCmd.Transaction = mysqlTx.Transaction
                delCmd.CommandText = "DELETE FROM Pur_PurchaseOrderLines WHERE PurchaseOrderId = @poId;"
                delCmd.Parameters.AddWithValue("@poId", po.Id)
                Await delCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using

            Await InsertPurchaseOrderLinesAsync(mysqlTx, po.Id, po.Lines, ct).ConfigureAwait(False)
            Return affected
        End Function

        Private Shared Async Function InsertPurchaseOrderLinesAsync(
            mysqlTx As MySqlPurchasingTransaction,
            poId As Integer,
            lines As IEnumerable(Of PurchaseOrderLine),
            ct As CancellationToken) As Task

            For Each line As PurchaseOrderLine In lines
                Using lineCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    lineCmd.Transaction = mysqlTx.Transaction
                    lineCmd.CommandText =
                        "INSERT INTO Pur_PurchaseOrderLines " &
                        "(PurchaseOrderId, ProductId, ProductName, QuantityOrdered, UnitCost, LineTotal, CreatedBy, CreatedAt) " &
                        "VALUES (@poId, @productId, @productName, @qty, @unitCost, @lineTotal, @createdBy, @createdAt);"
                    lineCmd.Parameters.AddWithValue("@poId", poId)
                    lineCmd.Parameters.AddWithValue("@productId", line.ProductId)
                    lineCmd.Parameters.AddWithValue("@productName", line.ProductName)
                    lineCmd.Parameters.AddWithValue("@qty", line.QuantityOrdered)
                    lineCmd.Parameters.AddWithValue("@unitCost", line.UnitCost)
                    lineCmd.Parameters.AddWithValue("@lineTotal", line.LineTotal)
                    lineCmd.Parameters.AddWithValue("@createdBy", line.CreatedBy)
                    lineCmd.Parameters.AddWithValue("@createdAt", line.CreatedAt)
                    Await lineCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function TransitionPurchaseOrderStatusAsync(
            tx As IPurchasingTransaction,
            poId As Integer,
            expectedStatus As PurchaseOrderStatus,
            newStatus As PurchaseOrderStatus,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.TransitionPurchaseOrderStatusAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_PurchaseOrders " &
                    "SET Status = @newStatus, ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0 AND Status = @expectedStatus;"
                cmd.Parameters.AddWithValue("@newStatus", CInt(newStatus))
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", poId)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                cmd.Parameters.AddWithValue("@expectedStatus", CInt(expectedStatus))
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SoftDeleteDraftPurchaseOrderAsync(
            tx As IPurchasingTransaction,
            poId As Integer,
            expectedRowVersion As ULong,
            deletedBy As String,
            deletedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.SoftDeleteDraftPurchaseOrderAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_PurchaseOrders " &
                    "SET IsDeleted = 1, DeletedBy = @deletedBy, DeletedAt = @deletedAt, " &
                    "ModifiedBy = @deletedBy, ModifiedAt = @deletedAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0 AND Status = 1;"
                cmd.Parameters.AddWithValue("@deletedBy", deletedBy)
                cmd.Parameters.AddWithValue("@deletedAt", deletedAtUtc)
                cmd.Parameters.AddWithValue("@id", poId)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function CancelSubmittedPurchaseOrderAsync(
            tx As IPurchasingTransaction,
            poId As Integer,
            expectedRowVersion As ULong,
            cancelledBy As String,
            cancelledAtUtc As DateTime,
            reason As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.CancelSubmittedPurchaseOrderAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_PurchaseOrders " &
                    "SET Status = 6, CancelledBy = @cancelledBy, CancelledAt = @cancelledAt, CancellationReason = @reason, " &
                    "ModifiedBy = @cancelledBy, ModifiedAt = @cancelledAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0 AND Status = 2;"
                cmd.Parameters.AddWithValue("@cancelledBy", cancelledBy)
                cmd.Parameters.AddWithValue("@cancelledAt", cancelledAtUtc)
                cmd.Parameters.AddWithValue("@reason", reason)
                cmd.Parameters.AddWithValue("@id", poId)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function HasGoodsReceiptsForPoAsync(
            tx As IPurchasingTransaction,
            poId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasGoodsReceiptsForPoAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText = "SELECT 1 FROM Pur_GoodsReceipts WHERE PurchaseOrderId = @poId LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@poId", poId)
                Dim scalar As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value
            End Using
        End Function

        Public Async Function GetVatConfigurationAsync(
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IPurchaseOrderIntakeStore.GetVatConfigurationAsync

            Dim sql As String = "SELECT IsVatRegistered, VatRate, BusinessName, BusinessAddress, BusinessTIN FROM Pos_VatConfiguration WHERE Id = 1 LIMIT 1;"
            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return New VatConfigSnapshot() With {
                                .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                                .VatRate = reader.GetDecimalSafe("VatRate"),
                                .BusinessName = If(reader.GetNullableString("BusinessName"), String.Empty),
                                .BusinessAddress = If(reader.GetNullableString("BusinessAddress"), String.Empty),
                                .BusinessTIN = If(reader.GetNullableString("BusinessTIN"), String.Empty)
                            }
                        End If
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                                Return New VatConfigSnapshot() With {
                                    .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                                    .VatRate = reader.GetDecimalSafe("VatRate"),
                                    .BusinessName = If(reader.GetNullableString("BusinessName"), String.Empty),
                                    .BusinessAddress = If(reader.GetNullableString("BusinessAddress"), String.Empty),
                                    .BusinessTIN = If(reader.GetNullableString("BusinessTIN"), String.Empty)
                                }
                            End If
                        End Using
                    End Using
                End Using
            End If

            Return New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.1200D}
        End Function

        Public Async Function IsManilaPeriodOpenAsync(
            tx As IPurchasingTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.IsManilaPeriodOpenAsync

            Dim periodId As Integer? = Await GetOpenManilaPeriodIdAsync(tx, utcTimestamp, ct).ConfigureAwait(False)
            Return periodId.HasValue
        End Function

        Public Async Function GetOpenManilaPeriodIdAsync(
            tx As IPurchasingTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPurchaseOrderIntakeStore.GetOpenManilaPeriodIdAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, IsClosed FROM Acc_FinancialPeriods " &
                    "WHERE PeriodType = 'Monthly' AND StartDate <= @ts AND EndDate > @ts " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@ts", utcTimestamp)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        If Not reader.GetBooleanSafe("IsClosed") Then
                            Return reader.GetInt32Safe("Id")
                        End If
                    End If
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function HasFiledVatReturnAsync(
            tx As IPurchasingTransaction,
            manilaYear As Integer,
            manilaMonth As Integer,
            manilaQuarter As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasFiledVatReturnAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Acc_VatReturns " &
                    "WHERE Year = @year AND FilingStatus >= 2 " &
                    "AND ((PeriodType = 0 AND Period = @month) OR (PeriodType = 1 AND Period = @quarter)) " &
                    "LIMIT 1;"
                cmd.Parameters.AddWithValue("@year", manilaYear)
                cmd.Parameters.AddWithValue("@month", manilaMonth)
                cmd.Parameters.AddWithValue("@quarter", manilaQuarter)
                Dim scalar As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value
            End Using
        End Function

        Public Async Function InsertGoodsReceiptWithLinesAsync(
            tx As IPurchasingTransaction,
            receipt As GoodsReceipt,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertGoodsReceiptWithLinesAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim receiptId As Integer

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pur_GoodsReceipts " &
                    "(PurchaseOrderId, ReceiptNumber, ReceivedDate, ReceivedBy, SupplierInvoiceNumber, SupplierDeliveryReceiptNumber, Notes, CreatedBy, CreatedAt) " &
                    "VALUES (@poId, @receiptNumber, @receivedDate, @receivedBy, @invNo, @drNo, @notes, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@poId", receipt.PurchaseOrderId)
                cmd.Parameters.AddWithValue("@receiptNumber", receipt.ReceiptNumber)
                cmd.Parameters.AddWithValue("@receivedDate", receipt.ReceivedDate)
                cmd.Parameters.AddWithValue("@receivedBy", ToDbValue(receipt.ReceivedBy))
                cmd.Parameters.AddWithValue("@invNo", ToDbValue(receipt.SupplierInvoiceNumber))
                cmd.Parameters.AddWithValue("@drNo", ToDbValue(receipt.SupplierDeliveryReceiptNumber))
                cmd.Parameters.AddWithValue("@notes", ToDbValue(receipt.Notes))
                cmd.Parameters.AddWithValue("@createdBy", receipt.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", receipt.CreatedAt)
                receiptId = Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using

            For Each line As GoodsReceiptLine In receipt.Lines
                Using lineCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    lineCmd.Transaction = mysqlTx.Transaction
                    lineCmd.CommandText =
                        "INSERT INTO Pur_GoodsReceiptLines " &
                        "(GoodsReceiptId, ProductId, ProductName, QuantityOrdered, QuantityReceived, UnitCost, ExpiryDate, SupplierLotNumber, " &
                        "HasDiscrepancy, DiscrepancyNotes, VatClassification, VatableSales, VatAmount, CreatedBy, CreatedAt) " &
                        "VALUES (@receiptId, @productId, @productName, @qtyOrd, @qtyRec, @unitCost, @expiryDate, @lotNo, " &
                        "@hasDisc, @discNotes, @vatClass, @vatableSales, @vatAmount, @createdBy, @createdAt);"
                    lineCmd.Parameters.AddWithValue("@receiptId", receiptId)
                    lineCmd.Parameters.AddWithValue("@productId", line.ProductId)
                    lineCmd.Parameters.AddWithValue("@productName", line.ProductName)
                    lineCmd.Parameters.AddWithValue("@qtyOrd", line.QuantityOrdered)
                    lineCmd.Parameters.AddWithValue("@qtyRec", line.QuantityReceived)
                    lineCmd.Parameters.AddWithValue("@unitCost", line.UnitCost)
                    lineCmd.Parameters.AddWithValue("@expiryDate", ToDbValue(line.ExpiryDate))
                    lineCmd.Parameters.AddWithValue("@lotNo", ToDbValue(line.SupplierLotNumber))
                    lineCmd.Parameters.AddWithValue("@hasDisc", If(line.HasDiscrepancy, 1, 0))
                    lineCmd.Parameters.AddWithValue("@discNotes", ToDbValue(line.DiscrepancyNotes))
                    lineCmd.Parameters.AddWithValue("@vatClass", CInt(line.VatClassification))
                    lineCmd.Parameters.AddWithValue("@vatableSales", line.VatableSales)
                    lineCmd.Parameters.AddWithValue("@vatAmount", line.VatAmount)
                    lineCmd.Parameters.AddWithValue("@createdBy", line.CreatedBy)
                    lineCmd.Parameters.AddWithValue("@createdAt", line.CreatedAt)
                    Await lineCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next

            Return receiptId
        End Function

        Public Async Function InsertStockBatchesAndMovementsAsync(
            tx As IPurchasingTransaction,
            batches As IReadOnlyList(Of StockBatchInsertDto),
            movements As IReadOnlyList(Of StockMovementInsertDto),
            Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertStockBatchesAndMovementsAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)

            If batches IsNot Nothing Then
                For Each b As StockBatchInsertDto In batches
                    Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                        cmd.Transaction = mysqlTx.Transaction
                        cmd.CommandText =
                            "INSERT INTO Inv_StockBatches " &
                            "(ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SupplierLotNumber, " &
                            "SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt, RowVersion) " &
                            "VALUES (@productId, @qtyRec, @qtyRem, @unitCost, @initialGlCost, @remainingGlCost, @receiptDate, @expiryDate, @lotNo, " &
                            "@sourcePoId, @sourceApp, @createdBy, @createdAt, 1);"
                        cmd.Parameters.AddWithValue("@productId", b.ProductId)
                        cmd.Parameters.AddWithValue("@qtyRec", b.QuantityReceived)
                        cmd.Parameters.AddWithValue("@qtyRem", b.QuantityRemaining)
                        cmd.Parameters.AddWithValue("@unitCost", b.UnitCost)
                        cmd.Parameters.AddWithValue("@initialGlCost", b.InitialGlCost)
                        cmd.Parameters.AddWithValue("@remainingGlCost", b.RemainingGlCost)
                        cmd.Parameters.AddWithValue("@receiptDate", b.ReceiptDate)
                        cmd.Parameters.AddWithValue("@expiryDate", ToDbValue(b.ExpiryDate))
                        cmd.Parameters.AddWithValue("@lotNo", ToDbValue(b.SupplierLotNumber))
                        cmd.Parameters.AddWithValue("@sourcePoId", ToDbValue(b.SourcePurchaseOrderId))
                        cmd.Parameters.AddWithValue("@sourceApp", b.SourceApp)
                        cmd.Parameters.AddWithValue("@createdBy", b.CreatedBy)
                        cmd.Parameters.AddWithValue("@createdAt", b.CreatedAt)
                        Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                    End Using
                Next
            End If

            If movements IsNot Nothing Then
                For Each m As StockMovementInsertDto In movements
                    Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                        cmd.Transaction = mysqlTx.Transaction
                        cmd.CommandText =
                            "INSERT INTO Inv_StockMovements " &
                            "(ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) " &
                            "VALUES (@productId, @movementType, @qty, @occurredAt, @sourceApp, @createdBy, @createdAt);"
                        cmd.Parameters.AddWithValue("@productId", m.ProductId)
                        cmd.Parameters.AddWithValue("@movementType", m.MovementType)
                        cmd.Parameters.AddWithValue("@qty", m.Quantity)
                        cmd.Parameters.AddWithValue("@occurredAt", m.OccurredAt)
                        cmd.Parameters.AddWithValue("@sourceApp", m.SourceApp)
                        cmd.Parameters.AddWithValue("@createdBy", m.CreatedBy)
                        cmd.Parameters.AddWithValue("@createdAt", m.CreatedAt)
                        Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                    End Using
                Next
            End If
        End Function

        Public Async Function UpdateProductRetailPriceAsync(
            tx As IPurchasingTransaction,
            productId As Integer,
            newRetailPrice As Decimal,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateProductRetailPriceAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_Products " &
                    "SET RetailPrice = @newRetailPrice, ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0;"
                cmd.Parameters.AddWithValue("@newRetailPrice", newRetailPrice)
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", productId)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertProductPriceHistoryAsync(
            tx As IPurchasingTransaction,
            entry As ProductPriceHistoryInsertDto,
            Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertProductPriceHistoryAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_ProductPriceHistory " &
                    "(ProductId, OldPrice, NewPrice, ChangedAt, ChangedBy, AuthorizedBy, Reason) " &
                    "VALUES (@productId, @oldPrice, @newPrice, @changedAt, @changedBy, @authorizedBy, @reason);"
                cmd.Parameters.AddWithValue("@productId", entry.ProductId)
                cmd.Parameters.AddWithValue("@oldPrice", entry.OldPrice)
                cmd.Parameters.AddWithValue("@newPrice", entry.NewPrice)
                cmd.Parameters.AddWithValue("@changedAt", entry.ChangedAt)
                cmd.Parameters.AddWithValue("@changedBy", entry.ChangedBy)
                cmd.Parameters.AddWithValue("@authorizedBy", ToDbValue(entry.AuthorizedBy))
                cmd.Parameters.AddWithValue("@reason", ToDbValue(entry.Reason))
                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertPriceChangeAlertsAsync(
            tx As IPurchasingTransaction,
            alerts As IReadOnlyList(Of PriceChangeAlert),
            Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertPriceChangeAlertsAsync

            If alerts Is Nothing OrElse alerts.Count = 0 Then
                Return
            End If

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            For Each a As PriceChangeAlert In alerts
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pur_PriceChangeAlerts " &
                        "(ProductId, ProductName, VendorId, VendorName, PreviousUnitCost, NewUnitCost, " &
                        "ChangePercent, ChangeDirection, GoodsReceiptId, IsAcknowledged, AcknowledgedAt, CreatedBy, CreatedAt) " &
                        "VALUES (@productId, @productName, @vendorId, @vendorName, @prevCost, @newCost, " &
                        "@changePct, @direction, @receiptId, 0, NULL, @createdBy, @createdAt);"
                    cmd.Parameters.AddWithValue("@productId", a.ProductId)
                    cmd.Parameters.AddWithValue("@productName", a.ProductName)
                    cmd.Parameters.AddWithValue("@vendorId", a.VendorId)
                    cmd.Parameters.AddWithValue("@vendorName", a.VendorName)
                    cmd.Parameters.AddWithValue("@prevCost", a.PreviousUnitCost)
                    cmd.Parameters.AddWithValue("@newCost", a.NewUnitCost)
                    cmd.Parameters.AddWithValue("@changePct", a.ChangePercent)
                    cmd.Parameters.AddWithValue("@direction", a.ChangeDirection)
                    cmd.Parameters.AddWithValue("@receiptId", a.GoodsReceiptId)
                    cmd.Parameters.AddWithValue("@createdBy", a.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", a.CreatedAt)
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function GetPriceChangeAlertsAsync(
            Optional unacknowledgedOnly As Boolean = True,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert)) Implements IPurchaseOrderIntakeStore.GetPriceChangeAlertsAsync

            Dim results As New List(Of PriceChangeAlert)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = If(unacknowledgedOnly, " WHERE IsAcknowledged = 0", String.Empty)
                    cmd.CommandText =
                        "SELECT Id, ProductId, ProductName, VendorId, VendorName, PreviousUnitCost, NewUnitCost, " &
                        "ChangePercent, ChangeDirection, GoodsReceiptId, IsAcknowledged, AcknowledgedAt, " &
                        "CreatedBy, CreatedAt, ModifiedBy, ModifiedAt " &
                        $"FROM Pur_PriceChangeAlerts{whereSql} ORDER BY IsAcknowledged ASC, CreatedAt DESC, Id DESC;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(New PriceChangeAlert() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .VendorId = reader.GetInt32Safe("VendorId"),
                                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                                .PreviousUnitCost = reader.GetDecimalSafe("PreviousUnitCost"),
                                .NewUnitCost = reader.GetDecimalSafe("NewUnitCost"),
                                .ChangePercent = reader.GetDecimalSafe("ChangePercent"),
                                .ChangeDirection = If(reader.GetNullableString("ChangeDirection"), String.Empty),
                                .GoodsReceiptId = reader.GetInt32Safe("GoodsReceiptId"),
                                .IsAcknowledged = reader.GetBooleanSafe("IsAcknowledged"),
                                .AcknowledgedAt = reader.GetNullableUtcDateTime("AcknowledgedAt"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function AcknowledgePriceAlertAsync(
            tx As IPurchasingTransaction,
            alertId As Integer,
            acknowledgedBy As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.AcknowledgePriceAlertAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_PriceChangeAlerts " &
                    "SET IsAcknowledged = 1, AcknowledgedAt = @utcNow, ModifiedBy = @user, ModifiedAt = @utcNow " &
                    "WHERE Id = @id AND IsAcknowledged = 0;"
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                cmd.Parameters.AddWithValue("@user", acknowledgedBy)
                cmd.Parameters.AddWithValue("@id", alertId)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertAccountsPayableAsync(
            tx As IPurchasingTransaction,
            entry As AccountsPayableEntry,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayableAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pur_AccountsPayable " &
                    "(PurchaseOrderId, VendorId, InvoiceNumber, InvoiceDate, DueDate, TotalAmount, AmountPaid, Balance, IsPaid, Notes, CreatedBy, CreatedAt, RowVersion) " &
                    "VALUES (@poId, @vendorId, @invoiceNumber, @invoiceDate, @dueDate, @totalAmount, @amountPaid, @balance, @isPaid, @notes, @createdBy, @createdAt, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@poId", entry.PurchaseOrderId)
                cmd.Parameters.AddWithValue("@vendorId", entry.VendorId)
                cmd.Parameters.AddWithValue("@invoiceNumber", ToDbValue(entry.InvoiceNumber))
                cmd.Parameters.AddWithValue("@invoiceDate", entry.InvoiceDate)
                cmd.Parameters.AddWithValue("@dueDate", entry.DueDate)
                cmd.Parameters.AddWithValue("@totalAmount", entry.TotalAmount)
                cmd.Parameters.AddWithValue("@amountPaid", entry.AmountPaid)
                cmd.Parameters.AddWithValue("@balance", entry.Balance)
                cmd.Parameters.AddWithValue("@isPaid", If(entry.IsPaid, 1, 0))
                cmd.Parameters.AddWithValue("@notes", ToDbValue(entry.Notes))
                cmd.Parameters.AddWithValue("@createdBy", entry.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", entry.CreatedAt)
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetAccountsPayableAsync(
            filterMode As AccountsPayableFilter,
            manilaTodayStartUtc As DateTime,
            Optional vendorId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry)) Implements IPurchaseOrderIntakeStore.GetAccountsPayableAsync

            Dim results As New List(Of AccountsPayableEntry)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim clauses As New List(Of String)()
                    Select Case filterMode
                        Case AccountsPayableFilter.Outstanding
                            clauses.Add("ap.IsPaid = 0")
                        Case AccountsPayableFilter.Overdue
                            clauses.Add("ap.IsPaid = 0 AND ap.DueDate < @manilaTodayStartUtc")
                            cmd.Parameters.AddWithValue("@manilaTodayStartUtc", manilaTodayStartUtc)
                        Case AccountsPayableFilter.Paid
                            clauses.Add("ap.IsPaid = 1")
                    End Select
                    If vendorId.HasValue Then
                        clauses.Add("ap.VendorId = @vendorId")
                        cmd.Parameters.AddWithValue("@vendorId", vendorId.Value)
                    End If

                    Dim whereSql As String = If(clauses.Count > 0, " WHERE " & String.Join(" AND ", clauses), String.Empty)
                    cmd.CommandText =
                        "SELECT ap.Id, ap.PurchaseOrderId, COALESCE(po.OrderNumber, '') AS OrderNumber, " &
                        "ap.VendorId, COALESCE(v.Name, '') AS VendorName, ap.InvoiceNumber, ap.InvoiceDate, ap.DueDate, " &
                        "ap.TotalAmount, ap.AmountPaid, ap.CreditApplied, ap.Balance, ap.IsPaid, ap.Notes, " &
                        "ap.CreatedBy, ap.CreatedAt, ap.ModifiedBy, ap.ModifiedAt, ap.RowVersion " &
                        "FROM Pur_AccountsPayable ap " &
                        "LEFT JOIN Pur_PurchaseOrders po ON po.Id = ap.PurchaseOrderId " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = ap.VendorId " &
                        $"{whereSql} ORDER BY ap.IsPaid ASC, ap.DueDate ASC, ap.Id DESC;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapAccountsPayable(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetAccountsPayableByIdForUpdateAsync(
            tx As IPurchasingTransaction,
            apId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IPurchaseOrderIntakeStore.GetAccountsPayableByIdForUpdateAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim ap As AccountsPayableEntry = Nothing

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, PurchaseOrderId, VendorId, InvoiceNumber, InvoiceDate, DueDate, " &
                    "TotalAmount, AmountPaid, CreditApplied, Balance, IsPaid, Notes, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    "FROM Pur_AccountsPayable WHERE Id = @id LIMIT 1 FOR UPDATE;"
                cmd.Parameters.AddWithValue("@id", apId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        ap = New AccountsPayableEntry() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                            .VendorId = reader.GetInt32Safe("VendorId"),
                            .InvoiceNumber = reader.GetNullableString("InvoiceNumber"),
                            .InvoiceDate = reader.GetUtcDateTime("InvoiceDate"),
                            .DueDate = reader.GetUtcDateTime("DueDate"),
                            .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                            .AmountPaid = reader.GetDecimalSafe("AmountPaid"),
                            .CreditApplied = reader.GetDecimalSafe("CreditApplied"),
                            .Balance = reader.GetDecimalSafe("Balance"),
                            .IsPaid = reader.GetBooleanSafe("IsPaid"),
                            .Notes = reader.GetNullableString("Notes"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                            .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                            .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                            .RowVersion = reader.GetUInt64Safe("RowVersion")
                        }
                    End If
                End Using
            End Using

            If ap Is Nothing Then
                Return Nothing
            End If

            Using metaCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                metaCmd.Transaction = mysqlTx.Transaction
                metaCmd.CommandText =
                    "SELECT (SELECT OrderNumber FROM Pur_PurchaseOrders WHERE Id = @poId LIMIT 1) AS OrderNumber, " &
                    "(SELECT Name FROM Pur_Vendors WHERE Id = @vendorId LIMIT 1) AS VendorName;"
                metaCmd.Parameters.AddWithValue("@poId", ap.PurchaseOrderId)
                metaCmd.Parameters.AddWithValue("@vendorId", ap.VendorId)
                Using reader As MySqlDataReader = Await metaCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        ap.OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty)
                        ap.VendorName = If(reader.GetNullableString("VendorName"), String.Empty)
                    End If
                End Using
            End Using

            Return ap
        End Function

        Public Async Function UpdateAccountsPayableSettlementAsync(
            tx As IPurchasingTransaction,
            apId As Integer,
            newAmountPaid As Decimal,
            newBalance As Decimal,
            isPaid As Boolean,
            notes As String,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateAccountsPayableSettlementAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_AccountsPayable " &
                    "SET AmountPaid = @amountPaid, Balance = @balance, IsPaid = @isPaid, Notes = @notes, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@amountPaid", newAmountPaid)
                cmd.Parameters.AddWithValue("@balance", newBalance)
                cmd.Parameters.AddWithValue("@isPaid", If(isPaid, 1, 0))
                cmd.Parameters.AddWithValue("@notes", ToDbValue(notes))
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", apId)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertAccountsPayablePaymentAsync(
            tx As IPurchasingTransaction,
            payment As AccountsPayablePayment,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayablePaymentAsync

            If payment Is Nothing Then Throw New ArgumentNullException(NameOf(payment))
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pur_AccountsPayablePayments " &
                    "(AccountsPayableId, PaymentMethod, AmountPaid, ReferenceNumber, PaymentDateUtc, CreatedBy, CreatedAt) " &
                    "VALUES (@apId, @method, @amt, @refNo, @payDate, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@apId", payment.AccountsPayableId)
                cmd.Parameters.AddWithValue("@method", CInt(payment.PaymentMethod))
                cmd.Parameters.AddWithValue("@amt", payment.AmountPaid)
                cmd.Parameters.AddWithValue("@refNo", ToDbValue(payment.ReferenceNumber))
                cmd.Parameters.AddWithValue("@payDate", payment.PaymentDateUtc)
                cmd.Parameters.AddWithValue("@createdBy", payment.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", payment.CreatedAt)
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetAccountsPayablePaymentsAsync(
            apId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment)) Implements IPurchaseOrderIntakeStore.GetAccountsPayablePaymentsAsync

            Dim results As New List(Of AccountsPayablePayment)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, AccountsPayableId, PaymentMethod, AmountPaid, ReferenceNumber, PaymentDateUtc, CreatedBy, CreatedAt " &
                        "FROM Pur_AccountsPayablePayments " &
                        "WHERE AccountsPayableId = @apId " &
                        "ORDER BY PaymentDateUtc DESC, Id DESC;"
                    cmd.Parameters.AddWithValue("@apId", apId)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(New AccountsPayablePayment() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .AccountsPayableId = reader.GetInt32Safe("AccountsPayableId"),
                                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                                .AmountPaid = reader.GetDecimalSafe("AmountPaid"),
                                .ReferenceNumber = reader.GetNullableString("ReferenceNumber"),
                                .PaymentDateUtc = reader.GetUtcDateTime("PaymentDateUtc"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function GetApAgingSnapshotAsync(
            asOfUtcExclusive As DateTime,
            Optional vendorId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ApAgingRowDto)) Implements IPurchaseOrderIntakeStore.GetApAgingSnapshotAsync

            Dim results As New List(Of ApAgingRowDto)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim vendorClause As String = If(vendorId.HasValue, " AND ap.VendorId = @vendorId", String.Empty)
                    cmd.CommandText =
                        "SELECT ap.Id AS AccountsPayableId, ap.PurchaseOrderId, COALESCE(po.OrderNumber, '') AS OrderNumber, " &
                        "ap.VendorId, COALESCE(v.Name, '') AS VendorName, ap.InvoiceNumber, ap.InvoiceDate, ap.DueDate, " &
                        "ap.TotalAmount, COALESCE(p.PaidAmt, 0.00) AS PaidAsOfDate, " &
                        "ROUND(ap.TotalAmount - COALESCE(p.PaidAmt, 0.00) - COALESCE(rtv.CreditAmt, 0.00), 2) AS BalanceAsOfDate " &
                        "FROM Pur_AccountsPayable ap " &
                        "LEFT JOIN Pur_PurchaseOrders po ON po.Id = ap.PurchaseOrderId " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = ap.VendorId " &
                        "LEFT JOIN (" &
                        "    SELECT AccountsPayableId, COALESCE(SUM(AmountPaid), 0.00) AS PaidAmt " &
                        "    FROM Pur_AccountsPayablePayments " &
                        "    WHERE PaymentDateUtc < @asOfUtc " &
                        "    GROUP BY AccountsPayableId" &
                        ") p ON p.AccountsPayableId = ap.Id " &
                        "LEFT JOIN (" &
                        "    SELECT PurchaseOrderId, COALESCE(SUM(TotalGrossAmount), 0.00) AS CreditAmt " &
                        "    FROM Pur_VendorReturns " &
                        "    WHERE SettlementMode = 'ApCredit' AND ReturnDate < @asOfUtc " &
                        "    GROUP BY PurchaseOrderId" &
                        ") rtv ON rtv.PurchaseOrderId = ap.PurchaseOrderId " &
                        "WHERE ap.InvoiceDate < @asOfUtc " &
                        "AND ROUND(ap.TotalAmount - COALESCE(p.PaidAmt, 0.00) - COALESCE(rtv.CreditAmt, 0.00), 2) > 0.00" &
                        vendorClause &
                        " ORDER BY ap.InvoiceDate ASC, ap.Id ASC;"
                    cmd.Parameters.AddWithValue("@asOfUtc", asOfUtcExclusive)
                    If vendorId.HasValue Then
                        cmd.Parameters.AddWithValue("@vendorId", vendorId.Value)
                    End If

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(New ApAgingRowDto() With {
                                .AccountsPayableId = reader.GetInt32Safe("AccountsPayableId"),
                                .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                                .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                                .VendorId = reader.GetInt32Safe("VendorId"),
                                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                                .InvoiceNumber = reader.GetNullableString("InvoiceNumber"),
                                .InvoiceDate = reader.GetUtcDateTime("InvoiceDate"),
                                .DueDate = reader.GetUtcDateTime("DueDate"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .PaidAsOfDate = reader.GetDecimalSafe("PaidAsOfDate"),
                                .BalanceAsOfDate = reader.GetDecimalSafe("BalanceAsOfDate")
                            })
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function InsertJournalEntryAsync(
            tx As IPurchasingTransaction,
            draft As JournalPostingDraft,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertJournalEntryAsync

            If draft Is Nothing Then Throw New ArgumentNullException(NameOf(draft))
            If draft.Lines Is Nothing OrElse draft.Lines.Count < 2 OrElse draft.TotalDebit <> draft.TotalCredit Then
                Throw New InvalidOperationException("GL journal draft must contain at least two balanced lines.")
            End If

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim fiscalYear As Integer = ManilaBusinessClock.ToManila(draft.EntryDateUtc).Year
            Dim sourceApp As String = "VISTA.Procurement"
            Dim defaultPrefix As String = "JE-PUR"

            Dim seqPrefix As String = defaultPrefix
            Dim seqNextVal As Integer? = Nothing

            Using selSeq As MySqlCommand = mysqlTx.Connection.CreateCommand()
                selSeq.Transaction = mysqlTx.Transaction
                selSeq.CommandText =
                    "SELECT Prefix, NextValue FROM Acc_JournalSequences " &
                    "WHERE SourceApp = @app AND FiscalYear = @fy FOR UPDATE;"
                selSeq.Parameters.AddWithValue("@app", sourceApp)
                selSeq.Parameters.AddWithValue("@fy", fiscalYear)
                Using reader As MySqlDataReader = Await selSeq.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        seqPrefix = If(reader.GetNullableString("Prefix"), defaultPrefix)
                        seqNextVal = reader.GetInt32Safe("NextValue")
                    End If
                End Using
            End Using

            If Not seqNextVal.HasValue Then
                Using insSeq As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    insSeq.Transaction = mysqlTx.Transaction
                    insSeq.CommandText =
                        "INSERT IGNORE INTO Acc_JournalSequences (SourceApp, FiscalYear, Prefix, NextValue) " &
                        "VALUES (@app, @fy, @prefix, 1);"
                    insSeq.Parameters.AddWithValue("@app", sourceApp)
                    insSeq.Parameters.AddWithValue("@fy", fiscalYear)
                    insSeq.Parameters.AddWithValue("@prefix", defaultPrefix)
                    Await insSeq.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using

                Using reSelSeq As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    reSelSeq.Transaction = mysqlTx.Transaction
                    reSelSeq.CommandText =
                        "SELECT Prefix, NextValue FROM Acc_JournalSequences " &
                        "WHERE SourceApp = @app AND FiscalYear = @fy FOR UPDATE;"
                    reSelSeq.Parameters.AddWithValue("@app", sourceApp)
                    reSelSeq.Parameters.AddWithValue("@fy", fiscalYear)
                    Using reader As MySqlDataReader = Await reSelSeq.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            seqPrefix = If(reader.GetNullableString("Prefix"), defaultPrefix)
                            seqNextVal = reader.GetInt32Safe("NextValue")
                        End If
                    End Using
                End Using
            End If

            If Not seqNextVal.HasValue Then
                Throw New InvalidOperationException($"Unable to allocate GL journal sequence for ({sourceApp}, {fiscalYear}).")
            End If

            Using updSeq As MySqlCommand = mysqlTx.Connection.CreateCommand()
                updSeq.Transaction = mysqlTx.Transaction
                updSeq.CommandText =
                    "UPDATE Acc_JournalSequences SET NextValue = NextValue + 1 " &
                    "WHERE SourceApp = @app AND FiscalYear = @fy;"
                updSeq.Parameters.AddWithValue("@app", sourceApp)
                updSeq.Parameters.AddWithValue("@fy", fiscalYear)
                Await updSeq.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using

            Dim journalNumber As String = $"{seqPrefix}-{fiscalYear}-{seqNextVal.Value:D4}"
            Dim sourceRef As String = If(draft.SourceReference.Length > 80, draft.SourceReference.Substring(0, 80), draft.SourceReference)
            Dim description As String = If(draft.Description.Length > 255, draft.Description.Substring(0, 255), draft.Description)
            Dim createdAtUtc As DateTime = ManilaBusinessClock.UtcNow()

            Dim entryId As Integer
            Using insEntry As MySqlCommand = mysqlTx.Connection.CreateCommand()
                insEntry.Transaction = mysqlTx.Transaction
                insEntry.CommandText =
                    "INSERT INTO Acc_JournalEntries " &
                    "(JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, CreatedBy, CreatedAt) " &
                    "VALUES (@jno, @etype, @app, @sref, @pid, @edate, @desc, @cby, @cat); " &
                    "SELECT LAST_INSERT_ID();"
                insEntry.Parameters.AddWithValue("@jno", journalNumber)
                insEntry.Parameters.AddWithValue("@etype", CInt(draft.EntryType))
                insEntry.Parameters.AddWithValue("@app", sourceApp)
                insEntry.Parameters.AddWithValue("@sref", sourceRef)
                insEntry.Parameters.AddWithValue("@pid", draft.PeriodId)
                insEntry.Parameters.AddWithValue("@edate", draft.EntryDateUtc)
                insEntry.Parameters.AddWithValue("@desc", description)
                insEntry.Parameters.AddWithValue("@cby", draft.CreatedBy)
                insEntry.Parameters.AddWithValue("@cat", createdAtUtc)
                entryId = Convert.ToInt32(Await insEntry.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using

            For Each line As JournalPostingLine In draft.Lines
                Using insLine As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    insLine.Transaction = mysqlTx.Transaction
                    insLine.CommandText =
                        "INSERT INTO Acc_JournalEntryLines " &
                        "(JournalEntryId, AccountCode, Debit, Credit, LineMemo) " &
                        "VALUES (@jeId, @code, @dr, @cr, @memo);"
                    insLine.Parameters.AddWithValue("@jeId", entryId)
                    insLine.Parameters.AddWithValue("@code", line.AccountCode)
                    insLine.Parameters.AddWithValue("@dr", line.Debit)
                    insLine.Parameters.AddWithValue("@cr", line.Credit)
                    insLine.Parameters.AddWithValue("@memo", ToDbValue(line.LineMemo))
                    Await insLine.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next

            Return entryId
        End Function

        Public Async Function GetDashboardSummaryAsync(
            manilaTodayStartUtc As DateTime,
            sixMonthWindowStartUtc As DateTime,
            topVendorsLimit As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto) Implements IPurchaseOrderIntakeStore.GetDashboardSummaryAsync

            Dim summary As New PurchasingDashboardSummaryDto()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using kpiCmd As MySqlCommand = conn.CreateCommand()
                    kpiCmd.CommandText =
                        "SELECT " &
                        "COALESCE((SELECT SUM(Balance) FROM Pur_AccountsPayable WHERE IsPaid = 0), 0.0000) AS TotalOutstandingAp, " &
                        "COALESCE((SELECT SUM(Balance) FROM Pur_AccountsPayable WHERE IsPaid = 0 AND DueDate < @manilaTodayStartUtc), 0.0000) AS OverdueApAmount, " &
                        "(SELECT COUNT(*) FROM Pur_PurchaseOrders WHERE IsDeleted = 0 AND Status = 2) AS PendingDeliveriesCount, " &
                        "(SELECT COUNT(*) FROM Pur_ReorderSuggestions WHERE Status = 'Pending') AS PendingReordersCount, " &
                        "(SELECT COUNT(*) FROM Pur_PriceChangeAlerts WHERE IsAcknowledged = 0) AS UnacknowledgedPriceAlertsCount, " &
                        "(SELECT COUNT(*) FROM Pur_Vendors WHERE IsDeleted = 0) AS ActiveVendorsCount;"
                    kpiCmd.Parameters.AddWithValue("@manilaTodayStartUtc", manilaTodayStartUtc)
                    Using reader As MySqlDataReader = Await kpiCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            summary.TotalOutstandingAp = reader.GetDecimalSafe("TotalOutstandingAp")
                            summary.OverdueApAmount = reader.GetDecimalSafe("OverdueApAmount")
                            summary.PendingDeliveriesCount = reader.GetInt32Safe("PendingDeliveriesCount")
                            summary.PendingReordersCount = reader.GetInt32Safe("PendingReordersCount")
                            summary.UnacknowledgedPriceAlertsCount = reader.GetInt32Safe("UnacknowledgedPriceAlertsCount")
                            summary.ActiveVendorsCount = reader.GetInt32Safe("ActiveVendorsCount")
                        End If
                    End Using
                End Using

                Dim monthBuckets As New Dictionary(Of String, (TotalSpend As Decimal, OrderCount As Integer))(StringComparer.Ordinal)
                Using trendCmd As MySqlCommand = conn.CreateCommand()
                    trendCmd.CommandText =
                        "SELECT DATE_FORMAT(OrderDate + INTERVAL 8 HOUR, '%Y-%m') AS MonthKey, " &
                        "COALESCE(SUM(TotalAmount), 0.0000) AS TotalSpend, COUNT(*) AS OrderCount " &
                        "FROM Pur_PurchaseOrders " &
                        "WHERE IsDeleted = 0 AND Status IN (2, 3, 4, 5) AND OrderDate >= @sixMonthStart " &
                        "GROUP BY DATE_FORMAT(OrderDate + INTERVAL 8 HOUR, '%Y-%m') " &
                        "ORDER BY MonthKey ASC;"
                    trendCmd.Parameters.AddWithValue("@sixMonthStart", sixMonthWindowStartUtc)
                    Using reader As MySqlDataReader = Await trendCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim key As String = reader.GetNullableString("MonthKey")
                            If Not String.IsNullOrWhiteSpace(key) Then
                                monthBuckets(key) = (reader.GetDecimalSafe("TotalSpend"), reader.GetInt32Safe("OrderCount"))
                            End If
                        End While
                    End Using
                End Using

                Dim manilaStart As Date = ManilaBusinessClock.ToManila(sixMonthWindowStartUtc).Date
                Dim firstMonth As New Date(manilaStart.Year, manilaStart.Month, 1)
                Dim trendList As New List(Of MonthlySpendPointDto)(6)
                For i As Integer = 0 To 5
                    Dim m As Date = firstMonth.AddMonths(i)
                    Dim key As String = m.ToString("yyyy-MM", CultureInfo.InvariantCulture)
                    Dim bucket As (TotalSpend As Decimal, OrderCount As Integer) = Nothing
                    monthBuckets.TryGetValue(key, bucket)
                    trendList.Add(New MonthlySpendPointDto() With {
                        .MonthKey = key,
                        .MonthLabel = m.ToString("MMM yyyy", CultureInfo.InvariantCulture),
                        .TotalSpend = bucket.TotalSpend,
                        .OrderCount = bucket.OrderCount
                    })
                Next
                summary.MonthlyTrend = trendList

                Dim topList As New List(Of TopVendorSpendDto)()
                Using topCmd As MySqlCommand = conn.CreateCommand()
                    topCmd.CommandText =
                        "SELECT po.VendorId, COALESCE(v.Name, '') AS VendorName, " &
                        "COUNT(*) AS OrderCount, COALESCE(SUM(po.TotalAmount), 0.0000) AS TotalSpend " &
                        "FROM Pur_PurchaseOrders po " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = po.VendorId " &
                        "WHERE po.IsDeleted = 0 AND po.Status IN (2, 3, 4, 5) " &
                        "GROUP BY po.VendorId, v.Name " &
                        "ORDER BY TotalSpend DESC, VendorName ASC LIMIT @limit;"
                    topCmd.Parameters.AddWithValue("@limit", Math.Max(1, topVendorsLimit))
                    Using reader As MySqlDataReader = Await topCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            topList.Add(New TopVendorSpendDto() With {
                                .VendorId = reader.GetInt32Safe("VendorId"),
                                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                                .OrderCount = reader.GetInt32Safe("OrderCount"),
                                .TotalSpend = reader.GetDecimalSafe("TotalSpend")
                            })
                        End While
                    End Using
                End Using
                summary.TopVendors = topList

                Dim pendingList As New List(Of PendingDeliveryRowDto)()
                Using pendCmd As MySqlCommand = conn.CreateCommand()
                    pendCmd.CommandText =
                        "SELECT po.Id, po.OrderNumber, COALESCE(v.Name, '') AS VendorName, " &
                        "po.OrderDate, po.ExpectedDeliveryDate, po.Status, po.TotalAmount " &
                        "FROM Pur_PurchaseOrders po " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = po.VendorId " &
                        "WHERE po.IsDeleted = 0 AND po.Status = 2 " &
                        "ORDER BY po.ExpectedDeliveryDate IS NULL ASC, po.ExpectedDeliveryDate ASC, po.Id ASC;"
                    Using reader As MySqlDataReader = Await pendCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim expDate As DateTime? = reader.GetNullableUtcDateTime("ExpectedDeliveryDate")
                            pendingList.Add(New PendingDeliveryRowDto() With {
                                .PurchaseOrderId = reader.GetInt32Safe("Id"),
                                .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                                .OrderDate = reader.GetUtcDateTime("OrderDate"),
                                .ExpectedDeliveryDate = expDate,
                                .Status = CType(reader.GetInt32Safe("Status"), PurchaseOrderStatus),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .IsOverdue = expDate.HasValue AndAlso expDate.Value < manilaTodayStartUtc
                            })
                        End While
                    End Using
                End Using
                summary.PendingDeliveries = pendingList
            End Using

            Return summary
        End Function

        Private Shared Function MapPurchaseOrder(reader As MySqlDataReader) As PurchaseOrder
            Return New PurchaseOrder() With {
                .Id = reader.GetInt32Safe("Id"),
                .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                .VendorId = reader.GetInt32Safe("VendorId"),
                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                .Status = CType(reader.GetInt32Safe("Status"), PurchaseOrderStatus),
                .OrderDate = reader.GetUtcDateTime("OrderDate"),
                .ExpectedDeliveryDate = reader.GetNullableUtcDateTime("ExpectedDeliveryDate"),
                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                .Notes = reader.GetNullableString("Notes"),
                .CancelledBy = reader.GetNullableString("CancelledBy"),
                .CancelledAt = reader.GetNullableUtcDateTime("CancelledAt"),
                .CancellationReason = reader.GetNullableString("CancellationReason"),
                .IsDeleted = reader.GetBooleanSafe("IsDeleted"),
                .DeletedBy = reader.GetNullableString("DeletedBy"),
                .DeletedAt = reader.GetNullableUtcDateTime("DeletedAt"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function MapAccountsPayable(reader As MySqlDataReader) As AccountsPayableEntry
            Return New AccountsPayableEntry() With {
                .Id = reader.GetInt32Safe("Id"),
                .PurchaseOrderId = reader.GetInt32Safe("PurchaseOrderId"),
                .OrderNumber = If(reader.GetNullableString("OrderNumber"), String.Empty),
                .VendorId = reader.GetInt32Safe("VendorId"),
                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                .InvoiceNumber = reader.GetNullableString("InvoiceNumber"),
                .InvoiceDate = reader.GetUtcDateTime("InvoiceDate"),
                .DueDate = reader.GetUtcDateTime("DueDate"),
                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                .AmountPaid = reader.GetDecimalSafe("AmountPaid"),
                .CreditApplied = reader.GetDecimalSafe("CreditApplied"),
                .Balance = reader.GetDecimalSafe("Balance"),
                .IsPaid = reader.GetBooleanSafe("IsPaid"),
                .Notes = reader.GetNullableString("Notes"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Public Async Function InsertActivityLogAsync(
            tx As IPurchasingTransaction,
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertActivityLogAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            Await ActivityLogWriter.InsertInTransactionAsync(mysqlTx.Connection, mysqlTx.Transaction, entry, ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
