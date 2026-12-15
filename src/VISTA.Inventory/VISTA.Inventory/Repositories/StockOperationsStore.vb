Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Finance

Namespace Repositories
    Public NotInheritable Class StockOperationsStore
        Implements IStockOperationsStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function IsManilaPeriodOpenAsync(
            tx As IInventoryTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IStockOperationsStore.IsManilaPeriodOpenAsync

            Dim periodId As Integer? = Await GetOpenManilaPeriodIdAsync(tx, utcTimestamp, ct).ConfigureAwait(False)
            Return periodId.HasValue
        End Function

        Public Async Function GetOpenManilaPeriodIdAsync(
            tx As IInventoryTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IStockOperationsStore.GetOpenManilaPeriodIdAsync

            InventoryDateNormalization.EnsureUtc(utcTimestamp, NameOf(utcTimestamp))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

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

        Public Async Function GetExpectedAuditQuantityAsync(
            productId As Integer,
            manilaTodayStartUtc As DateTime,
            Optional tx As IInventoryTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.GetExpectedAuditQuantityAsync

            InventoryDateNormalization.EnsureUtc(manilaTodayStartUtc, NameOf(manilaTodayStartUtc))

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadExpectedAuditQuantityAsync(mysqlTx.Connection, mysqlTx.Transaction, productId, manilaTodayStartUtc, lockMode, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadExpectedAuditQuantityAsync(conn, Nothing, productId, manilaTodayStartUtc, RowLockMode.None, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadExpectedAuditQuantityAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            productId As Integer,
            manilaTodayStartUtc As DateTime,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of Integer)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT CAST(COALESCE(SUM(QuantityRemaining), 0) AS SIGNED) " &
                    "FROM Inv_StockBatches " &
                    "WHERE ProductId = @productId AND QuantityRemaining > 0 " &
                    "AND (ExpiryDate IS NULL OR ExpiryDate >= @manilaTodayStartUtc)" &
                    InventoryStoreSqlHelper.LockClause(lockMode) & ";"
                cmd.Parameters.AddWithValue("@productId", productId)
                cmd.Parameters.AddWithValue("@manilaTodayStartUtc", manilaTodayStartUtc)
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetBatchesForProductAsync(
            productId As Integer,
            Optional includeZeroRemaining As Boolean = False,
            Optional tx As IInventoryTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional unexpiredCutoffUtc As DateTime? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatch)) Implements IStockOperationsStore.GetBatchesForProductAsync

            If unexpiredCutoffUtc.HasValue Then
                InventoryDateNormalization.EnsureUtc(unexpiredCutoffUtc.Value, NameOf(unexpiredCutoffUtc))
            End If

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadBatchesForProductAsync(mysqlTx.Connection, mysqlTx.Transaction, productId, includeZeroRemaining, lockMode, unexpiredCutoffUtc, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadBatchesForProductAsync(conn, Nothing, productId, includeZeroRemaining, RowLockMode.None, unexpiredCutoffUtc, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadBatchesForProductAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            productId As Integer,
            includeZeroRemaining As Boolean,
            lockMode As RowLockMode,
            unexpiredCutoffUtc As DateTime?,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of StockBatch))

            Dim list As New List(Of StockBatch)()
            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, " &
                    "SourceApp, SourcePurchaseOrderId, SupplierLotNumber, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    "FROM Inv_StockBatches " &
                    "WHERE ProductId = @productId" &
                    If(includeZeroRemaining, String.Empty, " AND QuantityRemaining > 0") &
                    If(unexpiredCutoffUtc.HasValue, " AND (ExpiryDate IS NULL OR ExpiryDate >= @unexpiredCutoffUtc)", String.Empty) &
                    " ORDER BY ReceiptDate ASC, Id ASC" &
                    InventoryStoreSqlHelper.LockClause(lockMode) & ";"
                cmd.Parameters.AddWithValue("@productId", productId)
                If unexpiredCutoffUtc.HasValue Then
                    cmd.Parameters.AddWithValue("@unexpiredCutoffUtc", unexpiredCutoffUtc.Value)
                End If

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(MapBatch(reader))
                    End While
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetBatchByIdAsync(
            batchId As Integer,
            Optional tx As IInventoryTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of StockBatch) Implements IStockOperationsStore.GetBatchByIdAsync

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadBatchByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, batchId, lockMode, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadBatchByIdAsync(conn, Nothing, batchId, RowLockMode.None, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadBatchByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            batchId As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of StockBatch)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, " &
                    "SourceApp, SourcePurchaseOrderId, SupplierLotNumber, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    "FROM Inv_StockBatches WHERE Id = @batchId LIMIT 1" &
                    InventoryStoreSqlHelper.LockClause(lockMode) & ";"
                cmd.Parameters.AddWithValue("@batchId", batchId)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return MapBatch(reader)
                    End If
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function GetLatestRecordedUnitCostAsync(
            productId As Integer,
            Optional tx As IInventoryTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal?) Implements IStockOperationsStore.GetLatestRecordedUnitCostAsync

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadLatestCostAsync(mysqlTx.Connection, mysqlTx.Transaction, productId, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadLatestCostAsync(conn, Nothing, productId, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadLatestCostAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            productId As Integer,
            ct As CancellationToken) As Task(Of Decimal?)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT UnitCost FROM Inv_StockBatches " &
                    "WHERE ProductId = @productId " &
                    "ORDER BY ReceiptDate DESC, Id DESC LIMIT 1;"
                cmd.Parameters.AddWithValue("@productId", productId)

                Dim res As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                If res Is Nothing OrElse res Is DBNull.Value Then
                    Return Nothing
                End If
                Return Convert.ToDecimal(res)
            End Using
        End Function

        Public Async Function DeductBatchQuantityAsync(
            tx As IInventoryTransaction,
            batchId As Integer,
            quantityToDeduct As Integer,
            glCostToDeduct As Decimal,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.DeductBatchQuantityAsync

            InventoryDateNormalization.EnsureUtc(modifiedAtUtc, NameOf(modifiedAtUtc))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_StockBatches " &
                    "SET QuantityRemaining = QuantityRemaining - @qty, " &
                    "RemainingGlCost = CASE WHEN QuantityRemaining - @qty = 0 THEN 0.00 ELSE GREATEST(0.00, RemainingGlCost - @glCost) END, " &
                    "ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND QuantityRemaining >= @qty;"
                cmd.Parameters.AddWithValue("@qty", quantityToDeduct)
                cmd.Parameters.AddWithValue("@glCost", Math.Round(glCostToDeduct, 2, MidpointRounding.ToEven))
                cmd.Parameters.AddWithValue("@user", modifiedBy)
                cmd.Parameters.AddWithValue("@utcNow", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", batchId)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertSurplusBatchAsync(
            tx As IInventoryTransaction,
            batch As StockBatch,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertSurplusBatchAsync

            If batch Is Nothing Then Throw New ArgumentNullException(NameOf(batch))
            InventoryDateNormalization.EnsureUtc(batch.ReceiptDate, NameOf(batch.ReceiptDate))
            InventoryDateNormalization.EnsureUtc(batch.CreatedAt, NameOf(batch.CreatedAt))
            If batch.ExpiryDate.HasValue Then
                InventoryDateNormalization.EnsureUtc(batch.ExpiryDate.Value, NameOf(batch.ExpiryDate))
            End If
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_StockBatches " &
                    "(ProductId, QuantityReceived, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, SourcePurchaseOrderId, SourceApp, CreatedBy, CreatedAt) " &
                    "VALUES (@productId, @qtyRec, @qtyRem, @unitCost, @initialGlCost, @remainingGlCost, @receiptDate, @expiryDate, @sourcePoId, @sourceApp, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@productId", batch.ProductId)
                cmd.Parameters.AddWithValue("@qtyRec", batch.QuantityReceived)
                cmd.Parameters.AddWithValue("@qtyRem", batch.QuantityRemaining)
                cmd.Parameters.AddWithValue("@unitCost", batch.UnitCost)
                cmd.Parameters.AddWithValue("@initialGlCost", batch.InitialGlCost)
                cmd.Parameters.AddWithValue("@remainingGlCost", batch.RemainingGlCost)
                cmd.Parameters.AddWithValue("@receiptDate", batch.ReceiptDate)
                cmd.Parameters.AddWithValue("@expiryDate", InventoryStoreSqlHelper.ToDbValue(batch.ExpiryDate))
                cmd.Parameters.AddWithValue("@sourcePoId", InventoryStoreSqlHelper.ToDbValue(batch.SourcePurchaseOrderId))
                cmd.Parameters.AddWithValue("@sourceApp", batch.SourceApp)
                cmd.Parameters.AddWithValue("@createdBy", batch.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", batch.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function InsertJournalEntryAsync(
            tx As IInventoryTransaction,
            draft As JournalPostingDraft,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertJournalEntryAsync

            If draft Is Nothing Then Throw New ArgumentNullException(NameOf(draft))
            If draft.Lines Is Nothing OrElse draft.Lines.Count < 2 OrElse draft.TotalDebit <> draft.TotalCredit Then
                Throw New InvalidOperationException("GL journal draft must contain at least two balanced lines.")
            End If

            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Dim fiscalYear As Integer = ManilaBusinessClock.ToManila(draft.EntryDateUtc).Year
            Dim sourceApp As String = "VISTA.Inventory"
            Dim defaultPrefix As String = "JE-INV"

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
                    insLine.Parameters.AddWithValue("@memo", InventoryStoreSqlHelper.ToDbValue(line.LineMemo))
                    Await insLine.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next

            Return entryId
        End Function

        Public Async Function InsertStockMovementsAsync(
            tx As IInventoryTransaction,
            movements As IReadOnlyList(Of StockMovementInsertDto),
            Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertStockMovementsAsync

            If movements Is Nothing OrElse movements.Count = 0 Then Return
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            For Each mv As StockMovementInsertDto In movements
                InventoryDateNormalization.EnsureUtc(mv.OccurredAt, NameOf(mv.OccurredAt))
                InventoryDateNormalization.EnsureUtc(mv.CreatedAt, NameOf(mv.CreatedAt))
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Inv_StockMovements (ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) " &
                        "VALUES (@productId, @movementType, @quantity, @occurredAt, @sourceApp, @createdBy, @createdAt);"
                    cmd.Parameters.AddWithValue("@productId", mv.ProductId)
                    cmd.Parameters.AddWithValue("@movementType", mv.MovementType)
                    cmd.Parameters.AddWithValue("@quantity", mv.Quantity)
                    cmd.Parameters.AddWithValue("@occurredAt", mv.OccurredAt)
                    cmd.Parameters.AddWithValue("@sourceApp", mv.SourceApp)
                    cmd.Parameters.AddWithValue("@createdBy", mv.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", mv.CreatedAt)
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function InsertShrinkageRecordAsync(
            tx As IInventoryTransaction,
            record As ShrinkageRecord,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertShrinkageRecordAsync

            If record Is Nothing Then Throw New ArgumentNullException(NameOf(record))
            InventoryDateNormalization.EnsureUtc(record.RecordedDate, NameOf(record.RecordedDate))
            InventoryDateNormalization.EnsureUtc(record.CreatedAt, NameOf(record.CreatedAt))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_ShrinkageRecords " &
                    "(ProductId, StockBatchId, QuantityLost, UnitCost, TotalValue, Reason, Notes, RecordedDate, AuthorizedBy, CreatedBy, CreatedAt) " &
                    "VALUES (@productId, @batchId, @qtyLost, @unitCost, @totalVal, @reason, @notes, @recordedDate, @authorizedBy, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@productId", record.ProductId)
                cmd.Parameters.AddWithValue("@batchId", InventoryStoreSqlHelper.ToDbValue(record.StockBatchId))
                cmd.Parameters.AddWithValue("@qtyLost", record.QuantityLost)
                cmd.Parameters.AddWithValue("@unitCost", record.UnitCost)
                cmd.Parameters.AddWithValue("@totalVal", record.TotalValue)
                cmd.Parameters.AddWithValue("@reason", record.Reason)
                cmd.Parameters.AddWithValue("@notes", InventoryStoreSqlHelper.ToDbValue(record.Notes))
                cmd.Parameters.AddWithValue("@recordedDate", record.RecordedDate)
                cmd.Parameters.AddWithValue("@authorizedBy", InventoryStoreSqlHelper.ToDbValue(record.AuthorizedBy))
                cmd.Parameters.AddWithValue("@createdBy", record.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", record.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function InsertExpenseRecordAsync(
            tx As IInventoryTransaction,
            expense As ExpenseRecordInsertDto,
            Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertExpenseRecordAsync

            If expense Is Nothing Then Throw New ArgumentNullException(NameOf(expense))
            InventoryDateNormalization.EnsureUtc(expense.RecordDate, NameOf(expense.RecordDate))
            InventoryDateNormalization.EnsureUtc(expense.CreatedAt, NameOf(expense.CreatedAt))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Acc_ExpenseRecords " &
                    "(RecordDate, Category, Description, Amount, SourceApp, SourceReferenceId, CreatedBy, CreatedAt) " &
                    "VALUES (@recordDate, 'Shrinkage', @description, @amount, 'VISTA.Inventory', @sourceRefId, @createdBy, @createdAt);"
                cmd.Parameters.AddWithValue("@recordDate", expense.RecordDate)
                cmd.Parameters.AddWithValue("@description", expense.Description)
                cmd.Parameters.AddWithValue("@amount", expense.Amount)
                cmd.Parameters.AddWithValue("@sourceRefId", expense.SourceReferenceId)
                cmd.Parameters.AddWithValue("@createdBy", expense.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", expense.CreatedAt)
                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetShrinkageHistoryAsync(
            Optional productId As Integer? = Nothing,
            Optional limit As Integer = 200,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ShrinkageRecord)) Implements IStockOperationsStore.GetShrinkageHistoryAsync

            Dim list As New List(Of ShrinkageRecord)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT sr.Id, sr.ProductId, COALESCE(p.Name, '') AS ProductName, sr.StockBatchId, " &
                        "sr.QuantityLost, sr.UnitCost, sr.TotalValue, sr.Reason, sr.Notes, " &
                        "sr.RecordedDate, sr.AuthorizedBy, sr.CreatedBy, sr.CreatedAt " &
                        "FROM Inv_ShrinkageRecords sr " &
                        "LEFT JOIN Inv_Products p ON p.Id = sr.ProductId " &
                        If(productId.HasValue, "WHERE sr.ProductId = @productId ", String.Empty) &
                        "ORDER BY sr.RecordedDate DESC, sr.Id DESC LIMIT @limit;"
                    If productId.HasValue Then
                        cmd.Parameters.AddWithValue("@productId", productId.Value)
                    End If
                    cmd.Parameters.AddWithValue("@limit", limit)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(New ShrinkageRecord() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .StockBatchId = reader.GetNullableInt32("StockBatchId"),
                                .QuantityLost = reader.GetInt32Safe("QuantityLost"),
                                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                                .TotalValue = reader.GetDecimalSafe("TotalValue"),
                                .Reason = If(reader.GetNullableString("Reason"), String.Empty),
                                .Notes = If(reader.GetNullableString("Notes"), String.Empty),
                                .RecordedDate = reader.GetUtcDateTime("RecordedDate"),
                                .AuthorizedBy = reader.GetNullableString("AuthorizedBy"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetTotalShrinkageValueAsync(
            fromUtc As DateTime,
            toUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IStockOperationsStore.GetTotalShrinkageValueAsync

            InventoryDateNormalization.EnsureUtc(fromUtc, NameOf(fromUtc))
            InventoryDateNormalization.EnsureUtc(toUtcExclusive, NameOf(toUtcExclusive))

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COALESCE(SUM(TotalValue), 0.0000) " &
                        "FROM Inv_ShrinkageRecords " &
                        "WHERE RecordedDate >= @fromUtc AND RecordedDate < @toUtc;"
                    cmd.Parameters.AddWithValue("@fromUtc", fromUtc)
                    cmd.Parameters.AddWithValue("@toUtc", toUtcExclusive)
                    Return Convert.ToDecimal(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            End Using
        End Function

        Public Async Function InsertStockAuditRecordAsync(
            tx As IInventoryTransaction,
            audit As StockAuditRecord,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IStockOperationsStore.InsertStockAuditRecordAsync

            If audit Is Nothing Then Throw New ArgumentNullException(NameOf(audit))
            InventoryDateNormalization.EnsureUtc(audit.AuditedAt, NameOf(audit.AuditedAt))
            InventoryDateNormalization.EnsureUtc(audit.CreatedAt, NameOf(audit.CreatedAt))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_StockAuditRecords " &
                    "(ProductId, ExpectedQuantity, PhysicalCount, Variance, Reason, Notes, PerformedBy, AuditedAt, CreatedBy, CreatedAt) " &
                    "VALUES (@productId, @expectedQty, @physicalCount, @variance, @reason, @notes, @performedBy, @auditedAt, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@productId", audit.ProductId)
                cmd.Parameters.AddWithValue("@expectedQty", audit.ExpectedQuantity)
                cmd.Parameters.AddWithValue("@physicalCount", audit.PhysicalCount)
                cmd.Parameters.AddWithValue("@variance", audit.Variance)
                cmd.Parameters.AddWithValue("@reason", audit.Reason)
                cmd.Parameters.AddWithValue("@notes", InventoryStoreSqlHelper.ToDbValue(audit.Notes))
                cmd.Parameters.AddWithValue("@performedBy", audit.PerformedBy)
                cmd.Parameters.AddWithValue("@auditedAt", audit.AuditedAt)
                cmd.Parameters.AddWithValue("@createdBy", audit.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", audit.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetAuditHistoryAsync(
            Optional productId As Integer? = Nothing,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetAuditHistoryAsync

            Dim list As New List(Of StockAuditRecord)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT a.Id, a.ProductId, COALESCE(p.Name, '') AS ProductName, " &
                        "a.ExpectedQuantity, a.PhysicalCount, a.Variance, " &
                        "COALESCE((SELECT SUM(GREATEST(l.Debit, l.Credit)) FROM Acc_JournalEntries je INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = je.Id WHERE je.SourceApp = 'VISTA.Inventory' AND je.SourceReference = CONCAT('AUD-', a.Id) AND l.AccountCode = '5030'), 0.00) AS GlCostAdjusted, " &
                        "a.Reason, a.Notes, a.PerformedBy, a.AuditedAt, a.CreatedBy, a.CreatedAt " &
                        "FROM Inv_StockAuditRecords a " &
                        "LEFT JOIN Inv_Products p ON p.Id = a.ProductId " &
                        If(productId.HasValue, "WHERE a.ProductId = @productId ", String.Empty) &
                        "ORDER BY a.AuditedAt DESC, a.Id DESC LIMIT @limit;"
                    If productId.HasValue Then
                        cmd.Parameters.AddWithValue("@productId", productId.Value)
                    End If
                    cmd.Parameters.AddWithValue("@limit", limit)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapAuditRecord(reader))
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetLatestAuditPerProductAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockAuditRecord)) Implements IStockOperationsStore.GetLatestAuditPerProductAsync

            Dim list As New List(Of StockAuditRecord)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "WITH ranked AS ( " &
                        "    SELECT a.Id, a.ProductId, COALESCE(p.Name, '') AS ProductName, " &
                        "    a.ExpectedQuantity, a.PhysicalCount, a.Variance, " &
                        "    COALESCE((SELECT SUM(GREATEST(l.Debit, l.Credit)) FROM Acc_JournalEntries je INNER JOIN Acc_JournalEntryLines l ON l.JournalEntryId = je.Id WHERE je.SourceApp = 'VISTA.Inventory' AND je.SourceReference = CONCAT('AUD-', a.Id) AND l.AccountCode = '5030'), 0.00) AS GlCostAdjusted, " &
                        "    a.Reason, a.Notes, a.PerformedBy, a.AuditedAt, a.CreatedBy, a.CreatedAt, " &
                        "    ROW_NUMBER() OVER (PARTITION BY a.ProductId ORDER BY a.AuditedAt DESC, a.Id DESC) AS rn " &
                        "    FROM Inv_StockAuditRecords a " &
                        "    LEFT JOIN Inv_Products p ON p.Id = a.ProductId " &
                        ") " &
                        "SELECT Id, ProductId, ProductName, ExpectedQuantity, PhysicalCount, Variance, GlCostAdjusted, " &
                        "Reason, Notes, PerformedBy, AuditedAt, CreatedBy, CreatedAt " &
                        "FROM ranked WHERE rn = 1 " &
                        "ORDER BY AuditedAt DESC, Id DESC;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapAuditRecord(reader))
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetExpiryCandidateBatchesAsync(
            cutoffEndUtc As DateTime,
            Optional productId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpiryCandidateRow)) Implements IStockOperationsStore.GetExpiryCandidateBatchesAsync

            InventoryDateNormalization.EnsureUtc(cutoffEndUtc, NameOf(cutoffEndUtc))

            Dim list As New List(Of ExpiryCandidateRow)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT b.Id AS BatchId, b.ProductId, p.Name AS ProductName, p.Sku, COALESCE(p.Unit, '') AS Unit, " &
                        "b.QuantityRemaining, b.UnitCost, b.ReceiptDate, b.ExpiryDate, b.SourcePurchaseOrderId, b.SupplierLotNumber, b.RowVersion " &
                        "FROM Inv_StockBatches b " &
                        "INNER JOIN Inv_Products p ON p.Id = b.ProductId " &
                        "WHERE p.IsDeleted = 0 " &
                        "AND b.ExpiryDate IS NOT NULL " &
                        "AND b.QuantityRemaining > 0 " &
                        "AND b.ExpiryDate <= @cutoffEndUtc " &
                        If(productId.HasValue, "AND b.ProductId = @productId ", String.Empty) &
                        "ORDER BY b.ExpiryDate ASC, b.Id ASC;"
                    cmd.Parameters.AddWithValue("@cutoffEndUtc", cutoffEndUtc)
                    If productId.HasValue Then
                        cmd.Parameters.AddWithValue("@productId", productId.Value)
                    End If

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(New ExpiryCandidateRow() With {
                                .BatchId = reader.GetInt32Safe("BatchId"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                                .Unit = If(reader.GetNullableString("Unit"), String.Empty),
                                .QuantityRemaining = reader.GetInt32Safe("QuantityRemaining"),
                                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                                .ReceiptDate = reader.GetUtcDateTime("ReceiptDate"),
                                .ExpiryDate = reader.GetUtcDateTime("ExpiryDate"),
                                .SourcePurchaseOrderId = reader.GetNullableInt32("SourcePurchaseOrderId"),
                                .SupplierLotNumber = reader.GetNullableString("SupplierLotNumber"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Private Shared Function MapBatch(reader As MySqlDataReader) As StockBatch
            Return New StockBatch() With {
                .Id = reader.GetInt32Safe("Id"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .QuantityReceived = reader.GetInt32Safe("QuantityReceived"),
                .QuantityRemaining = reader.GetInt32Safe("QuantityRemaining"),
                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                .InitialGlCost = reader.GetDecimalSafe("InitialGlCost"),
                .RemainingGlCost = reader.GetDecimalSafe("RemainingGlCost"),
                .ReceiptDate = reader.GetUtcDateTime("ReceiptDate"),
                .ExpiryDate = reader.GetNullableUtcDateTime("ExpiryDate"),
                .SourceApp = If(reader.GetNullableString("SourceApp"), String.Empty),
                .SourcePurchaseOrderId = reader.GetNullableInt32("SourcePurchaseOrderId"),
                .SupplierLotNumber = reader.GetNullableString("SupplierLotNumber"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function MapAuditRecord(reader As MySqlDataReader) As StockAuditRecord
            Return New StockAuditRecord() With {
                .Id = reader.GetInt32Safe("Id"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                .ExpectedQuantity = reader.GetInt32Safe("ExpectedQuantity"),
                .PhysicalCount = reader.GetInt32Safe("PhysicalCount"),
                .Variance = reader.GetInt32Safe("Variance"),
                .GlCostAdjusted = reader.GetDecimalSafe("GlCostAdjusted"),
                .Reason = If(reader.GetNullableString("Reason"), String.Empty),
                .Notes = If(reader.GetNullableString("Notes"), String.Empty),
                .PerformedBy = If(reader.GetNullableString("PerformedBy"), String.Empty),
                .AuditedAt = reader.GetUtcDateTime("AuditedAt"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
            }
        End Function

        Public Async Function InsertActivityLogAsync(
            tx As IInventoryTransaction,
            entry As VISTA.Shared.Security.ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements IStockOperationsStore.InsertActivityLogAsync

            If entry Is Nothing Then Throw New ArgumentNullException(NameOf(entry))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Await VISTA.Shared.Security.ActivityLogWriter.InsertInTransactionAsync(
                mysqlTx.Connection,
                mysqlTx.Transaction,
                entry,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
