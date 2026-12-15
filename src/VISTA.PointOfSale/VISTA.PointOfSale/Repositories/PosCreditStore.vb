Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class PosCreditStore
        Implements IPosCreditStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetAccountsAsync(
            Optional searchTerm As String = Nothing,
            Optional includeDeleted As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount)) Implements IPosCreditStore.GetAccountsAsync

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim clauses As New List(Of String)()
                    If Not includeDeleted Then
                        clauses.Add("IsDeleted = 0")
                    End If

                    Dim trimmed As String = If(searchTerm, String.Empty).Trim()
                    If Not String.IsNullOrEmpty(trimmed) Then
                        clauses.Add("(CustomerName LIKE CONCAT('%', @q, '%') ESCAPE '\\' OR Phone LIKE CONCAT('%', @q, '%') ESCAPE '\\')")
                        cmd.Parameters.AddWithValue("@q", PosStoreSqlHelper.EscapeLikePattern(trimmed))
                    End If

                    Dim whereSql As String = If(clauses.Count = 0, String.Empty, "WHERE " & String.Join(" AND ", clauses))
                    cmd.CommandText =
                        "SELECT Id, CustomerName, Phone, Address, CurrentBalance, TotalCreditExtended, TotalPaymentsReceived, " &
                        "IsBlocked, LastTransactionDate, Notes, IsDeleted, DeletedBy, DeletedAt, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                        $"FROM Pos_CreditAccounts {whereSql} ORDER BY CustomerName ASC, Id ASC;"

                    Dim result As New List(Of CreditAccount)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add(MapAccount(reader))
                        End While
                    End Using
                    Return result
                End Using
            End Using
        End Function

        Public Async Function GetAccountByIdAsync(
            id As Integer,
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount) Implements IPosCreditStore.GetAccountByIdAsync

            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadAccountByIdAsync(conn, Nothing, id, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadAccountByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, id, lockMode, ct).ConfigureAwait(False)
        End Function

        Private Shared Async Function ReadAccountByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            id As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of CreditAccount)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, CustomerName, Phone, Address, CurrentBalance, TotalCreditExtended, TotalPaymentsReceived, " &
                    "IsBlocked, LastTransactionDate, Notes, IsDeleted, DeletedBy, DeletedAt, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    $"FROM Pos_CreditAccounts WHERE Id = @id LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@id", id)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return Nothing
                    End If
                    Return MapAccount(reader)
                End Using
            End Using
        End Function

        Public Async Function InsertAccountAsync(
            tx As IPosTransaction,
            account As CreditAccount,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.InsertAccountAsync

            If account Is Nothing Then Throw New ArgumentNullException(NameOf(account))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pos_CreditAccounts " &
                        "(CustomerName, Phone, Address, CurrentBalance, TotalCreditExtended, TotalPaymentsReceived, IsBlocked, LastTransactionDate, Notes, IsDeleted, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@name, @phone, @address, @bal, @ext, @paid, @blocked, @lastTx, @notes, 0, @createdBy, @createdAt, 1); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@name", account.CustomerName)
                    cmd.Parameters.AddWithValue("@phone", PosStoreSqlHelper.ToDbValue(account.Phone))
                    cmd.Parameters.AddWithValue("@address", PosStoreSqlHelper.ToDbValue(account.Address))
                    cmd.Parameters.AddWithValue("@bal", account.CurrentBalance)
                    cmd.Parameters.AddWithValue("@ext", account.TotalCreditExtended)
                    cmd.Parameters.AddWithValue("@paid", account.TotalPaymentsReceived)
                    cmd.Parameters.AddWithValue("@blocked", If(account.IsBlocked, 1, 0))
                    cmd.Parameters.AddWithValue("@lastTx", PosStoreSqlHelper.ToDbValue(account.LastTransactionDate))
                    cmd.Parameters.AddWithValue("@notes", PosStoreSqlHelper.ToDbValue(account.Notes))
                    cmd.Parameters.AddWithValue("@createdBy", account.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(account.CreatedAt, NameOf(account.CreatedAt)))
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex) OrElse DatabaseConstraintHelper.IsSignal45000(ex)
                Throw PosStoreSqlHelper.TranslateConstraintException(ex)
            End Try
        End Function

        Public Async Function UpdateAccountDetailsAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            name As String,
            phone As String,
            address As String,
            notes As String,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.UpdateAccountDetailsAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_CreditAccounts " &
                    "SET CustomerName = @name, Phone = @phone, Address = @address, Notes = @notes, " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND IsDeleted = 0;"
                cmd.Parameters.AddWithValue("@name", name)
                cmd.Parameters.AddWithValue("@phone", PosStoreSqlHelper.ToDbValue(phone))
                cmd.Parameters.AddWithValue("@address", PosStoreSqlHelper.ToDbValue(address))
                cmd.Parameters.AddWithValue("@notes", PosStoreSqlHelper.ToDbValue(notes))
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SoftDeleteAccountAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.SoftDeleteAccountAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_CreditAccounts " &
                    "SET IsDeleted = 1, DeletedBy = @user, DeletedAt = @now, ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND IsDeleted = 0 AND CurrentBalance = 0.0000;"
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function ChargeCreditBalanceAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            chargeAmount As Decimal,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.ChargeCreditBalanceAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim normalizedUtc As DateTime = PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow))
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_CreditAccounts " &
                    "SET IsBlocked = IF((CurrentBalance + @amt) > 0.0000, 1, 0), " &
                    "CurrentBalance = CurrentBalance + @amt, " &
                    "TotalCreditExtended = TotalCreditExtended + @amt, " &
                    "LastTransactionDate = @now, " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND IsDeleted = 0 AND IsBlocked = 0 AND CurrentBalance = 0.0000;"
                cmd.Parameters.AddWithValue("@amt", chargeAmount)
                cmd.Parameters.AddWithValue("@now", normalizedUtc)
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function ApplyCreditReductionAsync(
            tx As IPosTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            reductionAmount As Decimal,
            countAsPayment As Boolean,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.ApplyCreditReductionAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim normalizedUtc As DateTime = PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow))
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_CreditAccounts " &
                    "SET IsBlocked = IF((CurrentBalance - @amt) > 0.0000, 1, 0), " &
                    "CurrentBalance = CurrentBalance - @amt, " &
                    "TotalPaymentsReceived = IF(@isPay = 1, TotalPaymentsReceived + @amt, TotalPaymentsReceived), " &
                    "LastTransactionDate = IF(@isPay = 1, @now, LastTransactionDate), " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND IsDeleted = 0 AND CurrentBalance >= @amt;"
                cmd.Parameters.AddWithValue("@amt", reductionAmount)
                cmd.Parameters.AddWithValue("@isPay", If(countAsPayment, 1, 0))
                cmd.Parameters.AddWithValue("@now", normalizedUtc)
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertCreditPaymentAsync(
            tx As IPosTransaction,
            payment As CreditPayment,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCreditStore.InsertCreditPaymentAsync

            If payment Is Nothing Then Throw New ArgumentNullException(NameOf(payment))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pos_CreditPayments " &
                    "(CreditAccountId, ShiftId, PaymentAmount, PaymentDate, PaymentMethod, Notes, ReceivedBy, CreatedBy, CreatedAt) " &
                    "VALUES (@accId, @shiftId, @amt, @payDate, @method, @notes, @recBy, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@accId", payment.CreditAccountId)
                cmd.Parameters.AddWithValue("@shiftId", PosStoreSqlHelper.ToDbValue(payment.ShiftId))
                cmd.Parameters.AddWithValue("@amt", payment.PaymentAmount)
                cmd.Parameters.AddWithValue("@payDate", PosDateNormalization.EnsureUtc(payment.PaymentDate, NameOf(payment.PaymentDate)))
                cmd.Parameters.AddWithValue("@method", CInt(payment.PaymentMethod))
                cmd.Parameters.AddWithValue("@notes", PosStoreSqlHelper.ToDbValue(payment.Notes))
                cmd.Parameters.AddWithValue("@recBy", payment.ReceivedBy)
                cmd.Parameters.AddWithValue("@createdBy", payment.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(payment.CreatedAt, NameOf(payment.CreatedAt)))
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function GetPaymentHistoryAsync(
            creditAccountId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment)) Implements IPosCreditStore.GetPaymentHistoryAsync

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, CreditAccountId, ShiftId, PaymentAmount, PaymentDate, PaymentMethod, Notes, ReceivedBy, CreatedBy, CreatedAt " &
                        "FROM Pos_CreditPayments WHERE CreditAccountId = @accId ORDER BY PaymentDate DESC, Id DESC;"
                    cmd.Parameters.AddWithValue("@accId", creditAccountId)

                    Dim result As New List(Of CreditPayment)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add(New CreditPayment() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .CreditAccountId = reader.GetInt32Safe("CreditAccountId"),
                                .ShiftId = reader.GetNullableInt32("ShiftId"),
                                .PaymentAmount = reader.GetDecimalSafe("PaymentAmount"),
                                .PaymentDate = reader.GetUtcDateTime("PaymentDate"),
                                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                                .Notes = reader.GetNullableString("Notes"),
                                .ReceivedBy = If(reader.GetNullableString("ReceivedBy"), String.Empty),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                    Return result
                End Using
            End Using
        End Function

        Public Async Function GetCreditTransactionsAsync(
            creditAccountId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem)) Implements IPosCreditStore.GetCreditTransactionsAsync

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT t.Id, t.TransactionNumber, t.TransactionDate, t.TotalAmount, t.IsVoided, r.ReceiptNumber " &
                        "FROM Pos_SalesTransactions t " &
                        "LEFT JOIN Pos_OfficialReceipts r ON r.TransactionId = t.Id " &
                        "WHERE t.CreditAccountId = @accId " &
                        "ORDER BY t.TransactionDate DESC, t.Id DESC;"
                    cmd.Parameters.AddWithValue("@accId", creditAccountId)

                    Dim result As New List(Of CreditTransactionHistoryItem)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add(New CreditTransactionHistoryItem() With {
                                .TransactionId = reader.GetInt32Safe("Id"),
                                .TransactionNumber = If(reader.GetNullableString("TransactionNumber"), String.Empty),
                                .TransactionDate = reader.GetUtcDateTime("TransactionDate"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .IsVoided = reader.GetBooleanSafe("IsVoided"),
                                .ReceiptNumber = reader.GetNullableString("ReceiptNumber")
                            })
                        End While
                    End Using
                    Return result
                End Using
            End Using
        End Function

        Public Async Function GetArAgingCandidatesAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ArAgingRowDto)) Implements IPosCreditStore.GetArAgingCandidatesAsync

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "WITH credit_fifo AS (" &
                        "    SELECT t.CreditAccountId, t.TransactionDate, " &
                        "           SUM(t.TotalAmount) OVER (PARTITION BY t.CreditAccountId ORDER BY t.TransactionDate ASC, t.Id ASC) AS CumCredit, " &
                        "           SUM(t.TotalAmount) OVER (PARTITION BY t.CreditAccountId) AS AllCredit " &
                        "    FROM Pos_SalesTransactions t " &
                        "    WHERE t.PaymentMethod = @creditMethod AND t.IsVoided = 0" &
                        ") " &
                        "SELECT c.Id AS CreditAccountId, c.CustomerName, c.Phone, c.IsBlocked, c.CurrentBalance, " &
                        "COALESCE((" &
                        "    SELECT MIN(f.TransactionDate) FROM credit_fifo f " &
                        "    WHERE f.CreditAccountId = c.Id AND f.CumCredit > GREATEST(0.0000, f.AllCredit - c.CurrentBalance)" &
                        "), c.LastTransactionDate) AS AnchorDateUtc " &
                        "FROM Pos_CreditAccounts c " &
                        "WHERE c.IsDeleted = 0 AND c.CurrentBalance > 0.0000 " &
                        "ORDER BY AnchorDateUtc ASC, c.Id ASC;"
                    cmd.Parameters.AddWithValue("@creditMethod", CInt(PaymentMethod.Credit))

                    Dim result As New List(Of ArAgingRowDto)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add(New ArAgingRowDto() With {
                                .CreditAccountId = reader.GetInt32Safe("CreditAccountId"),
                                .CustomerName = If(reader.GetNullableString("CustomerName"), String.Empty),
                                .Phone = reader.GetNullableString("Phone"),
                                .IsBlocked = reader.GetBooleanSafe("IsBlocked"),
                                .CurrentBalance = Math.Round(reader.GetDecimalSafe("CurrentBalance"), 2, MidpointRounding.ToEven),
                                .AnchorTransactionDateUtc = reader.GetNullableUtcDateTime("AnchorDateUtc")
                            })
                        End While
                    End Using
                    Return result
                End Using
            End Using
        End Function

        Public Async Function GetCreditReturnsByAccountAsync(
            creditAccountId As Integer,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditReturnHistoryItem)) Implements IPosCreditStore.GetCreditReturnsByAccountAsync

            Dim normalizedLimit As Integer = If(limit <= 0, 100, Math.Min(limit, 500))
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT sr.ReturnDate, t.TransactionNumber, sr.ProductName, sr.QuantityReturned, sr.RefundAmount, COALESCE(sr.AuthorizedBy, '') AS AuthorizedBy " &
                        "FROM Pos_SalesReturns sr " &
                        "INNER JOIN Pos_SalesTransactions t ON t.Id = sr.OriginalTransactionId " &
                        "WHERE t.CreditAccountId = @accId AND t.IsVoided = 0 AND sr.RefundPaymentMethod = @creditMethod " &
                        "ORDER BY sr.ReturnDate DESC, sr.Id DESC LIMIT @lim;"
                    cmd.Parameters.AddWithValue("@accId", creditAccountId)
                    cmd.Parameters.AddWithValue("@creditMethod", CInt(PaymentMethod.Credit))
                    cmd.Parameters.AddWithValue("@lim", normalizedLimit)
                    Dim result As New List(Of CreditReturnHistoryItem)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add(New CreditReturnHistoryItem() With {
                                .ReturnDate = reader.GetUtcDateTime("ReturnDate"),
                                .TransactionNumber = If(reader.GetNullableString("TransactionNumber"), String.Empty),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .QuantityReturned = reader.GetInt32Safe("QuantityReturned"),
                                .RefundAmount = reader.GetDecimalSafe("RefundAmount"),
                                .AuthorizedBy = If(reader.GetNullableString("AuthorizedBy"), String.Empty)
                            })
                        End While
                    End Using
                    Return result
                End Using
            End Using
        End Function

        Private Shared Function MapAccount(reader As MySqlDataReader) As CreditAccount
            Return New CreditAccount() With {
                .Id = reader.GetInt32Safe("Id"),
                .CustomerName = If(reader.GetNullableString("CustomerName"), String.Empty),
                .Phone = reader.GetNullableString("Phone"),
                .Address = reader.GetNullableString("Address"),
                .CurrentBalance = reader.GetDecimalSafe("CurrentBalance"),
                .TotalCreditExtended = reader.GetDecimalSafe("TotalCreditExtended"),
                .TotalPaymentsReceived = reader.GetDecimalSafe("TotalPaymentsReceived"),
                .IsBlocked = reader.GetBooleanSafe("IsBlocked"),
                .LastTransactionDate = reader.GetNullableUtcDateTime("LastTransactionDate"),
                .Notes = reader.GetNullableString("Notes"),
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
    End Class
End Namespace
