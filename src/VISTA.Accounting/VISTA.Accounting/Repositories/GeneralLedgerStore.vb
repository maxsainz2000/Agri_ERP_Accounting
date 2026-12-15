Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Text
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Repositories
    Public NotInheritable Class GeneralLedgerStore
        Implements IGeneralLedgerStore

        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function GetChartOfAccountsAsync(
            Optional activeOnly As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ChartOfAccount)) Implements IGeneralLedgerStore.GetChartOfAccountsAsync

            Dim list As New List(Of ChartOfAccount)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = If(activeOnly, " WHERE IsActive = 1", String.Empty)
                    cmd.CommandText =
                        "SELECT Id, AccountCode, AccountName, AccountType, NormalBalance, CashFlowCategory, " &
                        "IsSystem, AllowManualEntry, IsActive, CreatedAt, UpdatedAt " &
                        $"FROM Acc_ChartOfAccounts{whereSql} ORDER BY AccountCode ASC;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapChartOfAccount(reader))
                        End While
                    End Using
                End Using
            End Using
            Return list
        End Function

        Public Async Function GetAccountByCodeAsync(
            accountCode As String,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of ChartOfAccount) Implements IGeneralLedgerStore.GetAccountByCodeAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String =
                "SELECT Id, AccountCode, AccountName, AccountType, NormalBalance, CashFlowCategory, " &
                "IsSystem, AllowManualEntry, IsActive, CreatedAt, UpdatedAt " &
                $"FROM Acc_ChartOfAccounts WHERE AccountCode = @code LIMIT 1{LockClause(lockMode)};"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@code", accountCode)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapChartOfAccount(reader)
                        End If
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.Parameters.AddWithValue("@code", accountCode)
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                                Return MapChartOfAccount(reader)
                            End If
                        End Using
                    End Using
                End Using
            End If
            Return Nothing
        End Function

        Public Async Function HasPostedLinesForAccountAsync(
            accountCode As String,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasPostedLinesForAccountAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String = "SELECT 1 FROM Acc_JournalEntryLines WHERE AccountCode = @code LIMIT 1;"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@code", accountCode)
                    Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                    Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.Parameters.AddWithValue("@code", accountCode)
                        Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                        Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
                    End Using
                End Using
            End If
        End Function

        Public Async Function InsertChartOfAccountAsync(
            tx As IAccountingTransaction,
            account As ChartOfAccount,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.InsertChartOfAccountAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If account Is Nothing Then Throw New ArgumentNullException(NameOf(account))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Acc_ChartOfAccounts " &
                    "(AccountCode, AccountName, AccountType, NormalBalance, CashFlowCategory, IsSystem, AllowManualEntry, IsActive, CreatedAt, UpdatedAt) " &
                    "VALUES (@code, @name, @atype, @nbal, @cfcat, 0, @allowManual, @active, @cat, NULL); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@code", account.AccountCode)
                cmd.Parameters.AddWithValue("@name", account.AccountName)
                cmd.Parameters.AddWithValue("@atype", account.AccountType.ToString())
                cmd.Parameters.AddWithValue("@nbal", account.NormalBalance.ToString())
                cmd.Parameters.AddWithValue("@cfcat", account.CashFlowCategory.ToString())
                cmd.Parameters.AddWithValue("@allowManual", If(account.AllowManualEntry, 1, 0))
                cmd.Parameters.AddWithValue("@active", If(account.IsActive, 1, 0))
                AddUtcDateTimeParam(cmd, "@cat", account.CreatedAt)
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using
        End Function

        Public Async Function UpdateChartOfAccountAsync(
            tx As IAccountingTransaction,
            account As ChartOfAccount,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.UpdateChartOfAccountAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If account Is Nothing Then Throw New ArgumentNullException(NameOf(account))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Acc_ChartOfAccounts " &
                    "SET AccountName = @name, AccountType = @atype, NormalBalance = @nbal, CashFlowCategory = @cfcat, " &
                    "AllowManualEntry = @allowManual, IsActive = @active, UpdatedAt = @uat " &
                    "WHERE AccountCode = @code;"
                cmd.Parameters.AddWithValue("@name", account.AccountName)
                cmd.Parameters.AddWithValue("@atype", account.AccountType.ToString())
                cmd.Parameters.AddWithValue("@nbal", account.NormalBalance.ToString())
                cmd.Parameters.AddWithValue("@cfcat", account.CashFlowCategory.ToString())
                cmd.Parameters.AddWithValue("@allowManual", If(account.AllowManualEntry, 1, 0))
                cmd.Parameters.AddWithValue("@active", If(account.IsActive, 1, 0))
                AddNullableUtcDateTimeParam(cmd, "@uat", account.UpdatedAt)
                cmd.Parameters.AddWithValue("@code", account.AccountCode)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetOpenManilaPeriodIdAsync(
            tx As IAccountingTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IGeneralLedgerStore.GetOpenManilaPeriodIdAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id FROM Acc_FinancialPeriods " &
                    "WHERE PeriodType = 'Monthly' AND StartDate <= @tsUtc AND EndDate > @tsUtc AND IsClosed = 0 " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                AddUtcDateTimeParam(cmd, "@tsUtc", utcTimestamp)
                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                If raw Is Nothing OrElse raw Is DBNull.Value Then
                    Return Nothing
                End If
                Return Convert.ToInt32(raw, CultureInfo.InvariantCulture)
            End Using
        End Function

        Public Async Function LockCoveringMonthlyPeriodsAsync(
            tx As IAccountingTransaction,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional lockMode As RowLockMode = RowLockMode.ForUpdate,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IGeneralLedgerStore.LockCoveringMonthlyPeriodsAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Dim periods As New List(Of FinancialPeriod)()
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, PeriodType, StartDate, EndDate, IsClosed, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    "FROM Acc_FinancialPeriods " &
                    "WHERE PeriodType = 'Monthly' AND StartDate >= @startUtc AND StartDate < @endUtc " &
                    $"ORDER BY Id ASC{LockClause(lockMode)};"
                AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        periods.Add(LedgerAndPeriodStore.MapFinancialPeriod(reader))
                    End While
                End Using
            End Using
            Return periods
        End Function

        Public Async Function CloseOpenPeriodsInYearAsync(
            tx As IAccountingTransaction,
            fyStartUtc As DateTime,
            fyEndUtcExclusive As DateTime,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IGeneralLedgerStore.CloseOpenPeriodsInYearAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Acc_FinancialPeriods " &
                    "SET IsClosed = 1, ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE PeriodType = 'Monthly' AND StartDate >= @startUtc AND StartDate < @endUtc AND IsClosed = 0;"
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                AddUtcDateTimeParam(cmd, "@modAt", modifiedAtUtc)
                AddUtcDateTimeParam(cmd, "@startUtc", fyStartUtc)
                AddUtcDateTimeParam(cmd, "@endUtc", fyEndUtcExclusive)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function HasOpeningBalanceEntryAsync(
            tx As IAccountingTransaction,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasOpeningBalanceEntryAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText = "SELECT 1 FROM Acc_JournalEntries WHERE EntryType = 1 LIMIT 1;"
                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
            End Using
        End Function

        Public Async Function HasJournalEntriesWithSourcePrefixAsync(
            tx As IAccountingTransaction,
            sourceRefPrefix As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasJournalEntriesWithSourcePrefixAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Acc_JournalEntries " &
                    "WHERE SourceReference = @exact OR SourceReference LIKE @prefix " &
                    "LIMIT 1;"
                cmd.Parameters.AddWithValue("@exact", sourceRefPrefix)
                cmd.Parameters.AddWithValue("@prefix", sourceRefPrefix & "-%")
                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
            End Using
        End Function

        Public Async Function GetLatestJournalEntryBySourcePrefixAsync(
            tx As IAccountingTransaction,
            baseSourceRef As String,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry) Implements IGeneralLedgerStore.GetLatestJournalEntryBySourcePrefixAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Dim header As JournalEntry = Nothing
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT e.Id, e.JournalNumber, e.EntryType, e.SourceApp, e.SourceReference, e.PeriodId, e.EntryDateUtc, e.Description, e.CreatedBy, e.CreatedAt, " &
                    "e.ReversedJournalEntryId, " &
                    "EXISTS (SELECT 1 FROM Acc_JournalEntries r WHERE r.ReversedJournalEntryId = e.Id) AS IsReversed " &
                    "FROM Acc_JournalEntries e " &
                    "WHERE e.SourceReference = @exact OR e.SourceReference LIKE @amendPattern " &
                    "ORDER BY e.Id DESC LIMIT 1;"
                cmd.Parameters.AddWithValue("@exact", baseSourceRef)
                cmd.Parameters.AddWithValue("@amendPattern", baseSourceRef & "-A%")
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        header = MapJournalEntryHeader(reader)
                    End If
                End Using
            End Using

            If header Is Nothing Then
                Return Nothing
            End If

            header.Lines = Await LoadJournalLinesAsync(mysqlTx.Connection, mysqlTx.Transaction, header.Id, ct).ConfigureAwait(False)
            header.TotalDebit = Math.Round(header.Lines.Sum(Function(l) l.Debit), 2, MidpointRounding.ToEven)
            header.TotalCredit = Math.Round(header.Lines.Sum(Function(l) l.Credit), 2, MidpointRounding.ToEven)
            Return header
        End Function

        Public Async Function InsertJournalEntryAsync(
            tx As IAccountingTransaction,
            draft As JournalPostingDraft,
            Optional ct As CancellationToken = Nothing) As Task(Of (EntryId As Integer, JournalNumber As String)) Implements IGeneralLedgerStore.InsertJournalEntryAsync

            If draft Is Nothing Then Throw New ArgumentNullException(NameOf(draft))
            If draft.Lines Is Nothing OrElse draft.Lines.Count < 2 OrElse draft.TotalDebit <> draft.TotalCredit Then
                Throw New InvalidOperationException("GL journal draft must contain at least two balanced lines.")
            End If

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Dim fiscalYear As Integer = ManilaBusinessClock.ToManila(draft.EntryDateUtc).Year
            Dim sourceApp As String = "VISTA.Accounting"
            Dim defaultPrefix As String = "JE-ACC"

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
                    "(JournalNumber, EntryType, SourceApp, SourceReference, PeriodId, EntryDateUtc, Description, ReversedJournalEntryId, CreatedBy, CreatedAt) " &
                    "VALUES (@jno, @etype, @app, @sref, @pid, @edate, @desc, @revId, @cby, @cat); " &
                    "SELECT LAST_INSERT_ID();"
                insEntry.Parameters.AddWithValue("@jno", journalNumber)
                insEntry.Parameters.AddWithValue("@etype", CInt(draft.EntryType))
                insEntry.Parameters.AddWithValue("@app", sourceApp)
                insEntry.Parameters.AddWithValue("@sref", sourceRef)
                insEntry.Parameters.AddWithValue("@pid", draft.PeriodId)
                AddUtcDateTimeParam(insEntry, "@edate", draft.EntryDateUtc)
                insEntry.Parameters.AddWithValue("@desc", description)
                insEntry.Parameters.AddWithValue("@revId", If(draft.ReversedJournalEntryId.HasValue, CObj(draft.ReversedJournalEntryId.Value), DBNull.Value))
                insEntry.Parameters.AddWithValue("@cby", draft.CreatedBy)
                AddUtcDateTimeParam(insEntry, "@cat", createdAtUtc)
                entryId = Convert.ToInt32(Await insEntry.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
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
                    insLine.Parameters.AddWithValue("@memo", If(String.IsNullOrWhiteSpace(line.LineMemo), CObj(DBNull.Value), line.LineMemo))
                    Await insLine.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next

            Return (entryId, journalNumber)
        End Function

        Public Async Function HasReversalEntryAsync(
            tx As IAccountingTransaction,
            journalEntryId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IGeneralLedgerStore.HasReversalEntryAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText = "SELECT 1 FROM Acc_JournalEntries WHERE ReversedJournalEntryId = @id LIMIT 1;"
                cmd.Parameters.AddWithValue("@id", journalEntryId)
                Dim scalar As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value
            End Using
        End Function

        Public Async Function InsertActivityLogAsync(
            tx As IAccountingTransaction,
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements IGeneralLedgerStore.InsertActivityLogAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If entry Is Nothing Then Throw New ArgumentNullException(NameOf(entry))

            Await ActivityLogWriter.InsertInTransactionAsync(mysqlTx.Connection, mysqlTx.Transaction, entry, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetJournalEntriesAsync(
            filter As JournalEntryFilter,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of JournalEntry)) Implements IGeneralLedgerStore.GetJournalEntriesAsync

            Dim list As New List(Of JournalEntry)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim sql As New StringBuilder(
                        "SELECT e.Id, e.JournalNumber, e.EntryType, e.SourceApp, e.SourceReference, e.PeriodId, " &
                        "e.EntryDateUtc, e.Description, e.CreatedBy, e.CreatedAt, e.ReversedJournalEntryId, " &
                        "EXISTS (SELECT 1 FROM Acc_JournalEntries r WHERE r.ReversedJournalEntryId = e.Id) AS IsReversed, " &
                        "COALESCE((SELECT SUM(l.Debit) FROM Acc_JournalEntryLines l WHERE l.JournalEntryId = e.Id), 0.00) AS TotalDebit, " &
                        "COALESCE((SELECT SUM(l.Credit) FROM Acc_JournalEntryLines l WHERE l.JournalEntryId = e.Id), 0.00) AS TotalCredit " &
                        "FROM Acc_JournalEntries e WHERE 1=1")

                    If filter IsNot Nothing Then
                        If filter.StartUtc.HasValue Then
                            sql.Append(" AND e.EntryDateUtc >= @startUtc")
                            AddUtcDateTimeParam(cmd, "@startUtc", filter.StartUtc.Value)
                        End If
                        If filter.EndUtcExclusive.HasValue Then
                            sql.Append(" AND e.EntryDateUtc < @endUtc")
                            AddUtcDateTimeParam(cmd, "@endUtc", filter.EndUtcExclusive.Value)
                        End If
                        If filter.EntryType.HasValue Then
                            sql.Append(" AND e.EntryType = @etype")
                            cmd.Parameters.AddWithValue("@etype", CInt(filter.EntryType.Value))
                        End If
                        If Not String.IsNullOrWhiteSpace(filter.SourceApp) Then
                            sql.Append(" AND e.SourceApp = @srcApp")
                            cmd.Parameters.AddWithValue("@srcApp", filter.SourceApp.Trim())
                        End If
                        If Not String.IsNullOrWhiteSpace(filter.AccountCode) Then
                            sql.Append(" AND EXISTS (SELECT 1 FROM Acc_JournalEntryLines lf WHERE lf.JournalEntryId = e.Id AND lf.AccountCode = @acctCode)")
                            cmd.Parameters.AddWithValue("@acctCode", filter.AccountCode.Trim())
                        End If
                        If Not String.IsNullOrWhiteSpace(filter.SearchText) Then
                            sql.Append(" AND (e.JournalNumber LIKE @q OR e.SourceReference LIKE @q OR e.Description LIKE @q)")
                            cmd.Parameters.AddWithValue("@q", "%" & filter.SearchText.Trim() & "%")
                        End If
                    End If

                    sql.Append(" ORDER BY e.EntryDateUtc DESC, e.Id DESC")
                    Dim limit As Integer = If(filter IsNot Nothing AndAlso filter.Limit.HasValue, Math.Max(1, filter.Limit.Value), 500)
                    sql.Append(" LIMIT @limit;")
                    cmd.Parameters.AddWithValue("@limit", limit)
                    cmd.CommandText = sql.ToString()

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim je As JournalEntry = MapJournalEntryHeader(reader)
                            je.TotalDebit = reader.GetDecimalSafe("TotalDebit")
                            je.TotalCredit = reader.GetDecimalSafe("TotalCredit")
                            list.Add(je)
                        End While
                    End Using
                End Using
            End Using
            Return list
        End Function

        Public Async Function GetJournalEntryByIdAsync(
            entryId As Integer,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of JournalEntry) Implements IGeneralLedgerStore.GetJournalEntryByIdAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim lockSuffix As String = If(lockMode = RowLockMode.ForUpdate, " FOR UPDATE", If(lockMode = RowLockMode.Share, " LOCK IN SHARE MODE", String.Empty))
            Dim sql As String =
                "SELECT e.Id, e.JournalNumber, e.EntryType, e.SourceApp, e.SourceReference, e.PeriodId, " &
                "e.EntryDateUtc, e.Description, e.CreatedBy, e.CreatedAt, e.ReversedJournalEntryId, " &
                "EXISTS (SELECT 1 FROM Acc_JournalEntries r WHERE r.ReversedJournalEntryId = e.Id) AS IsReversed " &
                $"FROM Acc_JournalEntries e WHERE e.Id = @id LIMIT 1{lockSuffix};"

            If mysqlTx IsNot Nothing Then
                Dim header As JournalEntry = Nothing
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", entryId)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            header = MapJournalEntryHeader(reader)
                        End If
                    End Using
                End Using
                If header Is Nothing Then
                    Return Nothing
                End If
                header.Lines = Await LoadJournalLinesAsync(mysqlTx.Connection, mysqlTx.Transaction, header.Id, ct).ConfigureAwait(False)
                header.TotalDebit = Math.Round(header.Lines.Sum(Function(l) l.Debit), 2, MidpointRounding.ToEven)
                header.TotalCredit = Math.Round(header.Lines.Sum(Function(l) l.Credit), 2, MidpointRounding.ToEven)
                Return header
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Dim header As JournalEntry = Nothing
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", entryId)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            header = MapJournalEntryHeader(reader)
                        End If
                    End Using
                End Using
                If header Is Nothing Then
                    Return Nothing
                End If
                header.Lines = Await LoadJournalLinesAsync(conn, Nothing, header.Id, ct).ConfigureAwait(False)
                header.TotalDebit = Math.Round(header.Lines.Sum(Function(l) l.Debit), 2, MidpointRounding.ToEven)
                header.TotalCredit = Math.Round(header.Lines.Sum(Function(l) l.Credit), 2, MidpointRounding.ToEven)
                Return header
            End Using
        End Function

        Public Async Function GetAccountOpeningBalanceAsync(
            accountCode As String,
            normalBalance As GlNormalBalance,
            startUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetAccountOpeningBalanceAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim expr As String = If(normalBalance = GlNormalBalance.Debit, "l.Debit - l.Credit", "l.Credit - l.Debit")
                    cmd.CommandText =
                        $"SELECT COALESCE(SUM({expr}), 0.00) " &
                        "FROM Acc_JournalEntryLines l " &
                        "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                        "WHERE l.AccountCode = @code AND e.EntryDateUtc < @startUtc;"
                    cmd.Parameters.AddWithValue("@code", accountCode)
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    Return Math.Round(Convert.ToDecimal(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture), 2, MidpointRounding.ToEven)
                End Using
            End Using
        End Function

        Public Async Function GetAccountLedgerRawRowsAsync(
            accountCode As String,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountLedgerRawRow)) Implements IGeneralLedgerStore.GetAccountLedgerRawRowsAsync

            Dim list As New List(Of GlAccountLedgerRawRow)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT e.Id AS JournalEntryId, e.JournalNumber, e.EntryType, e.EntryDateUtc, e.SourceApp, " &
                        "e.SourceReference, e.Description, l.LineMemo, l.Debit, l.Credit " &
                        "FROM Acc_JournalEntryLines l " &
                        "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                        "WHERE l.AccountCode = @code AND e.EntryDateUtc >= @startUtc AND e.EntryDateUtc < @endUtc " &
                        "ORDER BY e.EntryDateUtc ASC, e.Id ASC, l.Id ASC;"
                    cmd.Parameters.AddWithValue("@code", accountCode)
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(New GlAccountLedgerRawRow() With {
                                .JournalEntryId = reader.GetInt32Safe("JournalEntryId"),
                                .JournalNumber = reader.GetString("JournalNumber"),
                                .EntryType = CType(reader.GetInt32Safe("EntryType"), JournalEntryType),
                                .EntryDateUtc = reader.GetUtcDateTime("EntryDateUtc"),
                                .SourceApp = reader.GetString("SourceApp"),
                                .SourceReference = reader.GetString("SourceReference"),
                                .Description = reader.GetString("Description"),
                                .LineMemo = reader.GetNullableString("LineMemo"),
                                .Debit = reader.GetDecimalSafe("Debit"),
                                .Credit = reader.GetDecimalSafe("Credit")
                            })
                        End While
                    End Using
                End Using
            End Using
            Return list
        End Function

        Public Async Function GetGlActivityByAccountAndTypeAsync(
            startUtc As DateTime?,
            endUtcExclusive As DateTime,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of GlAccountActivityRow)) Implements IGeneralLedgerStore.GetGlActivityByAccountAndTypeAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx IsNot Nothing Then
                Return Await ReadGlActivityCoreAsync(mysqlTx.Connection, mysqlTx.Transaction, startUtc, endUtcExclusive, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadGlActivityCoreAsync(conn, Nothing, startUtc, endUtcExclusive, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadGlActivityCoreAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            startUtc As DateTime?,
            endUtcExclusive As DateTime,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of GlAccountActivityRow))

            Dim list As New List(Of GlAccountActivityRow)()
            Using cmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then cmd.Transaction = mysqlTx
                Dim startFilter As String = If(startUtc.HasValue, "e.EntryDateUtc >= @startUtc AND ", String.Empty)
                cmd.CommandText =
                    "SELECT l.AccountCode, e.EntryType, COALESCE(SUM(l.Debit), 0.00) AS TotalDebit, COALESCE(SUM(l.Credit), 0.00) AS TotalCredit " &
                    "FROM Acc_JournalEntryLines l " &
                    "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                    $"WHERE {startFilter}e.EntryDateUtc < @endUtc " &
                    "GROUP BY l.AccountCode, e.EntryType;"
                If startUtc.HasValue Then
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc.Value)
                End If
                AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(New GlAccountActivityRow() With {
                            .AccountCode = reader.GetString("AccountCode"),
                            .EntryType = CType(reader.GetInt32Safe("EntryType"), JournalEntryType),
                            .TotalDebit = reader.GetDecimalSafe("TotalDebit"),
                            .TotalCredit = reader.GetDecimalSafe("TotalCredit")
                        })
                    End While
                End Using
            End Using
            Return list
        End Function

        Public Async Function GetBeginningCashBalanceAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetBeginningCashBalanceAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COALESCE(SUM(l.Debit - l.Credit), 0.00) " &
                        "FROM Acc_JournalEntryLines l " &
                        "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                        "INNER JOIN Acc_ChartOfAccounts c ON c.AccountCode = l.AccountCode " &
                        "WHERE c.CashFlowCategory = 'Cash' " &
                        "AND ((e.EntryType = 1 AND e.EntryDateUtc < @endUtc) OR (e.EntryDateUtc < @startUtc AND e.EntryType NOT IN (1, 4)));"
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    Return Math.Round(Convert.ToDecimal(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture), 2, MidpointRounding.ToEven)
                End Using
            End Using
        End Function

        Public Async Function GetEndingCashBalanceAsync(
            endUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IGeneralLedgerStore.GetEndingCashBalanceAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COALESCE(SUM(l.Debit - l.Credit), 0.00) " &
                        "FROM Acc_JournalEntryLines l " &
                        "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                        "INNER JOIN Acc_ChartOfAccounts c ON c.AccountCode = l.AccountCode " &
                        "WHERE c.CashFlowCategory = 'Cash' AND e.EntryDateUtc < @endUtc;"
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    Return Math.Round(Convert.ToDecimal(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture), 2, MidpointRounding.ToEven)
                End Using
            End Using
        End Function

        Public Async Function GetSubLedgerReconciliationRawAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            asOfUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of SubLedgerReconciliationRawData) Implements IGeneralLedgerStore.GetSubLedgerReconciliationRawAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadSubLedgerReconciliationRawAsync(conn, Nothing, startUtc, endUtcExclusive, asOfUtcExclusive, ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetPeriodCloseReadinessRawAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of PeriodCloseReadinessRawData) Implements IGeneralLedgerStore.GetPeriodCloseReadinessRawAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx IsNot Nothing Then
                Return Await ReadPeriodCloseReadinessRawAsync(mysqlTx.Connection, mysqlTx.Transaction, startUtc, endUtcExclusive, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadPeriodCloseReadinessRawAsync(conn, Nothing, startUtc, endUtcExclusive, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadPeriodCloseReadinessRawAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            ct As CancellationToken) As Task(Of PeriodCloseReadinessRawData)

            Dim raw As New PeriodCloseReadinessRawData()

            Using cntCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then cntCmd.Transaction = mysqlTx
                cntCmd.CommandText =
                    "SELECT " &
                    "(SELECT COUNT(*) FROM Pos_CashierShifts WHERE Status = 1 AND OpenedAtUtc < @endUtc) AS OpenShifts, " &
                    "(SELECT COUNT(*) FROM Pos_PaymentIntents WHERE Status IN ('PaidUnreconciled', 'RefundingUnreconciled', 'RefundingVoid') AND CreatedAtUtc < @endUtc) AS UnresolvedIntents, " &
                    "(SELECT COUNT(*) FROM Pos_PaymentIntents WHERE Status = 'Pending' AND CreatedAtUtc < @endUtc) AS PendingIntents, " &
                    "(SELECT COUNT(*) FROM Pur_PurchaseOrders WHERE IsDeleted = 0 AND Status = 3 AND OrderDate < @endUtc) AS UnverifiedPos;"
                AddUtcDateTimeParam(cntCmd, "@endUtc", endUtcExclusive)
                Using reader As MySqlDataReader = Await cntCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        raw.OpenCashierShiftCount = reader.GetInt32Safe("OpenShifts")
                        raw.UnresolvedPaymentIntentCount = reader.GetInt32Safe("UnresolvedIntents")
                        raw.PendingPaymentIntentCount = reader.GetInt32Safe("PendingIntents")
                        raw.UnverifiedReceivedPoCount = reader.GetInt32Safe("UnverifiedPos")
                    End If
                End Using
            End Using

            Dim startManila As Date = ManilaBusinessClock.ToManila(startUtc).Date
            Dim lastInclusiveManila As Date = ManilaBusinessClock.ToManila(endUtcExclusive.AddTicks(-1)).Date
            If lastInclusiveManila < startManila Then
                lastInclusiveManila = startManila
            End If

            Dim filedMonthly As New HashSet(Of (Year As Integer, Period As Integer))()
            Dim filedQuarterly As New HashSet(Of (Year As Integer, Period As Integer))()
            Using vatCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then vatCmd.Transaction = mysqlTx
                vatCmd.CommandText =
                    "SELECT DISTINCT Year, Period, PeriodType " &
                    "FROM Acc_VatReturns " &
                    "WHERE FilingStatus >= 2 AND Year BETWEEN @startYr AND @endYr;"
                vatCmd.Parameters.AddWithValue("@startYr", startManila.Year)
                vatCmd.Parameters.AddWithValue("@endYr", lastInclusiveManila.Year)
                Using reader As MySqlDataReader = Await vatCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim yr As Integer = reader.GetInt32Safe("Year")
                        Dim pd As Integer = reader.GetInt32Safe("Period")
                        Dim pt As Integer = reader.GetInt32Safe("PeriodType")
                        If pt = CInt(VatReturnPeriodType.Monthly) Then
                            filedMonthly.Add((yr, pd))
                        ElseIf pt = CInt(VatReturnPeriodType.Quarterly) Then
                            filedQuarterly.Add((yr, pd))
                        End If
                    End While
                End Using
            End Using

            Dim uncoveredMonths As Integer = 0
            Dim cursor As New Date(startManila.Year, startManila.Month, 1)
            Dim endMonth As New Date(lastInclusiveManila.Year, lastInclusiveManila.Month, 1)
            While cursor <= endMonth
                Dim qtr As Integer = ((cursor.Month - 1) \ 3) + 1
                If Not filedMonthly.Contains((cursor.Year, cursor.Month)) AndAlso Not filedQuarterly.Contains((cursor.Year, qtr)) Then
                    uncoveredMonths += 1
                End If
                cursor = cursor.AddMonths(1)
            End While
            raw.UncoveredBirPeriodCount = uncoveredMonths
            raw.ReconciliationRaw = Await ReadSubLedgerReconciliationRawAsync(conn, mysqlTx, startUtc, endUtcExclusive, endUtcExclusive, ct).ConfigureAwait(False)
            Return raw
        End Function

        Private Shared Async Function ReadSubLedgerReconciliationRawAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            asOfUtcExclusive As DateTime,
            ct As CancellationToken) As Task(Of SubLedgerReconciliationRawData)

            Dim raw As New SubLedgerReconciliationRawData()
            ' 1. Control accounts + unfiled VAT balances as of end of queried period
            Using glCtrlCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then glCtrlCmd.Transaction = mysqlTx
                glCtrlCmd.CommandText =
                    "SELECT " &
                    "COALESCE(SUM(CASE WHEN l.AccountCode = '1120' THEN l.Debit - l.Credit ELSE 0.00 END), 0.00) AS GlAr, " &
                    "COALESCE(SUM(CASE WHEN l.AccountCode = '2010' THEN l.Credit - l.Debit ELSE 0.00 END), 0.00) AS GlAp, " &
                    "COALESCE(SUM(CASE WHEN l.AccountCode = '1200' THEN l.Debit - l.Credit ELSE 0.00 END), 0.00) AS GlInv, " &
                    "COALESCE(SUM(CASE WHEN l.AccountCode = '2110' THEN l.Credit - l.Debit WHEN l.AccountCode = '1150' THEN -(l.Debit - l.Credit) ELSE 0.00 END), 0.00) AS GlUnfiledVat " &
                    "FROM Acc_JournalEntryLines l " &
                    "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                    "WHERE e.EntryDateUtc < @asOfUtc AND l.AccountCode IN ('1120', '2010', '1200', '2110', '1150');"
                AddUtcDateTimeParam(glCtrlCmd, "@asOfUtc", asOfUtcExclusive)
                Using reader As MySqlDataReader = Await glCtrlCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        raw.GlArBalance = reader.GetDecimalSafe("GlAr")
                        raw.GlApBalance = reader.GetDecimalSafe("GlAp")
                        raw.GlInventoryBalance = reader.GetDecimalSafe("GlInv")
                        raw.GlUnfiledNetVat = reader.GetDecimalSafe("GlUnfiledVat")
                    End If
                End Using
            End Using

            ' 2. Sub-ledger AR, AP, Inventory batch GL cost
            Using subBalCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then subBalCmd.Transaction = mysqlTx
                subBalCmd.CommandText =
                    "SELECT " &
                    "COALESCE((SELECT ROUND(SUM(CurrentBalance), 2) FROM Pos_CreditAccounts WHERE IsDeleted = 0), 0.00) AS SubAr, " &
                    "COALESCE((SELECT ROUND(SUM(CASE WHEN IsPaid = 0 THEN Balance ELSE 0.0000 END), 2) FROM Pur_AccountsPayable), 0.00) AS SubAp, " &
                    "COALESCE((SELECT ROUND(SUM(RemainingGlCost), 2) FROM Inv_StockBatches WHERE QuantityRemaining > 0), 0.00) AS SubInv;"
                Using reader As MySqlDataReader = Await subBalCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        raw.SubLedgerArBalance = reader.GetDecimalSafe("SubAr")
                        raw.SubLedgerApBalance = reader.GetDecimalSafe("SubAp")
                        raw.SubLedgerInventoryBalance = reader.GetDecimalSafe("SubInv")
                    End If
                End Using
            End Using

            ' 3. Sub-ledger unfiled Net VAT (OutputVat - InputVat for Manila months not covered by a filed 2550M/2550Q)
            Dim unfiledOutVat As Decimal = 0D
            Using outVatCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then outVatCmd.Transaction = mysqlTx
                outVatCmd.CommandText =
                    "SELECT COALESCE(ROUND(SUM(rr.OutputVat), 2), 0.00) " &
                    "FROM Acc_RevenueRecords rr " &
                    "WHERE rr.RecordDate < @asOfUtc " &
                    "AND NOT EXISTS (" &
                    "    SELECT 1 FROM Acc_VatReturns vr " &
                    "    WHERE vr.FilingStatus >= 2 " &
                    "      AND ((vr.FormType = 0 AND vr.Year = YEAR(rr.RecordDate + INTERVAL 8 HOUR) AND vr.Period = MONTH(rr.RecordDate + INTERVAL 8 HOUR)) " &
                    "        OR (vr.FormType = 1 AND vr.Year = YEAR(rr.RecordDate + INTERVAL 8 HOUR) AND vr.Period = QUARTER(rr.RecordDate + INTERVAL 8 HOUR)))" &
                    ");"
                AddUtcDateTimeParam(outVatCmd, "@asOfUtc", asOfUtcExclusive)
                unfiledOutVat = Convert.ToDecimal(Await outVatCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using

            Dim unfiledInVatReceipts As Decimal = 0D
            Using inVatCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then inVatCmd.Transaction = mysqlTx
                inVatCmd.CommandText =
                    "SELECT COALESCE(SUM(grl.VatAmount), 0.0000) " &
                    "FROM Pur_GoodsReceiptLines grl " &
                    "INNER JOIN Pur_GoodsReceipts gr ON gr.Id = grl.GoodsReceiptId " &
                    "WHERE gr.ReceivedDate < @asOfUtc AND grl.VatClassification = 0 AND grl.QuantityReceived > 0 " &
                    "AND NOT EXISTS (" &
                    "    SELECT 1 FROM Acc_VatReturns vr " &
                    "    WHERE vr.FilingStatus >= 2 " &
                    "      AND ((vr.FormType = 0 AND vr.Year = YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AND vr.Period = MONTH(gr.ReceivedDate + INTERVAL 8 HOUR)) " &
                    "        OR (vr.FormType = 1 AND vr.Year = YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AND vr.Period = QUARTER(gr.ReceivedDate + INTERVAL 8 HOUR)))" &
                    ");"
                AddUtcDateTimeParam(inVatCmd, "@asOfUtc", asOfUtcExclusive)
                unfiledInVatReceipts = Convert.ToDecimal(Await inVatCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using

            Dim unfiledInVatReturns As Decimal = 0D
            Using rtvVatCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then rtvVatCmd.Transaction = mysqlTx
                rtvVatCmd.CommandText =
                    "SELECT COALESCE(SUM(vrl.VatAmountReversal), 0.0000) " &
                    "FROM Pur_VendorReturnLines vrl " &
                    "INNER JOIN Pur_VendorReturns vr ON vr.Id = vrl.VendorReturnId " &
                    "WHERE vr.ReturnDate < @asOfUtc AND vrl.VatClassification = 0 AND vrl.QuantityReturned > 0 " &
                    "AND NOT EXISTS (" &
                    "    SELECT 1 FROM Acc_VatReturns vatr " &
                    "    WHERE vatr.FilingStatus >= 2 " &
                    "      AND ((vatr.FormType = 0 AND vatr.Year = YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AND vatr.Period = MONTH(vr.ReturnDate + INTERVAL 8 HOUR)) " &
                    "        OR (vatr.FormType = 1 AND vatr.Year = YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AND vatr.Period = QUARTER(vr.ReturnDate + INTERVAL 8 HOUR)))" &
                    ");"
                AddUtcDateTimeParam(rtvVatCmd, "@asOfUtc", asOfUtcExclusive)
                unfiledInVatReturns = Convert.ToDecimal(Await rtvVatCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using

            Dim unfiledInVat As Decimal = Math.Round(unfiledInVatReceipts - unfiledInVatReturns, 2, MidpointRounding.ToEven)
            raw.SubLedgerUnfiledNetVat = Math.Round(unfiledOutVat - unfiledInVat, 2, MidpointRounding.ToEven)

            ' 4. Operational Revenue & Expenses for queried period (supports custom Expense accounts outside 6xxx)
            Using opGlCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then opGlCmd.Transaction = mysqlTx
                opGlCmd.CommandText =
                    "SELECT " &
                    "COALESCE(SUM(CASE WHEN l.AccountCode IN ('4010', '4020') THEN l.Credit - l.Debit ELSE 0.00 END), 0.00) AS GlOpRev, " &
                    "COALESCE(SUM(CASE WHEN c.AccountType = 'Expense' AND l.AccountCode NOT IN ('5010', '5030', '6070', '6080') THEN l.Debit - l.Credit ELSE 0.00 END), 0.00) AS GlOpExp " &
                    "FROM Acc_JournalEntryLines l " &
                    "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                    "INNER JOIN Acc_ChartOfAccounts c ON c.AccountCode = l.AccountCode " &
                    "WHERE e.EntryType = 2 AND e.EntryDateUtc >= @startUtc AND e.EntryDateUtc < @endUtc;"
                AddUtcDateTimeParam(opGlCmd, "@startUtc", startUtc)
                AddUtcDateTimeParam(opGlCmd, "@endUtc", endUtcExclusive)
                Using reader As MySqlDataReader = Await opGlCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        raw.GlOperationalRevenue = reader.GetDecimalSafe("GlOpRev")
                        raw.GlOperationalExpenses = reader.GetDecimalSafe("GlOpExp")
                    End If
                End Using
            End Using

            Using subPeriodCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then subPeriodCmd.Transaction = mysqlTx
                subPeriodCmd.CommandText =
                    "SELECT " &
                    "COALESCE((SELECT ROUND(SUM(NetAmount - OutputVat), 2) FROM Acc_RevenueRecords WHERE RecordDate >= @startUtc AND RecordDate < @endUtc), 0.00) AS SubRev, " &
                    "COALESCE((SELECT ROUND(SUM(Amount), 2) FROM Acc_ExpenseRecords WHERE RecordDate >= @startUtc AND RecordDate < @endUtc), 0.00) AS SubExp;"
                AddUtcDateTimeParam(subPeriodCmd, "@startUtc", startUtc)
                AddUtcDateTimeParam(subPeriodCmd, "@endUtc", endUtcExclusive)
                Using reader As MySqlDataReader = Await subPeriodCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        raw.SubLedgerRevenue = reader.GetDecimalSafe("SubRev")
                        raw.SubLedgerExpenses = reader.GetDecimalSafe("SubExp")
                    End If
                End Using
            End Using

            Return raw
        End Function

        Public Async Function GetArAgingRawAsync(
            asOfUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawArAgingCandidate)) Implements IGeneralLedgerStore.GetArAgingRawAsync

            Dim results As New List(Of RawArAgingCandidate)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "WITH credit_fifo AS (" &
                        "    SELECT t.CreditAccountId, t.TransactionDate, " &
                        "           SUM(t.TotalAmount) OVER (PARTITION BY t.CreditAccountId ORDER BY t.TransactionDate ASC, t.Id ASC) AS CumCredit, " &
                        "           SUM(t.TotalAmount) OVER (PARTITION BY t.CreditAccountId) AS AllCredit " &
                        "    FROM Pos_SalesTransactions t " &
                        "    WHERE t.PaymentMethod = 4 AND t.IsVoided = 0 AND t.TransactionDate < @asOfUtc" &
                        ") " &
                        "SELECT c.Id AS CreditAccountId, c.CustomerName, c.Phone, c.IsBlocked, c.CurrentBalance, " &
                        "COALESCE((" &
                        "    SELECT MIN(f.TransactionDate) FROM credit_fifo f " &
                        "    WHERE f.CreditAccountId = c.Id AND f.CumCredit > GREATEST(0.0000, f.AllCredit - c.CurrentBalance)" &
                        "), c.LastTransactionDate) AS AnchorDateUtc " &
                        "FROM Pos_CreditAccounts c " &
                        "WHERE c.IsDeleted = 0 AND c.CurrentBalance > 0.0000 " &
                        "ORDER BY AnchorDateUtc ASC, c.Id ASC;"
                    AddUtcDateTimeParam(cmd, "@asOfUtc", asOfUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(New RawArAgingCandidate() With {
                                .CreditAccountId = reader.GetInt32Safe("CreditAccountId"),
                                .CustomerName = If(reader.GetNullableString("CustomerName"), String.Empty),
                                .Phone = reader.GetNullableString("Phone"),
                                .IsBlocked = reader.GetBooleanSafe("IsBlocked"),
                                .CurrentBalance = Math.Round(reader.GetDecimalSafe("CurrentBalance"), 2, MidpointRounding.ToEven),
                                .AnchorDateUtc = reader.GetNullableUtcDateTime("AnchorDateUtc")
                            })
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function GetApAgingRawAsync(
            asOfUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RawApAgingCandidate)) Implements IGeneralLedgerStore.GetApAgingRawAsync

            Dim results As New List(Of RawApAgingCandidate)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT ap.Id AS AccountsPayableId, ap.VendorId, COALESCE(v.Name, '') AS VendorName, " &
                        "COALESCE(ap.InvoiceNumber, po.OrderNumber, '') AS ReferenceNumber, " &
                        "ap.InvoiceDate, ap.DueDate, ap.TotalAmount, " &
                        "COALESCE(p.PaidAmt, 0.00) AS PaidAsOfDate, " &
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
                        "AND ROUND(ap.TotalAmount - COALESCE(p.PaidAmt, 0.00) - COALESCE(rtv.CreditAmt, 0.00), 2) > 0.00 " &
                        "ORDER BY ap.InvoiceDate ASC, ap.Id ASC;"
                    AddUtcDateTimeParam(cmd, "@asOfUtc", asOfUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(New RawApAgingCandidate() With {
                                .AccountsPayableId = reader.GetInt32Safe("AccountsPayableId"),
                                .VendorId = reader.GetInt32Safe("VendorId"),
                                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                                .ReferenceNumber = If(reader.GetNullableString("ReferenceNumber"), String.Empty),
                                .InvoiceDateUtc = reader.GetUtcDateTime("InvoiceDate"),
                                .DueDateUtc = reader.GetUtcDateTime("DueDate"),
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

        Public Async Function GetAvailableFiscalYearsAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Integer)) Implements IGeneralLedgerStore.GetAvailableFiscalYearsAsync

            Dim years As New HashSet(Of Integer)()
            years.Add(ManilaBusinessClock.TodayManila().Year)

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT DISTINCT YEAR(DATE_ADD(StartDate, INTERVAL 8 HOUR)) AS FiscalYear FROM Acc_FinancialPeriods WHERE IsClosed = 1 " &
                        "UNION " &
                        "SELECT DISTINCT YEAR(DATE_ADD(EntryDateUtc, INTERVAL 8 HOUR)) AS FiscalYear FROM Acc_JournalEntries " &
                        "UNION " &
                        "SELECT DISTINCT `Year` AS FiscalYear FROM Acc_VatReturns " &
                        "UNION " &
                        "SELECT DISTINCT YEAR(DATE_ADD(TransactionDate, INTERVAL 8 HOUR)) AS FiscalYear FROM Pos_SalesTransactions " &
                        "UNION " &
                        "SELECT DISTINCT YEAR(DATE_ADD(ReceivedDate, INTERVAL 8 HOUR)) AS FiscalYear FROM Pur_GoodsReceipts;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            If Not reader.IsDBNull(0) Then
                                Dim y As Integer = reader.GetInt32(0)
                                If y >= 2000 AndAlso y <= 2100 Then
                                    years.Add(y)
                                End If
                            End If
                        End While
                    End Using
                End Using
            End Using

            Return years.OrderByDescending(Function(y) y).ToList()
        End Function

        Private Shared Async Function LoadJournalLinesAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            entryId As Integer,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of JournalEntryLine))

            Dim lines As New List(Of JournalEntryLine)()
            Using cmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then cmd.Transaction = mysqlTx
                cmd.CommandText =
                    "SELECT l.Id, l.JournalEntryId, l.AccountCode, COALESCE(c.AccountName, '') AS AccountName, l.Debit, l.Credit, l.LineMemo " &
                    "FROM Acc_JournalEntryLines l " &
                    "LEFT JOIN Acc_ChartOfAccounts c ON c.AccountCode = l.AccountCode " &
                    "WHERE l.JournalEntryId = @jeId ORDER BY l.Id ASC;"
                cmd.Parameters.AddWithValue("@jeId", entryId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        lines.Add(New JournalEntryLine() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .JournalEntryId = reader.GetInt32Safe("JournalEntryId"),
                            .AccountCode = reader.GetString("AccountCode"),
                            .AccountName = If(reader.GetNullableString("AccountName"), String.Empty),
                            .Debit = reader.GetDecimalSafe("Debit"),
                            .Credit = reader.GetDecimalSafe("Credit"),
                            .LineMemo = reader.GetNullableString("LineMemo")
                        })
                    End While
                End Using
            End Using
            Return lines
        End Function

        Private Shared Function MapChartOfAccount(reader As MySqlDataReader) As ChartOfAccount
            Return New ChartOfAccount() With {
                .Id = reader.GetInt32Safe("Id"),
                .AccountCode = reader.GetString("AccountCode"),
                .AccountName = reader.GetString("AccountName"),
                .AccountType = [Enum].Parse(Of GlAccountType)(reader.GetString("AccountType"), True),
                .NormalBalance = [Enum].Parse(Of GlNormalBalance)(reader.GetString("NormalBalance"), True),
                .CashFlowCategory = [Enum].Parse(Of GlCashFlowCategory)(reader.GetString("CashFlowCategory"), True),
                .IsSystem = reader.GetBooleanSafe("IsSystem"),
                .AllowManualEntry = reader.GetBooleanSafe("AllowManualEntry"),
                .IsActive = reader.GetBooleanSafe("IsActive"),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .UpdatedAt = reader.GetNullableUtcDateTime("UpdatedAt")
            }
        End Function

        Private Shared Function MapJournalEntryHeader(reader As MySqlDataReader) As JournalEntry
            Return New JournalEntry() With {
                .Id = reader.GetInt32Safe("Id"),
                .JournalNumber = reader.GetString("JournalNumber"),
                .EntryType = CType(reader.GetInt32Safe("EntryType"), JournalEntryType),
                .SourceApp = reader.GetString("SourceApp"),
                .SourceReference = reader.GetString("SourceReference"),
                .PeriodId = reader.GetInt32Safe("PeriodId"),
                .EntryDateUtc = reader.GetUtcDateTime("EntryDateUtc"),
                .Description = reader.GetString("Description"),
                .CreatedBy = reader.GetString("CreatedBy"),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ReversedJournalEntryId = reader.GetNullableInt32("ReversedJournalEntryId"),
                .IsReversed = reader.GetBooleanSafe("IsReversed")
            }
        End Function
    End Class
End Namespace
