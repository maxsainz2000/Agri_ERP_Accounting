Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Security.Cryptography
Imports System.Text
Imports MySqlConnector
Imports VISTA.Shared.Data
Imports Xunit

Namespace Database
    <Trait("Category", "CUJ")>
    Public Class PosDbContractTests
        Private Shared Function RequireConnectionString(envName As String) As String
            Dim value As String = Environment.GetEnvironmentVariable(envName)
            Assert.False(String.IsNullOrWhiteSpace(value), $"Environment variable '{envName}' must be set for CUJ tests.")
            Return value
        End Function

        Private Shared Function ComputeSha256Hex(input As String) As String
            Dim bytes As Byte() = SHA256.HashData(Encoding.UTF8.GetBytes(input))
            Return Convert.ToHexString(bytes).ToLowerInvariant()
        End Function

        <Fact>
        Public Async Function SchemaVersionVerifier_PassesForVistaTestPos() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))
            Dim result = Await SchemaVersionVerifier.VerifyAsync(factory)
            Assert.True(result.IsValid, result.Message)
            Assert.True(result.AppliedCount >= 8)
            Assert.Equal("08_procurement_closed_loop.sql", result.LatestScript)
        End Function

        <Fact>
        Public Async Function VistaPos_BlocksSelectedPosVatWritesAndShowCreateView() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        For Each sql As String In {
                            "DELETE FROM Pos_VatConfiguration;",
                            "SHOW CREATE VIEW v_CurrentStock;",
                            "SHOW CREATE VIEW v_ProductCatalog;",
                            "SHOW CREATE VIEW v_InventoryValuation;"
                        }
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = sql
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1142, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function
        <Fact>
        Public Async Function VistaPos_AllowsActivityLogInsertAndBlocksSelectUpdateDelete() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        Using ins As MySqlCommand = conn.CreateCommand()
                            ins.Transaction = tx
                            ins.CommandText =
                                "INSERT INTO Sys_ActivityLogs (OccurredAt, SourceApp, Username, ActionType, Summary, MachineName, IsSuccess) " &
                                "VALUES (UTC_TIMESTAMP(6), 'VISTA.PointOfSale', 'cashier', 'TEST_PROBE', 'Grant probe', 'TESTHOST', 1);"
                            Assert.Equal(1, Await ins.ExecuteNonQueryAsync())
                        End Using

                        For Each sql As String In {
                            "SELECT COUNT(*) FROM Sys_ActivityLogs;",
                            "UPDATE Sys_ActivityLogs SET Summary = 'Tamper';",
                            "DELETE FROM Sys_ActivityLogs;"
                        }
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmd As MySqlCommand = conn.CreateCommand()
                                        cmd.Transaction = tx
                                        cmd.CommandText = sql
                                        Await cmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1142, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function VistaPos_AllowsScopedOpsAndBlocksUnauthorizedWrites() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Dim beforeIsVat As Boolean = False
                Dim beforeVatRate As Decimal = 0D
                Dim beforeNonVatRate As Decimal = 0D
                Dim beforeBusinessName As String = String.Empty
                Dim beforeVatRv As ULong = 0UL

                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        ' 1. Acc_FinancialPeriods LOCK IN SHARE MODE
                        Using fpCmd As MySqlCommand = conn.CreateCommand()
                            fpCmd.Transaction = tx
                            fpCmd.CommandText =
                                "SELECT Id, IsClosed FROM Acc_FinancialPeriods " &
                                "WHERE PeriodType = 'Monthly' AND StartDate <= UTC_TIMESTAMP(6) AND UTC_TIMESTAMP(6) < EndDate LOCK IN SHARE MODE;"
                            Using reader As MySqlDataReader = Await fpCmd.ExecuteReaderAsync()
                                Assert.True(Await reader.ReadAsync())
                                Assert.False(reader.GetBooleanSafe("IsClosed"))
                            End Using
                        End Using

                        ' 2. Synthetic Pos_SalesTransactions -> FOR UPDATE -> UPDATE
                        Dim txId As Long
                        Using insTx As MySqlCommand = conn.CreateCommand()
                            insTx.Transaction = tx
                            insTx.CommandText =
                                "INSERT INTO Pos_SalesTransactions " &
                                "(TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, CreatedBy, CreatedAt) " &
                                "VALUES ('TX-POS-CUJ-01', 'POS-01', UTC_TIMESTAMP(6), 1, 100.0000, 0.0000, 0.0000, 100.0000, 100.0000, 0.0000, 'cashier', UTC_TIMESTAMP(6)); " &
                                "SELECT LAST_INSERT_ID();"
                            txId = Convert.ToInt64(Await insTx.ExecuteScalarAsync())
                        End Using

                        Using lockTx As MySqlCommand = conn.CreateCommand()
                            lockTx.Transaction = tx
                            lockTx.CommandText = "SELECT Id FROM Pos_SalesTransactions WHERE Id = @id FOR UPDATE;"
                            lockTx.Parameters.AddWithValue("@id", txId)
                            Assert.Equal(txId, Convert.ToInt64(Await lockTx.ExecuteScalarAsync()))
                        End Using

                        Using updTx As MySqlCommand = conn.CreateCommand()
                            updTx.Transaction = tx
                            updTx.CommandText = "UPDATE Pos_SalesTransactions SET VoidReason = 'Test', RowVersion = RowVersion + 1 WHERE Id = @id;"
                            updTx.Parameters.AddWithValue("@id", txId)
                            Assert.Equal(1, Await updTx.ExecuteNonQueryAsync())
                        End Using

                        ' 3. LOCK IN SHARE MODE on Pos_SalesTransactionLines & Inv_SaleCogs
                        Using lockLines As MySqlCommand = conn.CreateCommand()
                            lockLines.Transaction = tx
                            lockLines.CommandText = "SELECT COUNT(*) FROM Pos_SalesTransactionLines WHERE TransactionId = @id LOCK IN SHARE MODE;"
                            lockLines.Parameters.AddWithValue("@id", txId)
                            Assert.Equal(0L, Convert.ToInt64(Await lockLines.ExecuteScalarAsync()))
                        End Using

                        Using lockCogs As MySqlCommand = conn.CreateCommand()
                            lockCogs.Transaction = tx
                            lockCogs.CommandText = "SELECT COUNT(*) FROM Inv_SaleCogs WHERE TransactionId = @id LOCK IN SHARE MODE;"
                            lockCogs.Parameters.AddWithValue("@id", txId)
                            Assert.Equal(0L, Convert.ToInt64(Await lockCogs.ExecuteScalarAsync()))
                        End Using

                        ' 4. Pos_VatConfiguration UPDATE (no-op preserving values)
                        Using snapVat As MySqlCommand = conn.CreateCommand()
                            snapVat.Transaction = tx
                            snapVat.CommandText = "SELECT IsVatRegistered, VatRate, NonVatPercentageTaxRate, BusinessName, RowVersion FROM Pos_VatConfiguration WHERE Id = 1;"
                            Using reader As MySqlDataReader = Await snapVat.ExecuteReaderAsync()
                                Assert.True(Await reader.ReadAsync())
                                beforeIsVat = reader.GetBooleanSafe("IsVatRegistered")
                                beforeVatRate = reader.GetDecimal("VatRate")
                                beforeNonVatRate = reader.GetDecimal("NonVatPercentageTaxRate")
                                beforeBusinessName = reader.GetString("BusinessName")
                                beforeVatRv = reader.GetUInt64Safe("RowVersion")
                            End Using
                        End Using

                        Using updVat As MySqlCommand = conn.CreateCommand()
                            updVat.Transaction = tx
                            updVat.CommandText = "UPDATE Pos_VatConfiguration SET VatRate = VatRate, RowVersion = RowVersion + 1 WHERE Id = 1;"
                            Assert.Equal(1, Await updVat.ExecuteNonQueryAsync())
                        End Using

                        Using checkVatInTx As MySqlCommand = conn.CreateCommand()
                            checkVatInTx.Transaction = tx
                            checkVatInTx.CommandText = "SELECT IsVatRegistered, VatRate, NonVatPercentageTaxRate, BusinessName, RowVersion FROM Pos_VatConfiguration WHERE Id = 1;"
                            Using reader As MySqlDataReader = Await checkVatInTx.ExecuteReaderAsync()
                                Assert.True(Await reader.ReadAsync())
                                Assert.Equal(beforeIsVat, reader.GetBooleanSafe("IsVatRegistered"))
                                Assert.Equal(beforeVatRate, reader.GetDecimal("VatRate"))
                                Assert.Equal(beforeNonVatRate, reader.GetDecimal("NonVatPercentageTaxRate"))
                                Assert.Equal(beforeBusinessName, reader.GetString("BusinessName"))
                                Assert.Equal(beforeVatRv + 1UL, reader.GetUInt64Safe("RowVersion"))
                            End Using
                        End Using

                        ' 5. Inv_StockBatches SELECT/UPDATE and Acc_RevenueRecords INSERT
                        Using selBatch As MySqlCommand = conn.CreateCommand()
                            selBatch.Transaction = tx
                            selBatch.CommandText = "SELECT COUNT(*) FROM Inv_StockBatches;"
                            Assert.True(Convert.ToInt64(Await selBatch.ExecuteScalarAsync()) >= 0L)
                        End Using

                        Using updBatch As MySqlCommand = conn.CreateCommand()
                            updBatch.Transaction = tx
                            updBatch.CommandText = "UPDATE Inv_StockBatches SET QuantityRemaining = QuantityRemaining, RowVersion = RowVersion + 1 WHERE Id = -1;"
                            Assert.Equal(0, Await updBatch.ExecuteNonQueryAsync())
                        End Using

                        Using insRev As MySqlCommand = conn.CreateCommand()
                            insRev.Transaction = tx
                            insRev.CommandText =
                                "INSERT INTO Acc_RevenueRecords " &
                                "(RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) " &
                                "VALUES (UTC_TIMESTAMP(6), @txId, 1, 1, 'Complete Fertilizer 14-14-14', 1, 100.0000, 0.0000, 100.0000, 80.0000, 20.0000, 'VISTA.PointOfSale', 'cashier', UTC_TIMESTAMP(6));"
                            insRev.Parameters.AddWithValue("@txId", txId)
                            Assert.Equal(1, Await insRev.ExecuteNonQueryAsync())
                        End Using

                        ' 6. Negative Error 1142 rejections
                        Dim deniedSqls As String() = {
                            "INSERT INTO Pos_VatConfiguration (Id, IsVatRegistered, VatRate, NonVatPercentageTaxRate, EffectiveFrom, CreatedBy, CreatedAt) VALUES (2, 0, 0.12, 0.03, UTC_TIMESTAMP(6), 'cashier', UTC_TIMESTAMP(6));",
                            "INSERT INTO Inv_StockBatches (ProductId, QuantityReceived, QuantityRemaining, UnitCost, ReceiptDate, SourceApp, CreatedBy, CreatedAt) VALUES (1, 1, 1, 10, UTC_TIMESTAMP(6), 'VISTA.PointOfSale', 'cashier', UTC_TIMESTAMP(6));",
                            "INSERT INTO Acc_ExpenseRecords (RecordDate, Category, Amount, SourceApp, CreatedBy, CreatedAt) VALUES (UTC_TIMESTAMP(6), 'Operating', 10, 'VISTA.PointOfSale', 'cashier', UTC_TIMESTAMP(6));",
                            "INSERT INTO Inv_ShrinkageRecords (ProductId, QuantityLost, UnitCost, TotalValue, Reason, RecordedDate, CreatedBy, CreatedAt) VALUES (1, 1, 10, 10, 'Test', UTC_TIMESTAMP(6), 'cashier', UTC_TIMESTAMP(6));",
                            "UPDATE Pos_SalesTransactionLines SET Quantity = 0;",
                            "UPDATE Pos_OfficialReceipts SET TotalAmount = 0;",
                            "DELETE FROM Pos_OfficialReceipts;",
                            "UPDATE Pos_ReceiptIntegrity SET CanonicalPayload = 'x';",
                            "DELETE FROM Pos_ReceiptIntegrity;",
                            "UPDATE Acc_JournalEntries SET Description = 'tamper' WHERE Id = 0;",
                            "DELETE FROM Acc_JournalEntries WHERE Id = 0;"
                        }
                        For Each sql As String In deniedSqls
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using badCmd As MySqlCommand = conn.CreateCommand()
                                        badCmd.Transaction = tx
                                        badCmd.CommandText = sql
                                        Await badCmd.ExecuteNonQueryAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1142, ex.Number)
                        Next
                    Finally
                        tx.Rollback()
                    End Try
                End Using

                ' Confirm Pos_VatConfiguration values remain unchanged post-rollback
                Using postVat As MySqlCommand = conn.CreateCommand()
                    postVat.CommandText = "SELECT IsVatRegistered, VatRate, NonVatPercentageTaxRate, BusinessName, RowVersion FROM Pos_VatConfiguration WHERE Id = 1;"
                    Using reader As MySqlDataReader = Await postVat.ExecuteReaderAsync()
                        Assert.True(Await reader.ReadAsync())
                        Assert.Equal(beforeIsVat, reader.GetBooleanSafe("IsVatRegistered"))
                        Assert.Equal(beforeVatRate, reader.GetDecimal("VatRate"))
                        Assert.Equal(beforeNonVatRate, reader.GetDecimal("NonVatPercentageTaxRate"))
                        Assert.Equal(beforeBusinessName, reader.GetString("BusinessName"))
                        Assert.Equal(beforeVatRv, reader.GetUInt64Safe("RowVersion"))
                    End Using
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function ConcurrentCheckouts_8WorkersBy25_ProduceGapFreeOrsAndUnbrokenSha256Chain() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))

            Dim anchorFiscalYear As Integer
            Dim anchorNextValue As Integer
            Dim anchorHash As String
            Dim maxReceiptIdBefore As Long
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = "SELECT FiscalYear, NextValue, LastIntegrityHash FROM Pos_ReceiptSequence WHERE Id = 1;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync()
                        Assert.True(Await reader.ReadAsync())
                        anchorFiscalYear = reader.GetInt32Safe("FiscalYear")
                        anchorNextValue = reader.GetInt32Safe("NextValue")
                        anchorHash = reader.GetString("LastIntegrityHash")
                    End Using
                End Using

                Using maxCmd As MySqlCommand = conn.CreateCommand()
                    maxCmd.CommandText = "SELECT COALESCE(MAX(Id), 0) FROM Pos_OfficialReceipts;"
                    maxReceiptIdBefore = Convert.ToInt64(Await maxCmd.ExecuteScalarAsync())
                End Using
            End Using

            ' 8 parallel workers x 25 checkouts = 200 commits WITHOUT DeadlockRetryHelper
            Dim workerTasks As New List(Of Task)()
            For w As Integer = 0 To 7
                Dim workerIndex As Integer = w
                workerTasks.Add(Task.Run(
                    Async Function() As Task
                        Dim terminalId As String = $"POS-{(workerIndex Mod 4) + 1:D2}"
                        For iter As Integer = 1 To 25
                            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                                    ' 1. Lock Pos_TransactionSequences for this terminal
                                    Dim txSeq As Integer
                                    Using txSeqCmd As MySqlCommand = conn.CreateCommand()
                                        txSeqCmd.Transaction = tx
                                        txSeqCmd.CommandText =
                                            "SELECT NextValue FROM Pos_TransactionSequences " &
                                            "WHERE TerminalId = @tid AND FiscalYear = @fy FOR UPDATE;"
                                        txSeqCmd.Parameters.AddWithValue("@tid", terminalId)
                                        txSeqCmd.Parameters.AddWithValue("@fy", anchorFiscalYear)
                                        txSeq = Convert.ToInt32(Await txSeqCmd.ExecuteScalarAsync())
                                    End Using

                                    Using updTxSeqCmd As MySqlCommand = conn.CreateCommand()
                                        updTxSeqCmd.Transaction = tx
                                        updTxSeqCmd.CommandText =
                                            "UPDATE Pos_TransactionSequences SET NextValue = NextValue + 1, ModifiedBy = 'stress', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 " &
                                            "WHERE TerminalId = @tid AND FiscalYear = @fy;"
                                        updTxSeqCmd.Parameters.AddWithValue("@tid", terminalId)
                                        updTxSeqCmd.Parameters.AddWithValue("@fy", anchorFiscalYear)
                                        Assert.Equal(1, Await updTxSeqCmd.ExecuteNonQueryAsync())
                                    End Using

                                    Dim txNumber As String = $"TX-{anchorFiscalYear}-{terminalId}-{txSeq:D6}"
                                    Dim txId As Long
                                    Using insTxCmd As MySqlCommand = conn.CreateCommand()
                                        insTxCmd.Transaction = tx
                                        insTxCmd.CommandText =
                                            "INSERT INTO Pos_SalesTransactions " &
                                            "(TransactionNumber, TerminalId, TransactionDate, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, AmountTendered, ChangeAmount, CreatedBy, CreatedAt) " &
                                            "VALUES (@txNum, @tid, UTC_TIMESTAMP(6), 1, 100.0000, 0.0000, 0.0000, 100.0000, 100.0000, 0.0000, 'cashier', UTC_TIMESTAMP(6)); " &
                                            "SELECT LAST_INSERT_ID();"
                                        insTxCmd.Parameters.AddWithValue("@txNum", txNumber)
                                        insTxCmd.Parameters.AddWithValue("@tid", terminalId)
                                        txId = Convert.ToInt64(Await insTxCmd.ExecuteScalarAsync())
                                    End Using

                                    ' 2. Lock singleton Pos_ReceiptSequence (Id = 1)
                                    Dim nextVal As Integer
                                    Dim prevHash As String = String.Empty
                                    Dim seqRowVersion As ULong
                                    Using lockOrCmd As MySqlCommand = conn.CreateCommand()
                                        lockOrCmd.Transaction = tx
                                        lockOrCmd.CommandText =
                                            "SELECT NextValue, LastIntegrityHash, RowVersion " &
                                            "FROM Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE;"
                                        Using reader As MySqlDataReader = Await lockOrCmd.ExecuteReaderAsync()
                                            Assert.True(Await reader.ReadAsync())
                                            nextVal = reader.GetInt32Safe("NextValue")
                                            prevHash = reader.GetString("LastIntegrityHash")
                                            seqRowVersion = reader.GetUInt64Safe("RowVersion")
                                        End Using
                                    End Using

                                    Dim orNumber As String = $"OR-{anchorFiscalYear}-{nextVal:D4}"
                                    Dim canonicalPayload As String = $"OR={orNumber}|TX={txNumber}|TOTAL=100.0000"
                                    Dim newHash As String = ComputeSha256Hex(canonicalPayload & prevHash)

                                    Dim receiptId As Long
                                    Using insOrCmd As MySqlCommand = conn.CreateCommand()
                                        insOrCmd.Transaction = tx
                                        insOrCmd.CommandText =
                                            "INSERT INTO Pos_OfficialReceipts " &
                                            "(TransactionId, ReceiptNumber, BusinessName, IssueDate, TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt) " &
                                            "VALUES (@txId, @orNum, 'Villon Farm Supply', UTC_TIMESTAMP(6), 100.0000, 0.0000, 0, @h, 'cashier', UTC_TIMESTAMP(6)); " &
                                            "SELECT LAST_INSERT_ID();"
                                        insOrCmd.Parameters.AddWithValue("@txId", txId)
                                        insOrCmd.Parameters.AddWithValue("@orNum", orNumber)
                                        insOrCmd.Parameters.AddWithValue("@h", newHash)
                                        receiptId = Convert.ToInt64(Await insOrCmd.ExecuteScalarAsync())
                                    End Using

                                    Using insIntCmd As MySqlCommand = conn.CreateCommand()
                                        insIntCmd.Transaction = tx
                                        insIntCmd.CommandText =
                                            "INSERT INTO Pos_ReceiptIntegrity " &
                                            "(ReceiptId, IntegrityHash, PreviousHash, RetentionExpiresAt, CanonicalPayload, CreatedBy, CreatedAt) " &
                                            "VALUES (@rid, @h, @prev, DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 10 YEAR), @payload, 'cashier', UTC_TIMESTAMP(6));"
                                        insIntCmd.Parameters.AddWithValue("@rid", receiptId)
                                        insIntCmd.Parameters.AddWithValue("@h", newHash)
                                        insIntCmd.Parameters.AddWithValue("@prev", prevHash)
                                        insIntCmd.Parameters.AddWithValue("@payload", canonicalPayload)
                                        Assert.Equal(1, Await insIntCmd.ExecuteNonQueryAsync())
                                    End Using

                                    Using updOrSeqCmd As MySqlCommand = conn.CreateCommand()
                                        updOrSeqCmd.Transaction = tx
                                        updOrSeqCmd.CommandText =
                                            "UPDATE Pos_ReceiptSequence " &
                                            "SET NextValue = @nextAfter, LastIntegrityHash = @h, ModifiedBy = 'stress', ModifiedAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 " &
                                            "WHERE Id = 1 AND RowVersion = @rv;"
                                        updOrSeqCmd.Parameters.AddWithValue("@nextAfter", nextVal + 1)
                                        updOrSeqCmd.Parameters.AddWithValue("@h", newHash)
                                        updOrSeqCmd.Parameters.AddWithValue("@rv", seqRowVersion)
                                        Assert.Equal(1, Await updOrSeqCmd.ExecuteNonQueryAsync())
                                    End Using

                                    Await tx.CommitAsync()
                                End Using
                            End Using
                        Next
                    End Function))
            Next

            Await Task.WhenAll(workerTasks)

            ' Verify 200 gap-free ORs and unbroken SHA-256 chain from starting anchor
            Using verifyConn As MySqlConnection = Await factory.OpenConnectionAsync()
                Dim chainRows As New List(Of (ReceiptNumber As String, IntegrityHash As String, PreviousHash As String, CanonicalPayload As String))()
                Using chainCmd As MySqlCommand = verifyConn.CreateCommand()
                    chainCmd.CommandText =
                        "SELECT r.ReceiptNumber, i.IntegrityHash, i.PreviousHash, i.CanonicalPayload " &
                        "FROM Pos_OfficialReceipts r " &
                        "INNER JOIN Pos_ReceiptIntegrity i ON i.ReceiptId = r.Id " &
                        "WHERE r.Id > @maxIdBefore " &
                        "ORDER BY r.Id ASC;"
                    chainCmd.Parameters.AddWithValue("@maxIdBefore", maxReceiptIdBefore)
                    Using reader As MySqlDataReader = Await chainCmd.ExecuteReaderAsync()
                        While Await reader.ReadAsync()
                            chainRows.Add((
                                reader.GetString("ReceiptNumber"),
                                reader.GetString("IntegrityHash"),
                                reader.GetString("PreviousHash"),
                                reader.GetString("CanonicalPayload")))
                        End While
                    End Using
                End Using

                Assert.Equal(200, chainRows.Count)
                Dim expectedPrev As String = anchorHash
                For i As Integer = 0 To chainRows.Count - 1
                    Dim expectedOr As String = $"OR-{anchorFiscalYear}-{anchorNextValue + i:D4}"
                    Assert.Equal(expectedOr, chainRows(i).ReceiptNumber)
                    Assert.Equal(expectedPrev, chainRows(i).PreviousHash)
                    Assert.Equal(ComputeSha256Hex(chainRows(i).CanonicalPayload & expectedPrev), chainRows(i).IntegrityHash)
                    expectedPrev = chainRows(i).IntegrityHash
                Next

                Using finalSeqCmd As MySqlCommand = verifyConn.CreateCommand()
                    finalSeqCmd.CommandText = "SELECT NextValue, LastIntegrityHash FROM Pos_ReceiptSequence WHERE Id = 1;"
                    Using reader As MySqlDataReader = Await finalSeqCmd.ExecuteReaderAsync()
                        Assert.True(Await reader.ReadAsync())
                        Assert.Equal(anchorNextValue + 200, reader.GetInt32Safe("NextValue"))
                        Assert.Equal(expectedPrev, reader.GetString("LastIntegrityHash"))
                    End Using
                End Using
            End Using
        End Function

        <Fact>
        Public Async Function ReceiptSequenceLockContention_RaisesError1205BeforeCommandTimeout() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))
            Dim lockAcquired As New TaskCompletionSource(Of Boolean)(TaskCreationOptions.RunContinuationsAsynchronously)
            Dim releaseLock As New TaskCompletionSource(Of Boolean)(TaskCreationOptions.RunContinuationsAsynchronously)

            Dim holderTask As Task = Task.Run(
                Async Function() As Task
                    Using connA As MySqlConnection = Await factory.OpenConnectionAsync()
                        Using txA As MySqlTransaction = Await connA.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                            Try
                                Using cmdA As MySqlCommand = connA.CreateCommand()
                                    cmdA.Transaction = txA
                                    cmdA.CommandText = "SELECT Id FROM Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE;"
                                    Await cmdA.ExecuteScalarAsync()
                                End Using
                                lockAcquired.TrySetResult(True)
                                Await Task.WhenAny(releaseLock.Task, Task.Delay(TimeSpan.FromSeconds(6)))
                            Finally
                                txA.Rollback()
                            End Try
                        End Using
                    End Using
                End Function)

            Await lockAcquired.Task

            Try
                Using connB As MySqlConnection = Await factory.OpenConnectionAsync()
                    Using txB As MySqlTransaction = Await connB.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                        Try
                            Dim ex As MySqlException = Await Assert.ThrowsAsync(Of MySqlException)(
                                Async Function() As Task
                                    Using cmdB As MySqlCommand = connB.CreateCommand()
                                        cmdB.Transaction = txB
                                        cmdB.CommandText = "SELECT Id FROM Pos_ReceiptSequence WHERE Id = 1 FOR UPDATE;"
                                        Await cmdB.ExecuteScalarAsync()
                                    End Using
                                End Function)
                            Assert.Equal(1205, ex.Number)
                        Finally
                            txB.Rollback()
                        End Try
                    End Using
                End Using
            Finally
                releaseLock.TrySetResult(True)
                holderTask.GetAwaiter().GetResult()
            End Try
        End Function

        <Fact>
        Public Async Function VistaPos_AllowsPaymentIntentsShiftsAndVatShareLock() As Task
            Dim factory As New DbConnectionFactory(RequireConnectionString("VISTA_TEST_CONN_POS"))
            Using conn As MySqlConnection = Await factory.OpenConnectionAsync()
                Using tx As MySqlTransaction = Await conn.BeginTransactionAsync(IsolationLevel.ReadCommitted)
                    Try
                        ' 1. Acc_VatReturns LOCK IN SHARE MODE
                        Using vatCmd As MySqlCommand = conn.CreateCommand()
                            vatCmd.Transaction = tx
                            vatCmd.CommandText = "SELECT COUNT(*) FROM Acc_VatReturns WHERE FilingStatus >= 2 LOCK IN SHARE MODE;"
                            Assert.True(Convert.ToInt64(Await vatCmd.ExecuteScalarAsync()) >= 0L)
                        End Using

                        ' 2. Pos_CashierShifts INSERT -> SELECT -> UPDATE
                        Dim shiftId As Integer
                        Using insShift As MySqlCommand = conn.CreateCommand()
                            insShift.Transaction = tx
                            insShift.CommandText =
                                "INSERT INTO Pos_CashierShifts (TerminalId, CashierUserId, Status, OpeningFloat, OpenedAtUtc, RowVersion) " &
                                "VALUES ('POS-CONTRACT', 6, 1, 500.00, UTC_TIMESTAMP(6), 1); SELECT LAST_INSERT_ID();"
                            shiftId = Convert.ToInt32(Await insShift.ExecuteScalarAsync())
                        End Using

                        ' 3. Pos_PaymentIntents INSERT -> SELECT -> UPDATE
                        Dim intentId As Integer
                        Using insIntent As MySqlCommand = conn.CreateCommand()
                            insIntent.Transaction = tx
                            insIntent.CommandText =
                                "INSERT INTO Pos_PaymentIntents " &
                                "(TerminalId, ShiftId, PaymentMethod, Amount, CartSnapshotJson, GatewayProvider, GatewaySessionId, Status, ExpiresAt, CreatedBy, CreatedAtUtc, RowVersion) " &
                                "VALUES ('POS-CONTRACT', @sid, 2, 100.00, '{}', 'Xendit', 'inv_contract_1', 'Pending', DATE_ADD(UTC_TIMESTAMP(6), INTERVAL 3 MINUTE), 'cashier', UTC_TIMESTAMP(6), 1); " &
                                "SELECT LAST_INSERT_ID();"
                            insIntent.Parameters.AddWithValue("@sid", shiftId)
                            intentId = Convert.ToInt32(Await insIntent.ExecuteScalarAsync())
                        End Using

                        Using updIntent As MySqlCommand = conn.CreateCommand()
                            updIntent.Transaction = tx
                            updIntent.CommandText = "UPDATE Pos_PaymentIntents SET Status = 'Cancelled', CancelledAt = UTC_TIMESTAMP(6), RowVersion = RowVersion + 1 WHERE Id = @id;"
                            updIntent.Parameters.AddWithValue("@id", intentId)
                            Assert.Equal(1, Await updIntent.ExecuteNonQueryAsync())
                        End Using
                    Finally
                        tx.Rollback()
                    End Try
                End Using
            End Using
        End Function
    End Class
End Namespace
