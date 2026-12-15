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

Namespace Repositories
    Public NotInheritable Class LedgerAndPeriodStore
        Implements ILedgerAndPeriodStore

        Private ReadOnly _factory As DbConnectionFactory

        Public Sub New(factory As DbConnectionFactory)
            If factory Is Nothing Then Throw New ArgumentNullException(NameOf(factory))
            _factory = factory
        End Sub

        Public Async Function GetOperationalSnapshotAsync(
            todayStartUtc As DateTime,
            todayEndUtcExclusive As DateTime,
            monthStartUtc As DateTime,
            monthEndUtcExclusive As DateTime,
            thirtyDaysAgoUtc As DateTime,
            yearStartUtc As DateTime,
            priorMonthStartUtc As DateTime,
            approachingApDueEndUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of OperationalSnapshot) Implements ILedgerAndPeriodStore.GetOperationalSnapshotAsync

            Dim snap As New OperationalSnapshot() With {
                .AsOfUtc = ManilaBusinessClock.UtcNow(),
                .CurrentPeriodIsClosed = True,
                .LatestVatReturnSummary = "No BIR returns generated yet"
            }

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                ' 1. Purchasing AP & Open POs
                Using apCmd As MySqlCommand = conn.CreateCommand()
                    apCmd.CommandText =
                        "SELECT " &
                        "COALESCE(SUM(CASE WHEN IsPaid = 0 THEN Balance ELSE 0.0000 END), 0.0000) AS UnpaidApBalance, " &
                        "COUNT(CASE WHEN IsPaid = 0 AND DueDate < @todayStartUtc THEN 1 END) AS OverdueApCount, " &
                        "COUNT(CASE WHEN IsPaid = 0 AND DueDate >= @todayStartUtc AND DueDate < @approachingApDueEndUtc THEN 1 END) AS ApproachingApDueCount " &
                        "FROM Pur_AccountsPayable;"
                    AddUtcDateTimeParam(apCmd, "@todayStartUtc", todayStartUtc)
                    AddUtcDateTimeParam(apCmd, "@approachingApDueEndUtc", approachingApDueEndUtc)
                    Using reader As MySqlDataReader = Await apCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            snap.UnpaidApBalance = reader.GetDecimalSafe("UnpaidApBalance")
                            snap.OverdueApCount = CInt(reader.GetInt64Safe("OverdueApCount"))
                            snap.ApproachingApDueCount = CInt(reader.GetInt64Safe("ApproachingApDueCount"))
                        End If
                    End Using
                End Using

                Using poCmd As MySqlCommand = conn.CreateCommand()
                    poCmd.CommandText = "SELECT COUNT(*) AS OpenPoCount FROM Pur_PurchaseOrders WHERE IsDeleted = 0 AND Status IN (2, 3, 4);"
                    snap.OpenPoCount = Convert.ToInt32(Await poCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using

                ' 2. Inventory Views
                Using invValCmd As MySqlCommand = conn.CreateCommand()
                    invValCmd.CommandText = "SELECT COALESCE(SUM(TotalValue), 0.0000) FROM v_InventoryValuation;"
                    snap.TotalInventoryValuation = Convert.ToDecimal(Await invValCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using

                Using skuCmd As MySqlCommand = conn.CreateCommand()
                    skuCmd.CommandText = "SELECT COUNT(*) FROM v_CurrentStock;"
                    snap.ActiveSkuCount = Convert.ToInt32(Await skuCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using

                Using lowCmd As MySqlCommand = conn.CreateCommand()
                    lowCmd.CommandText =
                        "SELECT COUNT(*) " &
                        "FROM v_CurrentStock cs " &
                        "LEFT JOIN Inv_StockAlertConfigs sac ON sac.ProductId = cs.ProductId " &
                        "WHERE COALESCE(sac.IsAlertEnabled, 1) = 1 " &
                        "AND cs.CurrentQuantity <= COALESCE(sac.MinimumThreshold, cs.MinimumThreshold);"
                    snap.LowStockAlertCount = Convert.ToInt32(Await lowCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using

                ' 3. Sales Revenue (Today, Month, Prior Month, YTD) & Credit Sales
                Using revCmd As MySqlCommand = conn.CreateCommand()
                    revCmd.CommandText =
                        "SELECT " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 AND RecordDate >= @todayStartUtc AND RecordDate < @todayEndUtc THEN GrossAmount ELSE 0.0000 END), 0.0000) AS TodayGross, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 AND RecordDate >= @monthStartUtc AND RecordDate < @monthEndUtc THEN GrossAmount ELSE 0.0000 END), 0.0000) AS MonthGross, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 AND RecordDate >= @priorMonthStartUtc AND RecordDate < @monthStartUtc THEN GrossAmount ELSE 0.0000 END), 0.0000) AS PriorMonthGross, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 AND RecordDate >= @yearStartUtc AND RecordDate < @monthEndUtc THEN GrossAmount ELSE 0.0000 END), 0.0000) AS YtdGross " &
                        "FROM Acc_RevenueRecords " &
                        "WHERE RecordDate >= LEAST(@priorMonthStartUtc, @yearStartUtc) AND RecordDate < GREATEST(@todayEndUtc, @monthEndUtc);"
                    AddUtcDateTimeParam(revCmd, "@todayStartUtc", todayStartUtc)
                    AddUtcDateTimeParam(revCmd, "@todayEndUtc", todayEndUtcExclusive)
                    AddUtcDateTimeParam(revCmd, "@monthStartUtc", monthStartUtc)
                    AddUtcDateTimeParam(revCmd, "@monthEndUtc", monthEndUtcExclusive)
                    AddUtcDateTimeParam(revCmd, "@priorMonthStartUtc", priorMonthStartUtc)
                    AddUtcDateTimeParam(revCmd, "@yearStartUtc", yearStartUtc)
                    Using reader As MySqlDataReader = Await revCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            snap.TodayGrossSales = reader.GetDecimalSafe("TodayGross")
                            snap.MonthGrossSales = reader.GetDecimalSafe("MonthGross")
                            snap.PriorMonthGrossSales = reader.GetDecimalSafe("PriorMonthGross")
                            snap.YtdGrossSales = reader.GetDecimalSafe("YtdGross")
                        End If
                    End Using
                End Using

                Using credSalesCmd As MySqlCommand = conn.CreateCommand()
                    credSalesCmd.CommandText =
                        "SELECT COALESCE(SUM(TotalAmount), 0.0000) " &
                        "FROM Pos_SalesTransactions " &
                        "WHERE IsVoided = 0 AND PaymentMethod = 4 AND TransactionDate >= @monthStartUtc AND TransactionDate < @monthEndUtc;"
                    AddUtcDateTimeParam(credSalesCmd, "@monthStartUtc", monthStartUtc)
                    AddUtcDateTimeParam(credSalesCmd, "@monthEndUtc", monthEndUtcExclusive)
                    snap.MonthCreditSales = Convert.ToDecimal(Await credSalesCmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using

                ' 4. Credit Accounts (Utang AR)
                Using arCmd As MySqlCommand = conn.CreateCommand()
                    arCmd.CommandText =
                        "SELECT " &
                        "COALESCE(SUM(CurrentBalance), 0.0000) AS TotalAr, " &
                        "COUNT(CASE WHEN CurrentBalance > 0 AND (LastTransactionDate IS NULL OR LastTransactionDate < @thirtyDaysAgoUtc) THEN 1 END) AS OverdueArCount " &
                        "FROM Pos_CreditAccounts " &
                        "WHERE IsDeleted = 0;"
                    AddUtcDateTimeParam(arCmd, "@thirtyDaysAgoUtc", thirtyDaysAgoUtc)
                    Using reader As MySqlDataReader = Await arCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            snap.TotalArBalance = reader.GetDecimalSafe("TotalAr")
                            snap.OverdueArCount = CInt(reader.GetInt64Safe("OverdueArCount"))
                        End If
                    End Using
                End Using

                ' 5. Current Period Status (fail-closed True if missing)
                Using fpCmd As MySqlCommand = conn.CreateCommand()
                    fpCmd.CommandText =
                        "SELECT IsClosed FROM Acc_FinancialPeriods " &
                        "WHERE PeriodType = 'Monthly' AND StartDate <= @monthStartUtc AND EndDate >= @monthEndUtc " &
                        "LIMIT 1;"
                    AddUtcDateTimeParam(fpCmd, "@monthStartUtc", monthStartUtc)
                    AddUtcDateTimeParam(fpCmd, "@monthEndUtc", monthEndUtcExclusive)
                    Dim rawClosed As Object = Await fpCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                    If rawClosed IsNot Nothing AndAlso rawClosed IsNot DBNull.Value Then
                        snap.CurrentPeriodIsClosed = Convert.ToInt32(rawClosed, CultureInfo.InvariantCulture) <> 0
                    End If
                End Using

                ' 6. Latest BIR Return Summary
                Using vatCmd As MySqlCommand = conn.CreateCommand()
                    vatCmd.CommandText =
                        "SELECT Year, Period, PeriodType, FormType, AmendmentNumber, VatPayable, FilingStatus " &
                        "FROM Acc_VatReturns " &
                        "ORDER BY GeneratedAt DESC, Id DESC " &
                        "LIMIT 1;"
                    Using reader As MySqlDataReader = Await vatCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Dim yr As Integer = reader.GetInt32Safe("Year")
                            Dim pd As Integer = reader.GetInt32Safe("Period")
                            Dim pdType As VatReturnPeriodType = CType(reader.GetInt32Safe("PeriodType"), VatReturnPeriodType)
                            Dim formType As BirFormType = CType(reader.GetInt32Safe("FormType"), BirFormType)
                            Dim amendNo As Integer = reader.GetInt32Safe("AmendmentNumber")
                            Dim payable As Decimal = reader.GetDecimalSafe("VatPayable")
                            Dim status As VatFilingStatus = CType(reader.GetInt32Safe("FilingStatus"), VatFilingStatus)

                            Dim formLabel As String = FormatBirFormLabel(formType)
                            Dim periodLabel As String = If(pdType = VatReturnPeriodType.Monthly, $"{yr}-{pd:D2}", $"{yr}-Q{pd}")
                            Dim sign As String = If(payable < 0D, "-", String.Empty)
                            snap.LatestVatReturnSummary = $"{formLabel} ({periodLabel}, Rev #{amendNo}): {status} — {sign}₱{Math.Abs(payable):N2}"
                        End If
                    End Using
                End Using
            End Using

            Return snap
        End Function

        Public Async Function GetSixMonthTrendAsync(
            manilaEndMonthStartUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SixMonthTrendPointDto)) Implements ILedgerAndPeriodStore.GetSixMonthTrendAsync

            Dim endManila As DateTime = AccountingDateNormalization.ToManilaDateTime(manilaEndMonthStartUtc)
            Dim firstMonthManila As Date = New Date(endManila.Year, endManila.Month, 1).AddMonths(-5)
            Dim rangeStartUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(firstMonthManila.Year, firstMonthManila.Month).StartUtc
            Dim rangeEndUtc As DateTime = AccountingDateNormalization.GetManilaMonthBoundsUtc(endManila.Year, endManila.Month).EndUtcExclusive

            Dim map As New Dictionary(Of (Integer, Integer), (Revenue As Decimal, Cogs As Decimal))()

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT " &
                        "YEAR(RecordDate + INTERVAL 8 HOUR) AS ManilaYear, " &
                        "MONTH(RecordDate + INTERVAL 8 HOUR) AS ManilaMonth, " &
                        "COALESCE(SUM(NetAmount - OutputVat), 0.0000) AS Revenue, " &
                        "COALESCE(SUM(COGS), 0.0000) AS Cogs " &
                        "FROM Acc_RevenueRecords " &
                        "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc " &
                        "GROUP BY YEAR(RecordDate + INTERVAL 8 HOUR), MONTH(RecordDate + INTERVAL 8 HOUR);"
                    AddUtcDateTimeParam(cmd, "@startUtc", rangeStartUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", rangeEndUtc)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim yr As Integer = reader.GetInt32Safe("ManilaYear")
                            Dim mo As Integer = reader.GetInt32Safe("ManilaMonth")
                            map((yr, mo)) = (reader.GetDecimalSafe("Revenue"), reader.GetDecimalSafe("Cogs"))
                        End While
                    End Using
                End Using
            End Using

            Dim result As New List(Of SixMonthTrendPointDto)(6)
            For i As Integer = 0 To 5
                Dim cur As Date = firstMonthManila.AddMonths(i)
                Dim tupleVal As (Revenue As Decimal, Cogs As Decimal) = Nothing
                map.TryGetValue((cur.Year, cur.Month), tupleVal)
                result.Add(New SixMonthTrendPointDto() With {
                    .Year = cur.Year,
                    .Month = cur.Month,
                    .PeriodLabel = cur.ToString("yyyy-MM", CultureInfo.InvariantCulture),
                    .NetSalesExVat = tupleVal.Revenue,
                    .TotalCOGS = tupleVal.Cogs,
                    .GrossProfit = tupleVal.Revenue - tupleVal.Cogs
                })
            Next

            Return result
        End Function

        Public Async Function GetTopProductsAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional limit As Integer = 5,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of TopProductSalesRowDto)) Implements ILedgerAndPeriodStore.GetTopProductsAsync

            Dim rows As New List(Of TopProductSalesRowDto)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT l.ProductId, l.ProductName, " &
                        "CAST(COALESCE(SUM(l.Quantity), 0) AS SIGNED) AS QuantitySold, " &
                        "COALESCE(SUM(l.LineTotal), 0.0000) AS TotalRevenue " &
                        "FROM Pos_SalesTransactionLines l " &
                        "INNER JOIN Pos_SalesTransactions t ON t.Id = l.TransactionId " &
                        "WHERE t.IsVoided = 0 AND t.TransactionDate >= @startUtc AND t.TransactionDate < @endUtc " &
                        "GROUP BY l.ProductId, l.ProductName " &
                        "ORDER BY QuantitySold DESC, TotalRevenue DESC, l.ProductId ASC " &
                        "LIMIT @limit;"
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)
                    cmd.Parameters.AddWithValue("@limit", limit)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New TopProductSalesRowDto() With {
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = reader.GetString("ProductName"),
                                .QuantitySold = CInt(reader.GetInt64Safe("QuantitySold")),
                                .TotalRevenue = reader.GetDecimalSafe("TotalRevenue")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return rows
        End Function

        Public Async Function GetIncomeStatementAggregatesAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, Expenses As ExpenseAggregateSnapshot, ProductMargins As IReadOnlyList(Of ProductMarginAggregateRow))) Implements ILedgerAndPeriodStore.GetIncomeStatementAggregatesAsync

            Dim rev As New RevenueAggregateSnapshot()
            Dim exp As New ExpenseAggregateSnapshot()
            Dim margins As New List(Of ProductMarginAggregateRow)()

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using revCmd As MySqlCommand = conn.CreateCommand()
                    revCmd.CommandText =
                        "SELECT " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 THEN GrossAmount ELSE 0.0000 END), 0.0000) AS GrossSales, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 THEN DiscountAmount ELSE 0.0000 END), 0.0000) AS SalesDiscounts, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold < 0 THEN -NetAmount ELSE 0.0000 END), 0.0000) AS ReturnAndVoidReversals, " &
                        "COALESCE(SUM(OutputVat), 0.0000) AS TotalOutputVat, " &
                        "COALESCE(SUM(COGS), 0.0000) AS TotalCOGS " &
                        "FROM Acc_RevenueRecords " &
                        "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc;"
                    AddUtcDateTimeParam(revCmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(revCmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await revCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            rev.GrossSales = reader.GetDecimalSafe("GrossSales")
                            rev.SalesDiscounts = reader.GetDecimalSafe("SalesDiscounts")
                            rev.ReturnAndVoidReversals = reader.GetDecimalSafe("ReturnAndVoidReversals")
                            rev.TotalOutputVat = reader.GetDecimalSafe("TotalOutputVat")
                            rev.TotalCOGS = reader.GetDecimalSafe("TotalCOGS")
                        End If
                    End Using
                End Using

                Using expCmd As MySqlCommand = conn.CreateCommand()
                    expCmd.CommandText =
                        "SELECT " &
                        "COALESCE(SUM(CASE WHEN Category = 'Shrinkage' THEN Amount ELSE 0.0000 END), 0.0000) AS ShrinkageExpenses, " &
                        "COALESCE(SUM(CASE WHEN Category = 'Operating' THEN Amount ELSE 0.0000 END), 0.0000) AS OperatingExpenses " &
                        "FROM Acc_ExpenseRecords " &
                        "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc;"
                    AddUtcDateTimeParam(expCmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(expCmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await expCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            exp.ShrinkageExpenses = reader.GetDecimalSafe("ShrinkageExpenses")
                            exp.OperatingExpenses = reader.GetDecimalSafe("OperatingExpenses")
                        End If
                    End Using
                End Using

                Using pmCmd As MySqlCommand = conn.CreateCommand()
                    pmCmd.CommandText =
                        "SELECT ProductId, MAX(ProductName) AS ProductName, " &
                        "CAST(COALESCE(SUM(QuantitySold), 0) AS SIGNED) AS NetUnitsSold, " &
                        "COALESCE(SUM(NetAmount - OutputVat), 0.0000) AS NetSalesExVat, " &
                        "COALESCE(SUM(COGS), 0.0000) AS TotalCOGS " &
                        "FROM Acc_RevenueRecords " &
                        "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc " &
                        "GROUP BY ProductId;"
                    AddUtcDateTimeParam(pmCmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(pmCmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await pmCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            margins.Add(New ProductMarginAggregateRow() With {
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = reader.GetString("ProductName"),
                                .NetUnitsSold = CInt(reader.GetInt64Safe("NetUnitsSold")),
                                .NetSalesExVat = reader.GetDecimalSafe("NetSalesExVat"),
                                .TotalCOGS = reader.GetDecimalSafe("TotalCOGS")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return (rev, exp, margins)
        End Function

        Public Async Function GetSalesSummaryAggregatesAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of (Revenue As RevenueAggregateSnapshot, TxCount As Integer, PaymentBuckets As IReadOnlyList(Of PaymentBreakdownRowDto), TopProducts As IReadOnlyList(Of TopProductSalesRowDto))) Implements ILedgerAndPeriodStore.GetSalesSummaryAggregatesAsync

            Dim rev As New RevenueAggregateSnapshot()
            Dim txCount As Integer = 0
            Dim bucketMap As New Dictionary(Of PaymentMethod, (Count As Integer, Total As Decimal))()
            For Each pm As PaymentMethod In CType(System.Enum.GetValues(GetType(PaymentMethod)), PaymentMethod())
                bucketMap(pm) = (0, 0D)
            Next
            Dim topProducts As New List(Of TopProductSalesRowDto)()

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using revCmd As MySqlCommand = conn.CreateCommand()
                    revCmd.CommandText =
                        "SELECT " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 THEN GrossAmount ELSE 0.0000 END), 0.0000) AS GrossSales, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold > 0 THEN DiscountAmount ELSE 0.0000 END), 0.0000) AS SalesDiscounts, " &
                        "COALESCE(SUM(CASE WHEN QuantitySold < 0 THEN -NetAmount ELSE 0.0000 END), 0.0000) AS ReturnAndVoidReversals, " &
                        "COALESCE(SUM(OutputVat), 0.0000) AS TotalOutputVat, " &
                        "COALESCE(SUM(COGS), 0.0000) AS TotalCOGS " &
                        "FROM Acc_RevenueRecords " &
                        "WHERE RecordDate >= @startUtc AND RecordDate < @endUtc;"
                    AddUtcDateTimeParam(revCmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(revCmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await revCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            rev.GrossSales = reader.GetDecimalSafe("GrossSales")
                            rev.SalesDiscounts = reader.GetDecimalSafe("SalesDiscounts")
                            rev.ReturnAndVoidReversals = reader.GetDecimalSafe("ReturnAndVoidReversals")
                            rev.TotalOutputVat = reader.GetDecimalSafe("TotalOutputVat")
                            rev.TotalCOGS = reader.GetDecimalSafe("TotalCOGS")
                        End If
                    End Using
                End Using

                Using txCmd As MySqlCommand = conn.CreateCommand()
                    txCmd.CommandText =
                        "SELECT PaymentMethod, COUNT(*) AS Cnt, COALESCE(SUM(TotalAmount), 0.0000) AS TotalAmt " &
                        "FROM Pos_SalesTransactions " &
                        "WHERE IsVoided = 0 AND TransactionDate >= @startUtc AND TransactionDate < @endUtc " &
                        "GROUP BY PaymentMethod;"
                    AddUtcDateTimeParam(txCmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(txCmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await txCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim pm As PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod)
                            Dim cnt As Integer = CInt(reader.GetInt64Safe("Cnt"))
                            Dim amt As Decimal = reader.GetDecimalSafe("TotalAmt")
                            txCount += cnt
                            If bucketMap.ContainsKey(pm) Then
                                bucketMap(pm) = (cnt, amt)
                            End If
                        End While
                    End Using
                End Using

                Using topCmd As MySqlCommand = conn.CreateCommand()
                    topCmd.CommandText =
                        "SELECT l.ProductId, l.ProductName, " &
                        "CAST(COALESCE(SUM(l.Quantity), 0) AS SIGNED) AS QuantitySold, " &
                        "COALESCE(SUM(l.LineTotal), 0.0000) AS TotalRevenue " &
                        "FROM Pos_SalesTransactionLines l " &
                        "INNER JOIN Pos_SalesTransactions t ON t.Id = l.TransactionId " &
                        "WHERE t.IsVoided = 0 AND t.TransactionDate >= @startUtc AND t.TransactionDate < @endUtc " &
                        "GROUP BY l.ProductId, l.ProductName " &
                        "ORDER BY QuantitySold DESC, TotalRevenue DESC, l.ProductId ASC " &
                        "LIMIT 5;"
                    AddUtcDateTimeParam(topCmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(topCmd, "@endUtc", endUtcExclusive)
                    Using reader As MySqlDataReader = Await topCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            topProducts.Add(New TopProductSalesRowDto() With {
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = reader.GetString("ProductName"),
                                .QuantitySold = CInt(reader.GetInt64Safe("QuantitySold")),
                                .TotalRevenue = reader.GetDecimalSafe("TotalRevenue")
                            })
                        End While
                    End Using
                End Using
            End Using

            Dim totalBucketAmount As Decimal = bucketMap.Values.Sum(Function(v) v.Total)
            Dim buckets As IReadOnlyList(Of PaymentBreakdownRowDto) = bucketMap _
                .Select(Function(kv)
                            Dim share As Decimal = If(
                                totalBucketAmount = 0D,
                                0D,
                                Math.Round((kv.Value.Total / totalBucketAmount) * 100D, 2, MidpointRounding.ToEven))
                            Return New PaymentBreakdownRowDto() With {
                                .PaymentMethod = kv.Key,
                                .PaymentMethodName = kv.Key.ToString(),
                                .TransactionCount = kv.Value.Count,
                                .TotalAmount = kv.Value.Total,
                                .PercentageShare = share
                            }
                        End Function) _
                .OrderByDescending(Function(r) r.TotalAmount) _
                .ThenBy(Function(r) CInt(r.PaymentMethod)) _
                .ToArray()

            Return (rev, txCount, buckets, topProducts)
        End Function

        Public Async Function GetExpenseRecordsAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            categoryFilter As ExpenseCategoryFilter,
            Optional limit As Integer? = 500,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ExpenseRecord)) Implements ILedgerAndPeriodStore.GetExpenseRecordsAsync

            Dim rows As New List(Of ExpenseRecord)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim sql As New StringBuilder(
                        "SELECT l.Id, e.EntryDateUtc AS RecordDate, " &
                        "CASE WHEN l.AccountCode IN ('5020', '5030') THEN 'Shrinkage' ELSE 'Operating' END AS Category, " &
                        "COALESCE(NULLIF(TRIM(l.LineMemo), ''), e.Description) AS Description, " &
                        "(l.Debit - l.Credit) AS Amount, e.SourceApp, NULL AS SourceReferenceId, e.CreatedBy, e.CreatedAt " &
                        "FROM Acc_JournalEntryLines l " &
                        "INNER JOIN Acc_JournalEntries e ON e.Id = l.JournalEntryId " &
                        "INNER JOIN Acc_ChartOfAccounts coa ON coa.AccountCode = l.AccountCode " &
                        "WHERE e.EntryType <> 4 AND e.EntryDateUtc >= @startUtc AND e.EntryDateUtc < @endUtc " &
                        "AND coa.AccountType = 'Expense' AND l.AccountCode <> '5010'")

                    If categoryFilter = ExpenseCategoryFilter.Shrinkage Then
                        sql.Append(" AND l.AccountCode IN ('5020', '5030')")
                    ElseIf categoryFilter = ExpenseCategoryFilter.Operating Then
                        sql.Append(" AND l.AccountCode NOT IN ('5020', '5030')")
                    End If

                    sql.Append(" ORDER BY e.EntryDateUtc DESC, l.Id DESC")
                    If limit.HasValue Then
                        sql.Append(" LIMIT @limit")
                        cmd.Parameters.AddWithValue("@limit", limit.Value)
                    End If
                    sql.Append(";")
                    cmd.CommandText = sql.ToString()
                    AddUtcDateTimeParam(cmd, "@startUtc", startUtc)
                    AddUtcDateTimeParam(cmd, "@endUtc", endUtcExclusive)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New ExpenseRecord() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .RecordDate = reader.GetUtcDateTime("RecordDate"),
                                .Category = reader.GetString("Category"),
                                .Description = If(reader.GetNullableString("Description"), String.Empty),
                                .Amount = reader.GetDecimalSafe("Amount"),
                                .SourceApp = reader.GetString("SourceApp"),
                                .SourceReferenceId = reader.GetNullableInt32("SourceReferenceId"),
                                .CreatedBy = reader.GetString("CreatedBy"),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return rows
        End Function

        Public Async Function IsManilaPeriodOpenAsync(
            tx As IAccountingTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements ILedgerAndPeriodStore.IsManilaPeriodOpenAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT IsClosed FROM Acc_FinancialPeriods " &
                    "WHERE PeriodType = 'Monthly' AND StartDate <= @tsUtc AND EndDate > @tsUtc " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                AddUtcDateTimeParam(cmd, "@tsUtc", utcTimestamp)

                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                If raw Is Nothing OrElse raw Is DBNull.Value Then
                    Return False
                End If
                Return Convert.ToInt32(raw, CultureInfo.InvariantCulture) = 0
            End Using
        End Function

        Public Async Function InsertOperatingExpenseAsync(
            tx As IAccountingTransaction,
            expense As ExpenseRecord,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertOperatingExpenseAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If expense Is Nothing Then Throw New ArgumentNullException(NameOf(expense))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Acc_ExpenseRecords " &
                    "(RecordDate, Category, Description, Amount, SourceApp, SourceReferenceId, CreatedBy, CreatedAt) " &
                    "VALUES (@recordDate, 'Operating', @desc, @amt, 'VISTA.Accounting', NULL, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                AddUtcDateTimeParam(cmd, "@recordDate", expense.RecordDate)
                cmd.Parameters.AddWithValue("@desc", expense.Description)
                cmd.Parameters.AddWithValue("@amt", expense.Amount)
                cmd.Parameters.AddWithValue("@createdBy", expense.CreatedBy)
                AddUtcDateTimeParam(cmd, "@createdAt", expense.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using
        End Function

        Public Async Function GetFinancialPeriodsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of FinancialPeriod)) Implements ILedgerAndPeriodStore.GetFinancialPeriodsAsync
            Dim list As New List(Of FinancialPeriod)()
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, PeriodType, StartDate, EndDate, IsClosed, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                        "FROM Acc_FinancialPeriods ORDER BY StartDate DESC;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapFinancialPeriod(reader))
                        End While
                    End Using
                End Using
            End Using
            Return list
        End Function

        Public Async Function GetFinancialPeriodByIdAsync(
            id As Integer,
            Optional tx As IAccountingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of FinancialPeriod) Implements ILedgerAndPeriodStore.GetFinancialPeriodByIdAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            Dim sql As String =
                "SELECT Id, PeriodType, StartDate, EndDate, IsClosed, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                $"FROM Acc_FinancialPeriods WHERE Id = @id{LockClause(lockMode)};"

            If mysqlTx IsNot Nothing Then
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", id)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapFinancialPeriod(reader)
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
                                Return MapFinancialPeriod(reader)
                            End If
                        End Using
                    End Using
                End Using
            End If

            Return Nothing
        End Function

        Public Async Function InsertFinancialPeriodAsync(
            tx As IAccountingTransaction,
            period As FinancialPeriod,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.InsertFinancialPeriodAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))
            If period Is Nothing Then Throw New ArgumentNullException(NameOf(period))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Acc_FinancialPeriods (PeriodType, StartDate, EndDate, IsClosed, CreatedBy, CreatedAt, RowVersion) " &
                    "VALUES (@periodType, @startDate, @endDate, 0, @createdBy, @createdAt, 1); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@periodType", period.PeriodType)
                AddUtcDateTimeParam(cmd, "@startDate", period.StartDate)
                AddUtcDateTimeParam(cmd, "@endDate", period.EndDate)
                cmd.Parameters.AddWithValue("@createdBy", period.CreatedBy)
                AddUtcDateTimeParam(cmd, "@createdAt", period.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
            End Using
        End Function

        Public Async Function CloseFinancialPeriodAsync(
            tx As IAccountingTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.CloseFinancialPeriodAsync

            Dim mysqlTx As MySqlAccountingTransaction = UnwrapTransaction(tx)
            If mysqlTx Is Nothing Then Throw New ArgumentNullException(NameOf(tx))

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Acc_FinancialPeriods " &
                    "SET IsClosed = 1, ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv;"
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                AddUtcDateTimeParam(cmd, "@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetTamperIncidentCountAsync(Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetTamperIncidentCountAsync
            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = "SELECT COUNT(*) FROM Acc_TamperAuditLog;"
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using
            End Using
        End Function

        Public Async Function GetUnclosedPriorMonthlyPeriodCountAsync(
            manilaTodayStartUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements ILedgerAndPeriodStore.GetUnclosedPriorMonthlyPeriodCountAsync

            Using conn As MySqlConnection = Await _factory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COUNT(*) FROM Acc_FinancialPeriods " &
                        "WHERE PeriodType = 'Monthly' AND IsClosed = 0 AND EndDate <= @cutoffUtc;"
                    AddUtcDateTimeParam(cmd, "@cutoffUtc", manilaTodayStartUtc)
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False), CultureInfo.InvariantCulture)
                End Using
            End Using
        End Function

        Friend Shared Function MapFinancialPeriod(reader As MySqlDataReader) As FinancialPeriod
            Return New FinancialPeriod() With {
                .Id = reader.GetInt32Safe("Id"),
                .PeriodType = reader.GetString("PeriodType"),
                .StartDate = reader.GetUtcDateTime("StartDate"),
                .EndDate = reader.GetUtcDateTime("EndDate"),
                .IsClosed = reader.GetBooleanSafe("IsClosed"),
                .CreatedBy = reader.GetString("CreatedBy"),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function FormatBirFormLabel(formType As BirFormType) As String
            Select Case formType
                Case BirFormType.Form2550M
                    Return "Form 2550M"
                Case BirFormType.Form2550Q
                    Return "Form 2550Q"
                Case BirFormType.Form2551Q
                    Return "Form 2551Q"
                Case Else
                    Return formType.ToString()
            End Select
        End Function
    End Class
End Namespace
