Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Text
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Repositories
    Public NotInheritable Class VatReportingStore
        Implements IVatReportingStore

        Private Const LineBatchSize As Integer = 1000
        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function GetVatConfigurationAsync(
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot) Implements IVatReportingStore.GetVatConfigurationAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String =
                "SELECT Id, IsVatRegistered, VatRate, NonVatPercentageTaxRate, EffectiveFrom, BusinessTIN, BusinessName, BusinessAddress, RowVersion " &
                $"FROM Pos_VatConfiguration WHERE Id = 1{LockClause(lockMode)};"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVatConfiguration(reader)
                        End If
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                                Return MapVatConfiguration(reader)
                            End If
                        End Using
                    End Using
                End Using
            End If

            Return Nothing
        End Function

        Public Async Function GetLiveTaxPreviewScalarAsync(
            monthStartUtc As DateTime,
            monthEndUtcExclusive As DateTime,
            quarterStartUtc As DateTime,
            quarterEndUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of TaxPreviewScalarResult) Implements IVatReportingStore.GetLiveTaxPreviewScalarAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Dim cfg As VatConfigurationSnapshot = Nothing
                Using cfgCmd As MySqlCommand = conn.CreateCommand()
                    cfgCmd.CommandText =
                        "SELECT Id, IsVatRegistered, VatRate, NonVatPercentageTaxRate, EffectiveFrom, BusinessTIN, BusinessName, BusinessAddress, RowVersion " &
                        "FROM Pos_VatConfiguration WHERE Id = 1;"
                    Using reader As MySqlDataReader = Await cfgCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            cfg = MapVatConfiguration(reader)
                        End If
                    End Using
                End Using

                If cfg Is Nothing Then
                    Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing.")
                End If

                If cfg.IsVatRegistered Then
                    Dim outputVat As Decimal = 0D
                    Using outCmd As MySqlCommand = conn.CreateCommand()
                        outCmd.CommandText =
                            "SELECT COALESCE(SUM(OutputVat), 0.0000) " &
                            "FROM Acc_RevenueRecords " &
                            "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc;"
                        AddUtcDateTimeParam(outCmd, "@startUtc", monthStartUtc)
                        AddUtcDateTimeParam(outCmd, "@endUtc", monthEndUtcExclusive)
                        outputVat = Math.Round(Convert.ToDecimal(Await outCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture), 2, MidpointRounding.ToEven)
                    End Using

                    Dim receiptInputVat As Decimal = 0D
                    Using inCmd As MySqlCommand = conn.CreateCommand()
                        inCmd.CommandText =
                            "SELECT COALESCE(SUM(grl.VatAmount), 0.0000) " &
                            "FROM Pur_GoodsReceiptLines grl " &
                            "INNER JOIN Pur_GoodsReceipts gr ON gr.Id = grl.GoodsReceiptId " &
                            "WHERE gr.ReceivedDate >= @startUtc AND gr.ReceivedDate < @endUtc " &
                            "AND grl.VatClassification = 0 AND grl.QuantityReceived > 0;"
                        AddUtcDateTimeParam(inCmd, "@startUtc", monthStartUtc)
                        AddUtcDateTimeParam(inCmd, "@endUtc", monthEndUtcExclusive)
                        receiptInputVat = Convert.ToDecimal(Await inCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                    End Using

                    Dim rtvInputVatReversal As Decimal = 0D
                    Using rtvCmd As MySqlCommand = conn.CreateCommand()
                        rtvCmd.CommandText =
                            "SELECT COALESCE(SUM(vrl.VatAmountReversal), 0.0000) " &
                            "FROM Pur_VendorReturnLines vrl " &
                            "INNER JOIN Pur_VendorReturns vr ON vr.Id = vrl.VendorReturnId " &
                            "WHERE vr.ReturnDate >= @startUtc AND vr.ReturnDate < @endUtc " &
                            "AND vrl.VatClassification = 0 AND vrl.QuantityReturned > 0;"
                        AddUtcDateTimeParam(rtvCmd, "@startUtc", monthStartUtc)
                        AddUtcDateTimeParam(rtvCmd, "@endUtc", monthEndUtcExclusive)
                        rtvInputVatReversal = Convert.ToDecimal(Await rtvCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                    End Using

                    Dim inputVat As Decimal = Math.Round(receiptInputVat - rtvInputVatReversal, 2, MidpointRounding.ToEven)

                    Return New TaxPreviewScalarResult() With {
                        .IsVatRegistered = True,
                        .ActiveTaxRate = cfg.VatRate,
                        .FormLabel = "2550M",
                        .TaxPayable = Math.Round(outputVat - inputVat, 2, MidpointRounding.ToEven)
                    }
                Else
                    Dim exemptSales As Decimal = 0D
                    Using pctCmd As MySqlCommand = conn.CreateCommand()
                        pctCmd.CommandText =
                            "SELECT COALESCE(SUM(NetAmount), 0.0000) " &
                            "FROM Acc_RevenueRecords " &
                            "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc " &
                            "AND OutputVat = 0 AND VatTreatment <> 0;"
                        AddUtcDateTimeParam(pctCmd, "@startUtc", quarterStartUtc)
                        AddUtcDateTimeParam(pctCmd, "@endUtc", quarterEndUtcExclusive)
                        exemptSales = Convert.ToDecimal(Await pctCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                    End Using

                    Return New TaxPreviewScalarResult() With {
                        .IsVatRegistered = False,
                        .ActiveTaxRate = cfg.NonVatPercentageTaxRate,
                        .FormLabel = "2551Q",
                        .TaxPayable = Math.Round(exemptSales * cfg.NonVatPercentageTaxRate, 2, MidpointRounding.ToEven)
                    }
                End If
            End Using
        End Function

        Public Async Function GetHistoricalVatRegistrationSnapshotAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean?) Implements IVatReportingStore.GetHistoricalVatRegistrationSnapshotAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim values As New List(Of Boolean)()
            Dim sql As String =
                "SELECT DISTINCT IsVatRegisteredSnapshot " &
                "FROM Pos_SalesTransactions " &
                "WHERE IsVoided = 0 AND TransactionDate >= @startUtc AND TransactionDate < @endUtc;"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            values.Add(reader.GetBooleanSafe("IsVatRegisteredSnapshot"))
                        End While
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                        AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                values.Add(reader.GetBooleanSafe("IsVatRegisteredSnapshot"))
                            End While
                        End Using
                    End Using
                End Using
            End If

            If values.Count = 0 Then Return Nothing
            If values.Count > 1 Then
                Throw New InvalidOperationException("Period contains mixed VAT and Non-VAT historical transaction snapshots.")
            End If
            Return values(0)
        End Function

        Public Async Function LockCoveringMonthlyPeriodsAsync(
            tx As IAccountingTransaction,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional lockMode As RowLockMode = RowLockMode.ForUpdate,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements IVatReportingStore.LockCoveringMonthlyPeriodsAsync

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

        Public Async Function GetSourceSalesForVatPeriodAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourceSaleLine)) Implements IVatReportingStore.GetSourceSalesForVatPeriodAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String =
                "SELECT Id, RecordDate, VatTreatment, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, NetAmount " &
                "FROM Acc_RevenueRecords " &
                "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc " &
                $"ORDER BY RecordDate ASC, Id ASC{LockClause(lockMode)};"

            Dim list As New List(Of VatSourceSaleLine)()
            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapVatSourceSale(reader))
                        End While
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                        AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                list.Add(MapVatSourceSale(reader))
                            End While
                        End Using
                    End Using
                End Using
            End If

            Return list
        End Function

        Public Async Function GetSourcePurchasesForVatPeriodAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatSourcePurchaseLine)) Implements IVatReportingStore.GetSourcePurchasesForVatPeriodAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim lockClauseText As String = LockClause(lockMode)
            Dim receiptSql As String =
                "SELECT grl.Id, gr.ReceivedDate, grl.VatClassification, grl.QuantityReceived, grl.UnitCost, grl.VatableSales, grl.VatAmount, " &
                "'Pur_GoodsReceiptLines' AS SourceTable " &
                "FROM Pur_GoodsReceiptLines grl " &
                "INNER JOIN Pur_GoodsReceipts gr ON gr.Id = grl.GoodsReceiptId " &
                "WHERE gr.ReceivedDate >= @startUtc AND gr.ReceivedDate < @endUtc AND grl.QuantityReceived > 0 " &
                $"ORDER BY gr.ReceivedDate ASC, grl.Id ASC{lockClauseText};"
            Dim rtvSql As String =
                "SELECT vrl.Id, vr.ReturnDate AS ReceivedDate, vrl.VatClassification, -vrl.QuantityReturned AS QuantityReceived, " &
                "vrl.GrossUnitCost AS UnitCost, -vrl.VatableSalesReversal AS VatableSales, -vrl.VatAmountReversal AS VatAmount, " &
                "'Pur_VendorReturnLines' AS SourceTable " &
                "FROM Pur_VendorReturnLines vrl " &
                "INNER JOIN Pur_VendorReturns vr ON vr.Id = vrl.VendorReturnId " &
                "WHERE vr.ReturnDate >= @startUtc AND vr.ReturnDate < @endUtc AND vrl.QuantityReturned > 0 " &
                $"ORDER BY vr.ReturnDate ASC, vrl.Id ASC{lockClauseText};"

            Dim list As New List(Of VatSourcePurchaseLine)()
            If mysqlTx IsNot Nothing Then
                For Each sqlText As String In {receiptSql, rtvSql}
                    Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                        cmd.Transaction = mysqlTx.Transaction
                        cmd.CommandText = sqlText
                        AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                        AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                list.Add(MapVatSourcePurchase(reader))
                            End While
                        End Using
                    End Using
                Next
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    For Each sqlText As String In {receiptSql, rtvSql}
                        Using cmd As MySqlCommand = conn.CreateCommand()
                            cmd.CommandText = sqlText
                            AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                            AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                            Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                                While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                    list.Add(MapVatSourcePurchase(reader))
                                End While
                            End Using
                        End Using
                    Next
                End Using
            End If

            list.Sort(Function(a, b)
                          Dim cmpDate As Integer = a.TransactionDate.CompareTo(b.TransactionDate)
                          If cmpDate <> 0 Then Return cmpDate
                          Dim cmpTable As Integer = String.CompareOrdinal(a.SourceTable, b.SourceTable)
                          If cmpTable <> 0 Then Return cmpTable
                          Return a.SourceRowId.CompareTo(b.SourceRowId)
                      End Function)
            Return list
        End Function

        Public Async Function GetLatestVatReturnAsync(
            year As Integer,
            period As Integer,
            periodType As VatReturnPeriodType,
            formType As BirFormType,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetLatestVatReturnAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String =
                "SELECT Id, Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, " &
                "TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, FiledAt, FiledBy, ExternalFilingReference, GeneratedAt, " &
                "IsVatRegisteredSnapshot, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                "FROM Acc_VatReturns " &
                "WHERE Year = @yr AND Period = @pd AND PeriodType = @pt AND FormType = @ft " &
                $"ORDER BY AmendmentNumber DESC LIMIT 1{LockClause(lockMode)};"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@yr", year)
                    cmd.Parameters.AddWithValue("@pd", period)
                    cmd.Parameters.AddWithValue("@pt", CInt(periodType))
                    cmd.Parameters.AddWithValue("@ft", CInt(formType))
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVatReturn(reader)
                        End If
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.Parameters.AddWithValue("@yr", year)
                        cmd.Parameters.AddWithValue("@pd", period)
                        cmd.Parameters.AddWithValue("@pt", CInt(periodType))
                        cmd.Parameters.AddWithValue("@ft", CInt(formType))
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                                Return MapVatReturn(reader)
                            End If
                        End Using
                    End Using
                End Using
            End If

            Return Nothing
        End Function

        Public Async Function GetVatReturnByIdAsync(
            id As Integer,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReturn) Implements IVatReportingStore.GetVatReturnByIdAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String =
                "SELECT Id, Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, " &
                "TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, FiledAt, FiledBy, ExternalFilingReference, GeneratedAt, " &
                "IsVatRegisteredSnapshot, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                $"FROM Acc_VatReturns WHERE Id = @id{LockClause(lockMode)};"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", id)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVatReturn(reader)
                        End If
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        cmd.Parameters.AddWithValue("@id", id)
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                                Return MapVatReturn(reader)
                            End If
                        End Using
                    End Using
                End Using
            End If

            Return Nothing
        End Function

        Public Async Function GetVatReturnHistoryAsync(
            year As Integer,
            period As Integer,
            periodType As VatReturnPeriodType,
            formType As BirFormType,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnVersionOption)) Implements IVatReportingStore.GetVatReturnHistoryAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx IsNot Nothing Then
                Return Await ReadVatReturnHistoryCoreAsync(mysqlTx.Connection, mysqlTx.Transaction, year, period, periodType, formType, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadVatReturnHistoryCoreAsync(conn, Nothing, year, period, periodType, formType, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadVatReturnHistoryCoreAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            year As Integer,
            period As Integer,
            periodType As VatReturnPeriodType,
            formType As BirFormType,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of VatReturnVersionOption))

            Dim list As New List(Of VatReturnVersionOption)()
            Using cmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then cmd.Transaction = mysqlTx
                cmd.CommandText =
                    "SELECT Id, AmendmentNumber, FilingStatus, GeneratedAt, FiledAt, RowVersion " &
                    "FROM Acc_VatReturns " &
                    "WHERE Year = @yr AND Period = @pd AND PeriodType = @pt AND FormType = @ft " &
                    "ORDER BY AmendmentNumber DESC;"
                cmd.Parameters.AddWithValue("@yr", year)
                cmd.Parameters.AddWithValue("@pd", period)
                cmd.Parameters.AddWithValue("@pt", CInt(periodType))
                cmd.Parameters.AddWithValue("@ft", CInt(formType))

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(New VatReturnVersionOption() With {
                            .VatReturnId = reader.GetInt32Safe("Id"),
                            .AmendmentNumber = reader.GetInt32Safe("AmendmentNumber"),
                            .FilingStatus = CType(reader.GetInt32Safe("FilingStatus"), VatFilingStatus),
                            .GeneratedAt = reader.GetUtcDateTime("GeneratedAt"),
                            .FiledAt = reader.GetNullableUtcDateTime("FiledAt"),
                            .RowVersion = reader.GetUInt64Safe("RowVersion")
                        })
                    End While
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetVatReturnLinesAsync(
            vatReturnId As Integer,
            Optional limit As Integer? = 500,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReturnLine)) Implements IVatReportingStore.GetVatReturnLinesAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx IsNot Nothing Then
                Return Await ReadVatReturnLinesCoreAsync(mysqlTx.Connection, mysqlTx.Transaction, vatReturnId, limit, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadVatReturnLinesCoreAsync(conn, Nothing, vatReturnId, limit, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadVatReturnLinesCoreAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            vatReturnId As Integer,
            limit As Integer?,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of VatReturnLine))

            Dim list As New List(Of VatReturnLine)()
            Dim sql As New StringBuilder(
                "SELECT Id, VatReturnId, SourceModule, SourceTable, SourceRowId, TransactionDate, " &
                "VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, InputVat, Treatment, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt " &
                "FROM Acc_VatReturnLines WHERE VatReturnId = @rid ORDER BY TransactionDate ASC, Id ASC")
            If limit.HasValue Then
                sql.Append(" LIMIT @limit")
            End If
            sql.Append(";")

            Using cmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then cmd.Transaction = mysqlTx
                cmd.CommandText = sql.ToString()
                cmd.Parameters.AddWithValue("@rid", vatReturnId)
                If limit.HasValue Then
                    cmd.Parameters.AddWithValue("@limit", limit.Value)
                End If

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(New VatReturnLine() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .VatReturnId = reader.GetInt32Safe("VatReturnId"),
                            .SourceModule = reader.GetString("SourceModule"),
                            .SourceTable = reader.GetString("SourceTable"),
                            .SourceRowId = reader.GetInt64Safe("SourceRowId"),
                            .TransactionDate = reader.GetUtcDateTime("TransactionDate"),
                            .VatableAmount = reader.GetDecimalSafe("VatableAmount"),
                            .VatExemptAmount = reader.GetDecimalSafe("VatExemptAmount"),
                            .ZeroRatedAmount = reader.GetDecimalSafe("ZeroRatedAmount"),
                            .OutputVat = reader.GetDecimalSafe("OutputVat"),
                            .InputVat = reader.GetDecimalSafe("InputVat"),
                            .Treatment = CType(reader.GetInt32Safe("Treatment"), VatTreatment),
                            .CreatedBy = reader.GetString("CreatedBy"),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                            .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                            .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt")
                        })
                    End While
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetVatReturnMonthlySubtotalsAsync(
            vatReturnId As Integer,
            Optional tx As IAccountingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of (MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal), TotalLineCount As Integer)) Implements IVatReportingStore.GetVatReturnMonthlySubtotalsAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx IsNot Nothing Then
                Return Await ReadVatReturnMonthlySubtotalsCoreAsync(mysqlTx.Connection, mysqlTx.Transaction, vatReturnId, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadVatReturnMonthlySubtotalsCoreAsync(conn, Nothing, vatReturnId, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadVatReturnMonthlySubtotalsCoreAsync(
            conn As MySqlConnection,
            mysqlTx As MySqlTransaction,
            vatReturnId As Integer,
            ct As CancellationToken) As Task(Of (MonthlySubtotals As IReadOnlyList(Of VatReturnMonthSubtotal), TotalLineCount As Integer))

            Dim buckets(2) As VatReturnMonthSubtotal
            For i As Integer = 0 To 2
                buckets(i) = New VatReturnMonthSubtotal() With {.MonthNumber = i + 1}
            Next
            Dim totalCount As Integer = 0

            Using cntCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then cntCmd.Transaction = mysqlTx
                cntCmd.CommandText = "SELECT COUNT(*) FROM Acc_VatReturnLines WHERE VatReturnId = @rid;"
                cntCmd.Parameters.AddWithValue("@rid", vatReturnId)
                totalCount = Convert.ToInt32(Await cntCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using

            Using subCmd As MySqlCommand = conn.CreateCommand()
                If mysqlTx IsNot Nothing Then subCmd.Transaction = mysqlTx
                subCmd.CommandText =
                    "SELECT ((MONTH(TransactionDate + INTERVAL 8 HOUR) - 1) MOD 3) + 1 AS MonthNumber, " &
                    "COALESCE(SUM(VatableAmount), 0.00) AS VatableSales, " &
                    "COALESCE(SUM(VatExemptAmount), 0.00) AS VatExemptSales, " &
                    "COALESCE(SUM(ZeroRatedAmount), 0.00) AS ZeroRatedSales, " &
                    "COALESCE(SUM(OutputVat), 0.00) AS OutputVat " &
                    "FROM Acc_VatReturnLines " &
                    "WHERE VatReturnId = @rid AND SourceModule = 'POS' " &
                    "GROUP BY ((MONTH(TransactionDate + INTERVAL 8 HOUR) - 1) MOD 3) + 1;"
                subCmd.Parameters.AddWithValue("@rid", vatReturnId)

                Using reader As MySqlDataReader = Await subCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim mNo As Integer = reader.GetInt32Safe("MonthNumber")
                        If mNo >= 1 AndAlso mNo <= 3 Then
                            buckets(mNo - 1) = New VatReturnMonthSubtotal() With {
                                .MonthNumber = mNo,
                                .VatableSales = reader.GetDecimalSafe("VatableSales"),
                                .VatExemptSales = reader.GetDecimalSafe("VatExemptSales"),
                                .ZeroRatedSales = reader.GetDecimalSafe("ZeroRatedSales"),
                                .OutputVat = reader.GetDecimalSafe("OutputVat")
                            }
                        End If
                    End While
                End Using
            End Using

            Return (buckets, totalCount)
        End Function

        Public Async Function DeleteVatReturnLinesAsync(
            tx As IAccountingTransaction,
            vatReturnId As Integer,
            Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.DeleteVatReturnLinesAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText = "DELETE FROM Acc_VatReturnLines WHERE VatReturnId = @rid;"
                cmd.Parameters.AddWithValue("@rid", vatReturnId)
                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function UpdateVatReturnAsync(
            tx As IAccountingTransaction,
            record As VatReturn,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatReturnAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If record Is Nothing Then Throw New ArgumentNullException(NameOf(record))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Acc_VatReturns SET " &
                    "TotalVatableSales = @vs, TotalVatExemptSales = @es, TotalZeroRatedSales = @zs, " &
                    "TotalOutputVat = @ov, TotalVatablePurchases = @vp, TotalInputVat = @iv, VatPayable = @pay, " &
                    "FilingStatus = @status, FiledAt = @filedAt, FiledBy = @filedBy, ExternalFilingReference = @extRef, GeneratedAt = @genAt, " &
                    "IsVatRegisteredSnapshot = @isVat, ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv;"
                cmd.Parameters.AddWithValue("@vs", record.TotalVatableSales)
                cmd.Parameters.AddWithValue("@es", record.TotalVatExemptSales)
                cmd.Parameters.AddWithValue("@zs", record.TotalZeroRatedSales)
                cmd.Parameters.AddWithValue("@ov", record.TotalOutputVat)
                cmd.Parameters.AddWithValue("@vp", record.TotalVatablePurchases)
                cmd.Parameters.AddWithValue("@iv", record.TotalInputVat)
                cmd.Parameters.AddWithValue("@pay", record.VatPayable)
                cmd.Parameters.AddWithValue("@status", CInt(record.FilingStatus))
                AddNullableUtcDateTimeParam(cmd, "@filedAt", record.FiledAt)
                cmd.Parameters.AddWithValue("@filedBy", If(record.FiledBy, CObj(DBNull.Value)))
                cmd.Parameters.AddWithValue("@extRef", If(String.IsNullOrWhiteSpace(record.ExternalFilingReference), CObj(DBNull.Value), record.ExternalFilingReference.Trim()))
                AddUtcDateTimeParam(cmd, "@genAt", record.GeneratedAt)
                cmd.Parameters.AddWithValue("@isVat", If(record.IsVatRegisteredSnapshot, 1, 0))
                cmd.Parameters.AddWithValue("@modBy", If(record.ModifiedBy, CObj(DBNull.Value)))
                AddNullableUtcDateTimeParam(cmd, "@modAt", record.ModifiedAt)
                cmd.Parameters.AddWithValue("@id", record.Id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertVatReturnAsync(
            tx As IAccountingTransaction,
            record As VatReturn,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.InsertVatReturnAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If record Is Nothing Then Throw New ArgumentNullException(NameOf(record))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Acc_VatReturns " &
                    "(Year, Period, PeriodType, FormType, AmendmentNumber, TotalVatableSales, TotalVatExemptSales, TotalZeroRatedSales, " &
                    "TotalOutputVat, TotalVatablePurchases, TotalInputVat, VatPayable, FilingStatus, FiledAt, FiledBy, ExternalFilingReference, GeneratedAt, " &
                    "IsVatRegisteredSnapshot, CreatedBy, CreatedAt, RowVersion) " &
                    "VALUES (@yr, @pd, @pt, @ft, @amend, @vs, @es, @zs, @ov, @vp, @iv, @pay, @status, @filedAt, @filedBy, @extRef, @genAt, @isVat, @createdBy, @createdAt, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@yr", record.Year)
                cmd.Parameters.AddWithValue("@pd", record.Period)
                cmd.Parameters.AddWithValue("@pt", CInt(record.PeriodType))
                cmd.Parameters.AddWithValue("@ft", CInt(record.FormType))
                cmd.Parameters.AddWithValue("@amend", record.AmendmentNumber)
                cmd.Parameters.AddWithValue("@vs", record.TotalVatableSales)
                cmd.Parameters.AddWithValue("@es", record.TotalVatExemptSales)
                cmd.Parameters.AddWithValue("@zs", record.TotalZeroRatedSales)
                cmd.Parameters.AddWithValue("@ov", record.TotalOutputVat)
                cmd.Parameters.AddWithValue("@vp", record.TotalVatablePurchases)
                cmd.Parameters.AddWithValue("@iv", record.TotalInputVat)
                cmd.Parameters.AddWithValue("@pay", record.VatPayable)
                cmd.Parameters.AddWithValue("@status", CInt(record.FilingStatus))
                AddNullableUtcDateTimeParam(cmd, "@filedAt", record.FiledAt)
                cmd.Parameters.AddWithValue("@filedBy", If(record.FiledBy, CObj(DBNull.Value)))
                cmd.Parameters.AddWithValue("@extRef", If(String.IsNullOrWhiteSpace(record.ExternalFilingReference), CObj(DBNull.Value), record.ExternalFilingReference.Trim()))
                AddUtcDateTimeParam(cmd, "@genAt", record.GeneratedAt)
                cmd.Parameters.AddWithValue("@isVat", If(record.IsVatRegisteredSnapshot, 1, 0))
                cmd.Parameters.AddWithValue("@createdBy", record.CreatedBy)
                AddUtcDateTimeParam(cmd, "@createdAt", record.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using
        End Function

        Public Async Function InsertVatReturnLinesAsync(
            tx As IAccountingTransaction,
            lines As IReadOnlyList(Of VatReturnLine),
            Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertVatReturnLinesAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If lines Is Nothing OrElse lines.Count = 0 Then Return

            Dim offset As Integer = 0
            While offset < lines.Count
                Dim count As Integer = Math.Min(LineBatchSize, lines.Count - offset)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    Dim sql As New StringBuilder(
                        "INSERT INTO Acc_VatReturnLines " &
                        "(VatReturnId, SourceModule, SourceTable, SourceRowId, TransactionDate, " &
                        "VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, InputVat, Treatment, CreatedBy, CreatedAt) VALUES ")

                    For i As Integer = 0 To count - 1
                        Dim ln As VatReturnLine = lines(offset + i)
                        If i > 0 Then sql.Append(",")
                        sql.Append($"(@rid{i},@sm{i},@st{i},@sr{i},@td{i},@va{i},@ea{i},@za{i},@ov{i},@iv{i},@tr{i},@cb{i},@ca{i})")
                        cmd.Parameters.AddWithValue($"@rid{i}", ln.VatReturnId)
                        cmd.Parameters.AddWithValue($"@sm{i}", ln.SourceModule)
                        cmd.Parameters.AddWithValue($"@st{i}", ln.SourceTable)
                        cmd.Parameters.AddWithValue($"@sr{i}", ln.SourceRowId)
                        AddUtcDateTimeParam(cmd, $"@td{i}", ln.TransactionDate)
                        cmd.Parameters.AddWithValue($"@va{i}", ln.VatableAmount)
                        cmd.Parameters.AddWithValue($"@ea{i}", ln.VatExemptAmount)
                        cmd.Parameters.AddWithValue($"@za{i}", ln.ZeroRatedAmount)
                        cmd.Parameters.AddWithValue($"@ov{i}", ln.OutputVat)
                        cmd.Parameters.AddWithValue($"@iv{i}", ln.InputVat)
                        cmd.Parameters.AddWithValue($"@tr{i}", CInt(ln.Treatment))
                        cmd.Parameters.AddWithValue($"@cb{i}", ln.CreatedBy)
                        AddUtcDateTimeParam(cmd, $"@ca{i}", ln.CreatedAt)
                    Next
                    sql.Append(";")
                    cmd.CommandText = sql.ToString()
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using

                offset += count
            End While
        End Function

        Public Async Function GetVatReliefSalesAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional limit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefSalesAsync

            Dim rows As New List(Of VatReliefRowDto)()
            Dim sql As New StringBuilder(
                "SELECT DATE(rr.RecordDate + INTERVAL 8 HOUR) AS ManilaDate, " &
                "COALESCE(r.ReceiptNumber, st.TransactionNumber) AS ReferenceNumber, " &
                "COALESCE(st.CustomerName, 'Walk-in') AS PartyName, " &
                "SUM(rr.VatableAmount) AS VatableAmount, " &
                "SUM(rr.VatExemptAmount) AS VatExemptAmount, " &
                "SUM(rr.ZeroRatedAmount) AS ZeroRatedAmount, " &
                "SUM(rr.OutputVat) AS VatAmount, " &
                "rr.VatTreatment AS Treatment " &
                "FROM Acc_RevenueRecords rr " &
                "INNER JOIN Pos_SalesTransactions st ON st.Id = rr.SourceTransactionId " &
                "LEFT JOIN Pos_OfficialReceipts r ON r.TransactionId = st.Id " &
                "WHERE rr.RecordDate >= @startUtc AND rr.RecordDate < @endUtc " &
                "GROUP BY rr.SourceTransactionId, DATE(rr.RecordDate + INTERVAL 8 HOUR), rr.VatTreatment, " &
                "COALESCE(r.ReceiptNumber, st.TransactionNumber), COALESCE(st.CustomerName, 'Walk-in') " &
                "HAVING SUM(rr.NetAmount) <> 0 OR SUM(rr.OutputVat) <> 0 " &
                "ORDER BY ManilaDate DESC, rr.SourceTransactionId DESC")
            If limit.HasValue Then
                sql.Append(" LIMIT @limit")
            End If
            sql.Append(";")

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql.ToString()
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    If limit.HasValue Then cmd.Parameters.AddWithValue("@limit", limit.Value)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New VatReliefRowDto() With {
                                .TransactionDateManila = Convert.ToDateTime(reader("ManilaDate"), CultureInfo.InvariantCulture).Date,
                                .ReferenceNumber = reader.GetString("ReferenceNumber"),
                                .PartyName = reader.GetString("PartyName"),
                                .VatableAmount = reader.GetDecimalSafe("VatableAmount"),
                                .VatExemptAmount = reader.GetDecimalSafe("VatExemptAmount"),
                                .ZeroRatedAmount = reader.GetDecimalSafe("ZeroRatedAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .Treatment = CType(reader.GetInt32Safe("Treatment"), VatTreatment)
                            })
                        End While
                    End Using
                End Using
            End Using

            Return rows
        End Function

        Public Async Function GetVatReliefPurchasesAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional limit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefRowDto)) Implements IVatReportingStore.GetVatReliefPurchasesAsync

            Dim rows As New List(Of VatReliefRowDto)()
            Dim sql As New StringBuilder(
                "SELECT p.ManilaDate, p.ReferenceNumber, p.PartyName, p.VatableAmount, p.VatExemptAmount, p.ZeroRatedAmount, p.VatAmount, p.Treatment " &
                "FROM (" &
                "    SELECT gr.ReceivedDate AS SortDateUtc, 1 AS SourceKind, gr.Id AS SourceId, " &
                "           DATE(gr.ReceivedDate + INTERVAL 8 HOUR) AS ManilaDate, " &
                "           gr.ReceiptNumber AS ReferenceNumber, " &
                "           v.Name AS PartyName, " &
                "           CASE WHEN grl.VatClassification = 0 THEN COALESCE(SUM(grl.VatableSales), 0.0000) ELSE 0.0000 END AS VatableAmount, " &
                "           CASE WHEN grl.VatClassification = 1 THEN COALESCE(SUM(grl.QuantityReceived * grl.UnitCost), 0.0000) ELSE 0.0000 END AS VatExemptAmount, " &
                "           CASE WHEN grl.VatClassification = 2 THEN COALESCE(SUM(grl.QuantityReceived * grl.UnitCost), 0.0000) ELSE 0.0000 END AS ZeroRatedAmount, " &
                "           CASE WHEN grl.VatClassification = 0 THEN COALESCE(SUM(grl.VatAmount), 0.0000) ELSE 0.0000 END AS VatAmount, " &
                "           grl.VatClassification AS Treatment " &
                "    FROM Pur_GoodsReceipts gr " &
                "    INNER JOIN Pur_GoodsReceiptLines grl ON grl.GoodsReceiptId = gr.Id " &
                "    INNER JOIN Pur_PurchaseOrders po ON po.Id = gr.PurchaseOrderId " &
                "    INNER JOIN Pur_Vendors v ON v.Id = po.VendorId " &
                "    WHERE gr.ReceivedDate >= @startUtc AND gr.ReceivedDate < @endUtc AND grl.QuantityReceived > 0 " &
                "    GROUP BY gr.Id, gr.ReceiptNumber, DATE(gr.ReceivedDate + INTERVAL 8 HOUR), v.Name, grl.VatClassification " &
                "    HAVING SUM(grl.QuantityReceived * grl.UnitCost) <> 0 OR SUM(grl.VatAmount) <> 0 " &
                "    UNION ALL " &
                "    SELECT vr.ReturnDate AS SortDateUtc, 2 AS SourceKind, vr.Id AS SourceId, " &
                "           DATE(vr.ReturnDate + INTERVAL 8 HOUR) AS ManilaDate, " &
                "           vr.ReturnNumber AS ReferenceNumber, " &
                "           v.Name AS PartyName, " &
                "           CASE WHEN vrl.VatClassification = 0 THEN -COALESCE(SUM(vrl.VatableSalesReversal), 0.0000) ELSE 0.0000 END AS VatableAmount, " &
                "           CASE WHEN vrl.VatClassification = 1 THEN -COALESCE(SUM(vrl.GrossLineTotal), 0.0000) ELSE 0.0000 END AS VatExemptAmount, " &
                "           CASE WHEN vrl.VatClassification = 2 THEN -COALESCE(SUM(vrl.GrossLineTotal), 0.0000) ELSE 0.0000 END AS ZeroRatedAmount, " &
                "           CASE WHEN vrl.VatClassification = 0 THEN -COALESCE(SUM(vrl.VatAmountReversal), 0.0000) ELSE 0.0000 END AS VatAmount, " &
                "           vrl.VatClassification AS Treatment " &
                "    FROM Pur_VendorReturns vr " &
                "    INNER JOIN Pur_VendorReturnLines vrl ON vrl.VendorReturnId = vr.Id " &
                "    INNER JOIN Pur_Vendors v ON v.Id = vr.VendorId " &
                "    WHERE vr.ReturnDate >= @startUtc AND vr.ReturnDate < @endUtc AND vrl.QuantityReturned > 0 " &
                "    GROUP BY vr.Id, vr.ReturnNumber, DATE(vr.ReturnDate + INTERVAL 8 HOUR), v.Name, vrl.VatClassification " &
                "    HAVING SUM(vrl.GrossLineTotal) <> 0 OR SUM(vrl.VatAmountReversal) <> 0" &
                ") AS p " &
                "ORDER BY p.SortDateUtc DESC, p.SourceKind ASC, p.SourceId DESC, p.Treatment ASC")
            If limit.HasValue Then
                sql.Append(" LIMIT @limit")
            End If
            sql.Append(";")

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql.ToString()
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    If limit.HasValue Then cmd.Parameters.AddWithValue("@limit", limit.Value)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New VatReliefRowDto() With {
                                .TransactionDateManila = Convert.ToDateTime(reader("ManilaDate"), CultureInfo.InvariantCulture).Date,
                                .ReferenceNumber = reader.GetString("ReferenceNumber"),
                                .PartyName = reader.GetString("PartyName"),
                                .VatableAmount = reader.GetDecimalSafe("VatableAmount"),
                                .VatExemptAmount = reader.GetDecimalSafe("VatExemptAmount"),
                                .ZeroRatedAmount = reader.GetDecimalSafe("ZeroRatedAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .Treatment = CType(reader.GetInt32Safe("Treatment"), VatTreatment)
                            })
                        End While
                    End Using
                End Using
            End Using

            Return rows
        End Function

        Public Async Function GetVatReliefPeriodTotalsAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            reliefType As VatReliefType,
            Optional ct As CancellationToken = Nothing) As Task(Of VatReliefPeriodTotals) Implements IVatReportingStore.GetVatReliefPeriodTotalsAsync

            Dim innerSql As String
            If reliefType = VatReliefType.SalesSls Then
                innerSql =
                    "SELECT SUM(rr.VatableAmount) AS VatableAmount, SUM(rr.VatExemptAmount) AS VatExemptAmount, " &
                    "SUM(rr.ZeroRatedAmount) AS ZeroRatedAmount, SUM(rr.OutputVat) AS VatAmount " &
                    "FROM Acc_RevenueRecords rr " &
                    "INNER JOIN Pos_SalesTransactions st ON st.Id = rr.SourceTransactionId " &
                    "LEFT JOIN Pos_OfficialReceipts r ON r.TransactionId = st.Id " &
                    "WHERE rr.RecordDate >= @startUtc AND rr.RecordDate < @endUtc " &
                    "GROUP BY rr.SourceTransactionId, DATE(rr.RecordDate + INTERVAL 8 HOUR), rr.VatTreatment, " &
                    "COALESCE(r.ReceiptNumber, st.TransactionNumber), COALESCE(st.CustomerName, 'Walk-in') " &
                    "HAVING SUM(rr.NetAmount) <> 0 OR SUM(rr.OutputVat) <> 0"
            Else
                innerSql =
                    "SELECT " &
                    "CASE WHEN grl.VatClassification = 0 THEN COALESCE(SUM(grl.VatableSales), 0.0000) ELSE 0.0000 END AS VatableAmount, " &
                    "CASE WHEN grl.VatClassification = 1 THEN COALESCE(SUM(grl.QuantityReceived * grl.UnitCost), 0.0000) ELSE 0.0000 END AS VatExemptAmount, " &
                    "CASE WHEN grl.VatClassification = 2 THEN COALESCE(SUM(grl.QuantityReceived * grl.UnitCost), 0.0000) ELSE 0.0000 END AS ZeroRatedAmount, " &
                    "CASE WHEN grl.VatClassification = 0 THEN COALESCE(SUM(grl.VatAmount), 0.0000) ELSE 0.0000 END AS VatAmount " &
                    "FROM Pur_GoodsReceipts gr " &
                    "INNER JOIN Pur_GoodsReceiptLines grl ON grl.GoodsReceiptId = gr.Id " &
                    "INNER JOIN Pur_PurchaseOrders po ON po.Id = gr.PurchaseOrderId " &
                    "INNER JOIN Pur_Vendors v ON v.Id = po.VendorId " &
                    "WHERE gr.ReceivedDate >= @startUtc AND gr.ReceivedDate < @endUtc AND grl.QuantityReceived > 0 " &
                    "GROUP BY gr.Id, gr.ReceiptNumber, DATE(gr.ReceivedDate + INTERVAL 8 HOUR), v.Name, grl.VatClassification " &
                    "HAVING SUM(grl.QuantityReceived * grl.UnitCost) <> 0 OR SUM(grl.VatAmount) <> 0 " &
                    "UNION ALL " &
                    "SELECT " &
                    "CASE WHEN vrl.VatClassification = 0 THEN -COALESCE(SUM(vrl.VatableSalesReversal), 0.0000) ELSE 0.0000 END AS VatableAmount, " &
                    "CASE WHEN vrl.VatClassification = 1 THEN -COALESCE(SUM(vrl.GrossLineTotal), 0.0000) ELSE 0.0000 END AS VatExemptAmount, " &
                    "CASE WHEN vrl.VatClassification = 2 THEN -COALESCE(SUM(vrl.GrossLineTotal), 0.0000) ELSE 0.0000 END AS ZeroRatedAmount, " &
                    "CASE WHEN vrl.VatClassification = 0 THEN -COALESCE(SUM(vrl.VatAmountReversal), 0.0000) ELSE 0.0000 END AS VatAmount " &
                    "FROM Pur_VendorReturns vr " &
                    "INNER JOIN Pur_VendorReturnLines vrl ON vrl.VendorReturnId = vr.Id " &
                    "INNER JOIN Pur_Vendors v ON v.Id = vr.VendorId " &
                    "WHERE vr.ReturnDate >= @startUtc AND vr.ReturnDate < @endUtc AND vrl.QuantityReturned > 0 " &
                    "GROUP BY vr.Id, vr.ReturnNumber, DATE(vr.ReturnDate + INTERVAL 8 HOUR), v.Name, vrl.VatClassification " &
                    "HAVING SUM(vrl.GrossLineTotal) <> 0 OR SUM(vrl.VatAmountReversal) <> 0"
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COUNT(*) AS TotalRecordCount, " &
                        "COALESCE(SUM(t.VatableAmount), 0.0000) AS TotalVatableAmount, " &
                        "COALESCE(SUM(t.VatExemptAmount), 0.0000) AS TotalVatExemptAmount, " &
                        "COALESCE(SUM(t.ZeroRatedAmount), 0.0000) AS TotalZeroRatedAmount, " &
                        "COALESCE(SUM(t.VatAmount), 0.0000) AS TotalVatAmount " &
                        $"FROM ({innerSql}) AS t;"
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return New VatReliefPeriodTotals() With {
                                .TotalRecordCount = CInt(reader.GetInt64Safe("TotalRecordCount")),
                                .TotalVatableAmount = reader.GetDecimalSafe("TotalVatableAmount"),
                                .TotalVatExemptAmount = reader.GetDecimalSafe("TotalVatExemptAmount"),
                                .TotalZeroRatedAmount = reader.GetDecimalSafe("TotalZeroRatedAmount"),
                                .TotalVatAmount = reader.GetDecimalSafe("TotalVatAmount")
                            }
                        End If
                    End Using
                End Using
            End Using

            Return New VatReliefPeriodTotals()
        End Function

        Public Async Function GetVatReliefMonthlyTrendAsync(
            trailing12StartUtc As DateTime,
            endUtcExclusive As DateTime,
            reliefType As VatReliefType,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VatReliefTrendRowDto)) Implements IVatReportingStore.GetVatReliefMonthlyTrendAsync

            Dim startManila As DateTime = AccountingDateNormalization.ToManilaDateTime(trailing12StartUtc)
            Dim anchor As New Date(startManila.Year, startManila.Month, 1)
            Dim map As New Dictionary(Of (Integer, Integer), (Vatable As Decimal, Vat As Decimal, Count As Integer))()

            Dim innerSql As String
            If reliefType = VatReliefType.SalesSls Then
                innerSql =
                    "SELECT YEAR(rr.RecordDate + INTERVAL 8 HOUR) AS ManilaYear, " &
                    "MONTH(rr.RecordDate + INTERVAL 8 HOUR) AS ManilaMonth, " &
                    "SUM(rr.VatableAmount) AS VatableAmount, " &
                    "SUM(rr.OutputVat) AS VatAmount " &
                    "FROM Acc_RevenueRecords rr " &
                    "INNER JOIN Pos_SalesTransactions st ON st.Id = rr.SourceTransactionId " &
                    "WHERE rr.RecordDate >= @startUtc AND rr.RecordDate < @endUtc " &
                    "GROUP BY rr.SourceTransactionId, DATE(rr.RecordDate + INTERVAL 8 HOUR), rr.VatTreatment, " &
                    "YEAR(rr.RecordDate + INTERVAL 8 HOUR), MONTH(rr.RecordDate + INTERVAL 8 HOUR) " &
                    "HAVING SUM(rr.NetAmount) <> 0 OR SUM(rr.OutputVat) <> 0"
            Else
                innerSql =
                    "SELECT YEAR(gr.ReceivedDate + INTERVAL 8 HOUR) AS ManilaYear, " &
                    "MONTH(gr.ReceivedDate + INTERVAL 8 HOUR) AS ManilaMonth, " &
                    "CASE WHEN grl.VatClassification = 0 THEN COALESCE(SUM(grl.VatableSales), 0.0000) ELSE 0.0000 END AS VatableAmount, " &
                    "CASE WHEN grl.VatClassification = 0 THEN COALESCE(SUM(grl.VatAmount), 0.0000) ELSE 0.0000 END AS VatAmount " &
                    "FROM Pur_GoodsReceipts gr " &
                    "INNER JOIN Pur_GoodsReceiptLines grl ON grl.GoodsReceiptId = gr.Id " &
                    "WHERE gr.ReceivedDate >= @startUtc AND gr.ReceivedDate < @endUtc AND grl.QuantityReceived > 0 " &
                    "GROUP BY gr.Id, DATE(gr.ReceivedDate + INTERVAL 8 HOUR), grl.VatClassification, " &
                    "YEAR(gr.ReceivedDate + INTERVAL 8 HOUR), MONTH(gr.ReceivedDate + INTERVAL 8 HOUR) " &
                    "HAVING SUM(grl.QuantityReceived * grl.UnitCost) <> 0 OR SUM(grl.VatAmount) <> 0 " &
                    "UNION ALL " &
                    "SELECT YEAR(vr.ReturnDate + INTERVAL 8 HOUR) AS ManilaYear, " &
                    "MONTH(vr.ReturnDate + INTERVAL 8 HOUR) AS ManilaMonth, " &
                    "CASE WHEN vrl.VatClassification = 0 THEN -COALESCE(SUM(vrl.VatableSalesReversal), 0.0000) ELSE 0.0000 END AS VatableAmount, " &
                    "CASE WHEN vrl.VatClassification = 0 THEN -COALESCE(SUM(vrl.VatAmountReversal), 0.0000) ELSE 0.0000 END AS VatAmount " &
                    "FROM Pur_VendorReturns vr " &
                    "INNER JOIN Pur_VendorReturnLines vrl ON vrl.VendorReturnId = vr.Id " &
                    "WHERE vr.ReturnDate >= @startUtc AND vr.ReturnDate < @endUtc AND vrl.QuantityReturned > 0 " &
                    "GROUP BY vr.Id, DATE(vr.ReturnDate + INTERVAL 8 HOUR), vrl.VatClassification, " &
                    "YEAR(vr.ReturnDate + INTERVAL 8 HOUR), MONTH(vr.ReturnDate + INTERVAL 8 HOUR) " &
                    "HAVING SUM(vrl.GrossLineTotal) <> 0 OR SUM(vrl.VatAmountReversal) <> 0"
            End If

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT t.ManilaYear, t.ManilaMonth, " &
                        "COALESCE(SUM(t.VatableAmount), 0.0000) AS TotalVatable, " &
                        "COALESCE(SUM(t.VatAmount), 0.0000) AS TotalVat, " &
                        "COUNT(*) AS RecordCount " &
                        $"FROM ({innerSql}) AS t " &
                        "GROUP BY t.ManilaYear, t.ManilaMonth;"
                    AddUtcDateTimeParam(cmd, "@startUtc", trailing12StartUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim yr As Integer = reader.GetInt32Safe("ManilaYear")
                            Dim mo As Integer = reader.GetInt32Safe("ManilaMonth")
                            map((yr, mo)) = (
                                reader.GetDecimalSafe("TotalVatable"),
                                reader.GetDecimalSafe("TotalVat"),
                                CInt(reader.GetInt64Safe("RecordCount")))
                        End While
                    End Using
                End Using
            End Using

            Dim result As New List(Of VatReliefTrendRowDto)(12)
            For i As Integer = 0 To 11
                Dim cur As Date = anchor.AddMonths(i)
                Dim vals As (Vatable As Decimal, Vat As Decimal, Count As Integer) = Nothing
                map.TryGetValue((cur.Year, cur.Month), vals)
                result.Add(New VatReliefTrendRowDto() With {
                    .Year = cur.Year,
                    .Month = cur.Month,
                    .PeriodLabel = cur.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    .TotalVatableAmount = vals.Vatable,
                    .TotalVatAmount = vals.Vat,
                    .RecordCount = vals.Count
                })
            Next

            Return result
        End Function

        Private Shared Function MapVatConfiguration(reader As MySqlDataReader) As VatConfigurationSnapshot
            Return New VatConfigurationSnapshot() With {
                .Id = reader.GetInt32Safe("Id"),
                .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                .VatRate = reader.GetDecimalSafe("VatRate"),
                .NonVatPercentageTaxRate = reader.GetDecimalSafe("NonVatPercentageTaxRate"),
                .EffectiveFrom = reader.GetUtcDateTime("EffectiveFrom"),
                .BusinessTIN = reader.GetNullableString("BusinessTIN"),
                .BusinessName = reader.GetNullableString("BusinessName"),
                .BusinessAddress = reader.GetNullableString("BusinessAddress"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function MapVatSourceSale(reader As MySqlDataReader) As VatSourceSaleLine
            Return New VatSourceSaleLine() With {
                .SourceRowId = reader.GetInt64Safe("Id"),
                .TransactionDate = reader.GetUtcDateTime("RecordDate"),
                .Treatment = CType(reader.GetInt32Safe("VatTreatment"), VatTreatment),
                .VatableAmount = reader.GetDecimalSafe("VatableAmount"),
                .VatExemptAmount = reader.GetDecimalSafe("VatExemptAmount"),
                .ZeroRatedAmount = reader.GetDecimalSafe("ZeroRatedAmount"),
                .OutputVat = reader.GetDecimalSafe("OutputVat"),
                .NetAmount = reader.GetDecimalSafe("NetAmount")
            }
        End Function

        Private Shared Function MapVatSourcePurchase(reader As MySqlDataReader) As VatSourcePurchaseLine
            Return New VatSourcePurchaseLine() With {
                .SourceTable = reader.GetString("SourceTable"),
                .SourceRowId = reader.GetInt64Safe("Id"),
                .TransactionDate = reader.GetUtcDateTime("ReceivedDate"),
                .VatClassification = CType(reader.GetInt32Safe("VatClassification"), VatTreatment),
                .QuantityReceived = reader.GetInt32Safe("QuantityReceived"),
                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                .VatableSales = reader.GetDecimalSafe("VatableSales"),
                .VatAmount = reader.GetDecimalSafe("VatAmount")
            }
        End Function

        Private Shared Function MapVatReturn(reader As MySqlDataReader) As VatReturn
            Return New VatReturn() With {
                .Id = reader.GetInt32Safe("Id"),
                .Year = reader.GetInt32Safe("Year"),
                .Period = reader.GetInt32Safe("Period"),
                .PeriodType = CType(reader.GetInt32Safe("PeriodType"), VatReturnPeriodType),
                .FormType = CType(reader.GetInt32Safe("FormType"), BirFormType),
                .AmendmentNumber = reader.GetInt32Safe("AmendmentNumber"),
                .TotalVatableSales = reader.GetDecimalSafe("TotalVatableSales"),
                .TotalVatExemptSales = reader.GetDecimalSafe("TotalVatExemptSales"),
                .TotalZeroRatedSales = reader.GetDecimalSafe("TotalZeroRatedSales"),
                .TotalOutputVat = reader.GetDecimalSafe("TotalOutputVat"),
                .TotalVatablePurchases = reader.GetDecimalSafe("TotalVatablePurchases"),
                .TotalInputVat = reader.GetDecimalSafe("TotalInputVat"),
                .VatPayable = reader.GetDecimalSafe("VatPayable"),
                .FilingStatus = CType(reader.GetInt32Safe("FilingStatus"), VatFilingStatus),
                .FiledAt = reader.GetNullableUtcDateTime("FiledAt"),
                .FiledBy = reader.GetNullableString("FiledBy"),
                .ExternalFilingReference = reader.GetNullableString("ExternalFilingReference"),
                .GeneratedAt = reader.GetUtcDateTime("GeneratedAt"),
                .IsVatRegisteredSnapshot = reader.GetBooleanSafe("IsVatRegisteredSnapshot"),
                .CreatedBy = reader.GetString("CreatedBy"),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Public Async Function UpdateVatConfigurationAsync(
            tx As IAccountingTransaction,
            isVatRegistered As Boolean,
            vatRate As Decimal,
            nonVatPercentageTaxRate As Decimal,
            effectiveFromUtc As DateTime,
            businessTin As String,
            businessName As String,
            businessAddress As String,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVatReportingStore.UpdateVatConfigurationAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_VatConfiguration " &
                    "SET IsVatRegistered = @isVat, VatRate = @vatRate, NonVatPercentageTaxRate = @pctRate, " &
                    "EffectiveFrom = @effFrom, BusinessTIN = @tin, BusinessName = @bName, BusinessAddress = @bAddr, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = 1 AND RowVersion = @expectedRv;"
                cmd.Parameters.AddWithValue("@isVat", If(isVatRegistered, 1, 0))
                cmd.Parameters.AddWithValue("@vatRate", vatRate)
                cmd.Parameters.AddWithValue("@pctRate", nonVatPercentageTaxRate)
                AddUtcDateTimeParam(cmd, "@effFrom", effectiveFromUtc)
                cmd.Parameters.AddWithValue("@tin", If(String.IsNullOrWhiteSpace(businessTin), DBNull.Value, CObj(businessTin.Trim())))
                cmd.Parameters.AddWithValue("@bName", businessName.Trim())
                cmd.Parameters.AddWithValue("@bAddr", businessAddress.Trim())
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                AddUtcDateTimeParam(cmd, "@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@expectedRv", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertActivityLogAsync(
            tx As IAccountingTransaction,
            entry As ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements IVatReportingStore.InsertActivityLogAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            Await ActivityLogWriter.InsertInTransactionAsync(mysqlTx.Connection, mysqlTx.Transaction, entry, ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
