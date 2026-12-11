Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class PosShiftAndPaymentIntentStore
        Implements IPosShiftStore, IPosPaymentIntentStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetOpenShiftForTerminalAsync(
            terminalId As String,
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetOpenShiftForTerminalAsync

            Dim trimmed As String = If(terminalId, String.Empty).Trim()
            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadOpenShiftAsync(conn, Nothing, trimmed, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadOpenShiftAsync(mysqlTx.Connection, mysqlTx.Transaction, trimmed, lockMode, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadOpenShiftAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            terminalId As String,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of CashierShift)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT s.Id, s.TerminalId, s.CashierUserId, COALESCE(u1.Username, '') AS CashierUsername, " &
                    "s.Status, s.OpeningFloat, s.ExpectedCash, s.ClosingFloat, s.CashVariance, " &
                    "s.OpenedAtUtc, s.ClosedAtUtc, s.ClosedByUserId, u2.Username AS ClosedByUsername, s.Notes, s.RowVersion " &
                    "FROM Pos_CashierShifts s " &
                    "LEFT JOIN Sys_UserAccounts u1 ON u1.Id = s.CashierUserId " &
                    "LEFT JOIN Sys_UserAccounts u2 ON u2.Id = s.ClosedByUserId " &
                    "WHERE s.ActiveTerminalId = @tid " &
                    $"LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@tid", terminalId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then Return Nothing
                    Return MapShift(reader)
                End Using
            End Using
        End Function

        Public Async Function GetShiftByIdAsync(
            shiftId As Integer,
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of CashierShift) Implements IPosShiftStore.GetShiftByIdAsync

            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadShiftByIdAsync(conn, Nothing, shiftId, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadShiftByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, shiftId, lockMode, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadShiftByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            shiftId As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of CashierShift)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT s.Id, s.TerminalId, s.CashierUserId, COALESCE(u1.Username, '') AS CashierUsername, " &
                    "s.Status, s.OpeningFloat, s.ExpectedCash, s.ClosingFloat, s.CashVariance, " &
                    "s.OpenedAtUtc, s.ClosedAtUtc, s.ClosedByUserId, u2.Username AS ClosedByUsername, s.Notes, s.RowVersion " &
                    "FROM Pos_CashierShifts s " &
                    "LEFT JOIN Sys_UserAccounts u1 ON u1.Id = s.CashierUserId " &
                    "LEFT JOIN Sys_UserAccounts u2 ON u2.Id = s.ClosedByUserId " &
                    "WHERE s.Id = @id " &
                    $"LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@id", shiftId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then Return Nothing
                    Return MapShift(reader)
                End Using
            End Using
        End Function

        Public Async Function GetShiftHistoryAsync(
            Optional terminalId As String = Nothing,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CashierShift)) Implements IPosShiftStore.GetShiftHistoryAsync

            Dim safeLimit As Integer = If(limit <= 0, 100, Math.Min(limit, 500))
            Dim trimmed As String = If(terminalId, String.Empty).Trim()

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = If(String.IsNullOrEmpty(trimmed), String.Empty, "WHERE s.TerminalId = @tid ")
                    If Not String.IsNullOrEmpty(trimmed) Then
                        cmd.Parameters.AddWithValue("@tid", trimmed)
                    End If
                    cmd.CommandText =
                        "SELECT s.Id, s.TerminalId, s.CashierUserId, COALESCE(u1.Username, '') AS CashierUsername, " &
                        "s.Status, s.OpeningFloat, s.ExpectedCash, s.ClosingFloat, s.CashVariance, " &
                        "s.OpenedAtUtc, s.ClosedAtUtc, s.ClosedByUserId, u2.Username AS ClosedByUsername, s.Notes, s.RowVersion " &
                        "FROM Pos_CashierShifts s " &
                        "LEFT JOIN Sys_UserAccounts u1 ON u1.Id = s.CashierUserId " &
                        "LEFT JOIN Sys_UserAccounts u2 ON u2.Id = s.ClosedByUserId " &
                        $"{whereSql}ORDER BY s.OpenedAtUtc DESC, s.Id DESC LIMIT @lim;"
                    cmd.Parameters.AddWithValue("@lim", safeLimit)

                    Dim list As New List(Of CashierShift)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapShift(reader))
                        End While
                    End Using
                    Return list
                End Using
            End Using
        End Function

        Public Async Function InsertShiftAsync(
            tx As IPosTransaction,
            shift As CashierShift,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosShiftStore.InsertShiftAsync

            If shift Is Nothing Then Throw New ArgumentNullException(NameOf(shift))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pos_CashierShifts " &
                        "(TerminalId, CashierUserId, Status, OpeningFloat, OpenedAtUtc, Notes, RowVersion) " &
                        "VALUES (@tid, @uid, @status, @openFloat, @openedAt, @notes, 1); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@tid", shift.TerminalId)
                    cmd.Parameters.AddWithValue("@uid", shift.CashierUserId)
                    cmd.Parameters.AddWithValue("@status", CInt(shift.Status))
                    cmd.Parameters.AddWithValue("@openFloat", shift.OpeningFloat)
                    cmd.Parameters.AddWithValue("@openedAt", PosDateNormalization.EnsureUtc(shift.OpenedAtUtc, NameOf(shift.OpenedAtUtc)))
                    cmd.Parameters.AddWithValue("@notes", PosStoreSqlHelper.ToDbValue(shift.Notes))
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException($"Terminal '{shift.TerminalId}' already has an open cashier shift.", ex)
            End Try
        End Function

        Public Async Function CloseShiftAsync(
            tx As IPosTransaction,
            shiftId As Integer,
            expectedRowVersion As ULong,
            expectedCash As Decimal,
            closingFloat As Decimal,
            cashVariance As Decimal,
            closedByUserId As Integer,
            closedAtUtc As DateTime,
            notes As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosShiftStore.CloseShiftAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_CashierShifts " &
                    "SET Status = @closedStatus, ExpectedCash = @expCash, ClosingFloat = @closeFloat, CashVariance = @variance, " &
                    "ClosedByUserId = @closedBy, ClosedAtUtc = @closedAt, Notes = @notes, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND Status = @openStatus;"
                cmd.Parameters.AddWithValue("@closedStatus", CInt(CashierShiftStatus.Closed))
                cmd.Parameters.AddWithValue("@openStatus", CInt(CashierShiftStatus.Open))
                cmd.Parameters.AddWithValue("@expCash", expectedCash)
                cmd.Parameters.AddWithValue("@closeFloat", closingFloat)
                cmd.Parameters.AddWithValue("@variance", cashVariance)
                cmd.Parameters.AddWithValue("@closedBy", closedByUserId)
                cmd.Parameters.AddWithValue("@closedAt", PosDateNormalization.EnsureUtc(closedAtUtc, NameOf(closedAtUtc)))
                cmd.Parameters.AddWithValue("@notes", PosStoreSqlHelper.ToDbValue(notes))
                cmd.Parameters.AddWithValue("@id", shiftId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetShiftCashActivityTotalsAsync(
            shiftId As Integer,
            Optional tx As IPosTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of ShiftCashActivityTotals) Implements IPosShiftStore.GetShiftCashActivityTotalsAsync

            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadShiftCashActivityTotalsAsync(conn, Nothing, shiftId, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadShiftCashActivityTotalsAsync(mysqlTx.Connection, mysqlTx.Transaction, shiftId, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadShiftCashActivityTotalsAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            shiftId As Integer,
            ct As CancellationToken) As Task(Of ShiftCashActivityTotals)

            Dim totals As New ShiftCashActivityTotals()

            Using salesCmd As MySqlCommand = conn.CreateCommand()
                salesCmd.Transaction = tx
                salesCmd.CommandText =
                    "SELECT PaymentMethod, IsVoided, COUNT(*) AS TxCount, COALESCE(SUM(TotalAmount), 0.00) AS TotalAmt " &
                    "FROM Pos_SalesTransactions " &
                    "WHERE ShiftId = @sid " &
                    "GROUP BY PaymentMethod, IsVoided;"
                salesCmd.Parameters.AddWithValue("@sid", shiftId)
                Using reader As MySqlDataReader = Await salesCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim isVoided As Boolean = reader.GetBooleanSafe("IsVoided")
                        Dim cnt As Integer = reader.GetInt32Safe("TxCount")
                        Dim amt As Decimal = reader.GetDecimalSafe("TotalAmt")
                        If isVoided Then
                            totals.VoidedCount += cnt
                            totals.VoidedTotal += amt
                        Else
                            Dim method As PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod)
                            Select Case method
                                Case PaymentMethod.Cash
                                    totals.CashSalesCount += cnt
                                    totals.CashSalesTotal += amt
                                Case PaymentMethod.GCash
                                    totals.GCashSalesCount += cnt
                                    totals.GCashSalesTotal += amt
                                Case PaymentMethod.BankTransfer
                                    totals.BankTransferSalesCount += cnt
                                    totals.BankTransferSalesTotal += amt
                                Case PaymentMethod.Credit
                                    totals.CreditSalesCount += cnt
                                    totals.CreditSalesTotal += amt
                            End Select
                        End If
                    End While
                End Using
            End Using

            Using credCmd As MySqlCommand = conn.CreateCommand()
                credCmd.Transaction = tx
                credCmd.CommandText =
                    "SELECT COALESCE(SUM(PaymentAmount), 0.00) " &
                    "FROM Pos_CreditPayments " &
                    "WHERE ShiftId = @sid AND PaymentMethod = @cash;"
                credCmd.Parameters.AddWithValue("@sid", shiftId)
                credCmd.Parameters.AddWithValue("@cash", CInt(PaymentMethod.Cash))
                totals.CashCreditPaymentsTotal = Math.Round(Convert.ToDecimal(Await credCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)), 2, MidpointRounding.ToEven)
            End Using

            Using retCmd As MySqlCommand = conn.CreateCommand()
                retCmd.Transaction = tx
                retCmd.CommandText =
                    "SELECT COALESCE(SUM(r.RefundAmount), 0.00) " &
                    "FROM Pos_SalesReturns r " &
                    "INNER JOIN Pos_SalesTransactions t ON t.Id = r.OriginalTransactionId " &
                    "WHERE r.ShiftId = @sid AND COALESCE(r.RefundPaymentMethod, t.PaymentMethod) = @cash;"
                retCmd.Parameters.AddWithValue("@sid", shiftId)
                retCmd.Parameters.AddWithValue("@cash", CInt(PaymentMethod.Cash))
                totals.CashSalesReturnsTotal = Math.Round(Convert.ToDecimal(Await retCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)), 2, MidpointRounding.ToEven)
            End Using

            Using intentCmd As MySqlCommand = conn.CreateCommand()
                intentCmd.Transaction = tx
                intentCmd.CommandText =
                    "SELECT COALESCE(SUM(Amount), 0.00) " &
                    "FROM Pos_PaymentIntents " &
                    "WHERE RefundShiftId = @sid AND Status = 'Refunded' AND RefundPaymentMethod = @cash;"
                intentCmd.Parameters.AddWithValue("@sid", shiftId)
                intentCmd.Parameters.AddWithValue("@cash", CInt(PaymentMethod.Cash))
                totals.CashIntentRefundsTotal = Math.Round(Convert.ToDecimal(Await intentCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)), 2, MidpointRounding.ToEven)
            End Using

            Return totals
        End Function

        Public Async Function HasBlockingPaymentIntentsForShiftAsync(
            tx As IPosTransaction,
            shiftId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosShiftStore.HasBlockingPaymentIntentsForShiftAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Pos_PaymentIntents " &
                    "WHERE ShiftId = @sid AND Status IN ('Pending','Paid','PaidUnreconciled','RefundingUnreconciled','RefundingVoid') " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@sid", shiftId)
                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
            End Using
        End Function

        Private Shared Function MapShift(reader As MySqlDataReader) As CashierShift
            Return New CashierShift() With {
                .Id = reader.GetInt32Safe("Id"),
                .TerminalId = If(reader.GetNullableString("TerminalId"), String.Empty),
                .CashierUserId = reader.GetInt32Safe("CashierUserId"),
                .CashierUsername = If(reader.GetNullableString("CashierUsername"), String.Empty),
                .Status = CType(reader.GetInt32Safe("Status"), CashierShiftStatus),
                .OpeningFloat = reader.GetDecimalSafe("OpeningFloat"),
                .ExpectedCash = reader.GetNullableDecimal("ExpectedCash"),
                .ClosingFloat = reader.GetNullableDecimal("ClosingFloat"),
                .CashVariance = reader.GetNullableDecimal("CashVariance"),
                .OpenedAtUtc = reader.GetUtcDateTime("OpenedAtUtc"),
                .ClosedAtUtc = reader.GetNullableUtcDateTime("ClosedAtUtc"),
                .ClosedByUserId = reader.GetNullableInt32("ClosedByUserId"),
                .ClosedByUsername = reader.GetNullableString("ClosedByUsername"),
                .Notes = reader.GetNullableString("Notes"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        ' =====================================================================
        ' IPosPaymentIntentStore
        ' =====================================================================

        Private Const PaymentIntentSelectColumns As String =
            "Id, TerminalId, ShiftId, PaymentMethod, Amount, CartSnapshotJson, GatewayProvider, " &
            "GatewaySessionId, CheckoutUrl, GatewayReferenceNumber, Status, ExpiresAt, CreatedBy, CreatedAtUtc, " &
            "RefundPaymentMethod, RefundShiftId, VoidSalesTransactionId, VoidReason, AuthorizedBy, OverrideReason, CancelledAt, RowVersion"

        Public Async Function InsertPaymentIntentAsync(
            tx As IPosTransaction,
            intent As PaymentIntent,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.InsertPaymentIntentAsync

            If intent Is Nothing Then Throw New ArgumentNullException(NameOf(intent))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim provider As String = If(String.IsNullOrWhiteSpace(intent.GatewayProvider), "Xendit", intent.GatewayProvider.Trim())

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pos_PaymentIntents " &
                    "(TerminalId, ShiftId, PaymentMethod, Amount, CartSnapshotJson, GatewayProvider, GatewaySessionId, CheckoutUrl, GatewayReferenceNumber, " &
                    "Status, ExpiresAt, CreatedBy, CreatedAtUtc, RowVersion) " &
                    "VALUES (@tid, @sid, @pm, @amt, @snap, @prov, @sessId, @url, @gwRef, @status, @exp, @cby, @cat, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@tid", intent.TerminalId)
                cmd.Parameters.AddWithValue("@sid", intent.ShiftId)
                cmd.Parameters.AddWithValue("@pm", CInt(intent.PaymentMethod))
                cmd.Parameters.AddWithValue("@amt", Math.Round(intent.Amount, 2, MidpointRounding.ToEven))
                cmd.Parameters.AddWithValue("@snap", intent.CartSnapshotJson)
                cmd.Parameters.AddWithValue("@prov", provider)
                cmd.Parameters.AddWithValue("@sessId", PosStoreSqlHelper.ToDbValue(intent.GatewaySessionId))
                cmd.Parameters.AddWithValue("@url", PosStoreSqlHelper.ToDbValue(intent.CheckoutUrl))
                cmd.Parameters.AddWithValue("@gwRef", PosStoreSqlHelper.ToDbValue(intent.GatewayReferenceNumber))
                cmd.Parameters.AddWithValue("@status", intent.Status.ToString())
                cmd.Parameters.AddWithValue("@exp", PosDateNormalization.EnsureUtc(intent.ExpiresAt, NameOf(intent.ExpiresAt)))
                cmd.Parameters.AddWithValue("@cby", intent.CreatedBy)
                cmd.Parameters.AddWithValue("@cat", PosDateNormalization.EnsureUtc(intent.CreatedAtUtc, NameOf(intent.CreatedAtUtc)))
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetPaymentIntentByIdAsync(
            id As Integer,
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of PaymentIntent) Implements IPosPaymentIntentStore.GetPaymentIntentByIdAsync

            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadPaymentIntentByIdAsync(conn, Nothing, id, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadPaymentIntentByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, id, lockMode, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadPaymentIntentByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            id As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of PaymentIntent)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    $"SELECT {PaymentIntentSelectColumns} FROM Pos_PaymentIntents WHERE Id = @id LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@id", id)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then Return Nothing
                    Return MapPaymentIntent(reader)
                End Using
            End Using
        End Function

        Public Async Function GetActiveOrUnresolvedIntentsAsync(
            terminalId As String,
            Optional shiftId As Integer? = Nothing,
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent)) Implements IPosPaymentIntentStore.GetActiveOrUnresolvedIntentsAsync

            Dim trimmed As String = If(terminalId, String.Empty).Trim()
            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadActiveOrUnresolvedIntentsAsync(conn, Nothing, trimmed, shiftId, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadActiveOrUnresolvedIntentsAsync(mysqlTx.Connection, mysqlTx.Transaction, trimmed, shiftId, lockMode, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadActiveOrUnresolvedIntentsAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            terminalId As String,
            shiftId As Integer?,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of PaymentIntent))

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                Dim shiftSql As String = If(shiftId.HasValue, "AND ShiftId = @sid ", String.Empty)
                cmd.CommandText =
                    $"SELECT {PaymentIntentSelectColumns} FROM Pos_PaymentIntents " &
                    $"WHERE TerminalId = @tid {shiftSql}" &
                    "AND Status IN ('Pending','Paid','PaidUnreconciled','RefundingUnreconciled','RefundingVoid') " &
                    $"ORDER BY Id ASC{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@tid", terminalId)
                If shiftId.HasValue Then
                    cmd.Parameters.AddWithValue("@sid", shiftId.Value)
                End If

                Dim list As New List(Of PaymentIntent)()
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(MapPaymentIntent(reader))
                    End While
                End Using
                Return list
            End Using
        End Function

        Public Async Function GetBlockingIntentsForShiftLockedAsync(
            tx As IPosTransaction,
            shiftId As Integer,
            Optional lockMode As RowLockMode = RowLockMode.ForUpdate,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PaymentIntent)) Implements IPosPaymentIntentStore.GetBlockingIntentsForShiftLockedAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    $"SELECT {PaymentIntentSelectColumns} FROM Pos_PaymentIntents " &
                    "WHERE ShiftId = @sid AND Status IN ('Pending','Paid','PaidUnreconciled','RefundingUnreconciled','RefundingVoid') " &
                    $"ORDER BY Id ASC{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@sid", shiftId)

                Dim list As New List(Of PaymentIntent)()
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(MapPaymentIntent(reader))
                    End While
                End Using
                Return list
            End Using
        End Function

        Public Async Function UpdateGatewaySessionAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            sessionId As String,
            checkoutUrl As String,
            referenceNumber As String,
            expiresAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.UpdateGatewaySessionAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_PaymentIntents " &
                    "SET GatewaySessionId = @sessId, CheckoutUrl = @url, GatewayReferenceNumber = @gwRef, " &
                    "ExpiresAt = @exp, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND Status = 'Pending';"
                cmd.Parameters.AddWithValue("@sessId", PosStoreSqlHelper.ToDbValue(sessionId))
                cmd.Parameters.AddWithValue("@url", PosStoreSqlHelper.ToDbValue(checkoutUrl))
                cmd.Parameters.AddWithValue("@gwRef", PosStoreSqlHelper.ToDbValue(referenceNumber))
                cmd.Parameters.AddWithValue("@exp", PosDateNormalization.EnsureUtc(expiresAtUtc, NameOf(expiresAtUtc)))
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function TransitionStatusAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            expectedStatus As PaymentIntentStatus,
            newStatus As PaymentIntentStatus,
            Optional gatewayReferenceNumber As String = Nothing,
            Optional refundPaymentMethod As PaymentMethod? = Nothing,
            Optional refundShiftId As Integer? = Nothing,
            Optional voidSalesTransactionId As Integer? = Nothing,
            Optional voidReason As String = Nothing,
            Optional authorizedBy As String = Nothing,
            Optional overrideReason As String = Nothing,
            Optional cancelledAtUtc As DateTime? = Nothing,
            Optional clearVoidMetadata As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosPaymentIntentStore.TransitionStatusAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim voidSql As String = If(
                    clearVoidMetadata,
                    "VoidSalesTransactionId = NULL, VoidReason = NULL, ",
                    "VoidSalesTransactionId = COALESCE(@voidTxId, VoidSalesTransactionId), VoidReason = COALESCE(@voidReason, VoidReason), ")

                cmd.CommandText =
                    "UPDATE Pos_PaymentIntents " &
                    "SET Status = @newStatus, " &
                    "GatewayReferenceNumber = COALESCE(@gwRef, GatewayReferenceNumber), " &
                    "RefundPaymentMethod = COALESCE(@refPm, RefundPaymentMethod), " &
                    "RefundShiftId = COALESCE(@refSid, RefundShiftId), " &
                    voidSql &
                    "AuthorizedBy = COALESCE(@authBy, AuthorizedBy), " &
                    "OverrideReason = COALESCE(@ovrReason, OverrideReason), " &
                    "CancelledAt = COALESCE(@cancelledAt, CancelledAt), " &
                    "RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND Status = @expStatus;"
                cmd.Parameters.AddWithValue("@newStatus", newStatus.ToString())
                cmd.Parameters.AddWithValue("@expStatus", expectedStatus.ToString())
                cmd.Parameters.AddWithValue("@gwRef", PosStoreSqlHelper.ToDbValue(gatewayReferenceNumber))
                cmd.Parameters.AddWithValue("@refPm", If(refundPaymentMethod.HasValue, CObj(CInt(refundPaymentMethod.Value)), DBNull.Value))
                cmd.Parameters.AddWithValue("@refSid", If(refundShiftId.HasValue, CObj(refundShiftId.Value), DBNull.Value))
                If Not clearVoidMetadata Then
                    cmd.Parameters.AddWithValue("@voidTxId", If(voidSalesTransactionId.HasValue, CObj(voidSalesTransactionId.Value), DBNull.Value))
                    cmd.Parameters.AddWithValue("@voidReason", PosStoreSqlHelper.ToDbValue(voidReason))
                End If
                cmd.Parameters.AddWithValue("@authBy", PosStoreSqlHelper.ToDbValue(authorizedBy))
                cmd.Parameters.AddWithValue("@ovrReason", PosStoreSqlHelper.ToDbValue(overrideReason))
                cmd.Parameters.AddWithValue("@cancelledAt", If(cancelledAtUtc.HasValue, CObj(PosDateNormalization.EnsureUtc(cancelledAtUtc.Value, NameOf(cancelledAtUtc))), DBNull.Value))
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetTransactionByPaymentIntentIdAsync(
            tx As IPosTransaction,
            paymentIntentId As Integer,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosPaymentIntentStore.GetTransactionByPaymentIntentIdAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, TransactionNumber, TerminalId, ShiftId, PaymentIntentId, TransactionDate, CustomerName, PaymentMethod, SubTotal, DiscountAmount, " &
                    "VatAmount, TotalAmount, AmountTendered, ChangeAmount, VatableSales, VatExemptSales, ZeroRatedSales, " &
                    "VatRateSnapshot, IsVatRegisteredSnapshot, IsVoided, VoidReason, CreditAccountId, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    $"FROM Pos_SalesTransactions WHERE PaymentIntentId = @piId LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@piId", paymentIntentId)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then Return Nothing
                    Return New SalesTransaction() With {
                        .Id = reader.GetInt32Safe("Id"),
                        .TransactionNumber = If(reader.GetNullableString("TransactionNumber"), String.Empty),
                        .TerminalId = If(reader.GetNullableString("TerminalId"), String.Empty),
                        .ShiftId = reader.GetNullableInt32("ShiftId"),
                        .PaymentIntentId = reader.GetNullableInt32("PaymentIntentId"),
                        .TransactionDate = reader.GetUtcDateTime("TransactionDate"),
                        .CustomerName = reader.GetNullableString("CustomerName"),
                        .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                        .SubTotal = reader.GetDecimalSafe("SubTotal"),
                        .DiscountAmount = reader.GetDecimalSafe("DiscountAmount"),
                        .VatAmount = reader.GetDecimalSafe("VatAmount"),
                        .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                        .AmountTendered = reader.GetDecimalSafe("AmountTendered"),
                        .ChangeAmount = reader.GetDecimalSafe("ChangeAmount"),
                        .VatableSales = reader.GetDecimalSafe("VatableSales"),
                        .VatExemptSales = reader.GetDecimalSafe("VatExemptSales"),
                        .ZeroRatedSales = reader.GetDecimalSafe("ZeroRatedSales"),
                        .VatRateSnapshot = reader.GetDecimalSafe("VatRateSnapshot"),
                        .IsVatRegisteredSnapshot = reader.GetBooleanSafe("IsVatRegisteredSnapshot"),
                        .IsVoided = reader.GetBooleanSafe("IsVoided"),
                        .VoidReason = reader.GetNullableString("VoidReason"),
                        .CreditAccountId = reader.GetNullableInt32("CreditAccountId"),
                        .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                        .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                        .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                        .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                        .RowVersion = reader.GetUInt64Safe("RowVersion")
                    }
                End Using
            End Using
        End Function

        Private Shared Function MapPaymentIntent(reader As MySqlDataReader) As PaymentIntent
            Dim rawStatus As String = If(reader.GetNullableString("Status"), "Pending")
            Dim parsedStatus As PaymentIntentStatus = PaymentIntentStatus.Pending
            System.Enum.TryParse(Of PaymentIntentStatus)(rawStatus, True, parsedStatus)

            Dim refPmInt As Integer? = reader.GetNullableInt32("RefundPaymentMethod")
            Dim refPm As PaymentMethod? = If(refPmInt.HasValue, CType(refPmInt.Value, PaymentMethod), CType(Nothing, PaymentMethod?))

            Return New PaymentIntent() With {
                .Id = reader.GetInt32Safe("Id"),
                .TerminalId = If(reader.GetNullableString("TerminalId"), String.Empty),
                .ShiftId = reader.GetInt32Safe("ShiftId"),
                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                .Amount = reader.GetDecimalSafe("Amount"),
                .CartSnapshotJson = If(reader.GetNullableString("CartSnapshotJson"), String.Empty),
                .GatewayProvider = If(reader.GetNullableString("GatewayProvider"), "Xendit"),
                .GatewaySessionId = reader.GetNullableString("GatewaySessionId"),
                .CheckoutUrl = reader.GetNullableString("CheckoutUrl"),
                .GatewayReferenceNumber = reader.GetNullableString("GatewayReferenceNumber"),
                .Status = parsedStatus,
                .ExpiresAt = reader.GetUtcDateTime("ExpiresAt"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAtUtc = reader.GetUtcDateTime("CreatedAtUtc"),
                .RefundPaymentMethod = refPm,
                .RefundShiftId = reader.GetNullableInt32("RefundShiftId"),
                .VoidSalesTransactionId = reader.GetNullableInt32("VoidSalesTransactionId"),
                .VoidReason = reader.GetNullableString("VoidReason"),
                .AuthorizedBy = reader.GetNullableString("AuthorizedBy"),
                .OverrideReason = reader.GetNullableString("OverrideReason"),
                .CancelledAt = reader.GetNullableUtcDateTime("CancelledAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function
    End Class
End Namespace
