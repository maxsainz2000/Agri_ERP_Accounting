Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.PointOfSale.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance

Namespace Repositories
    Public NotInheritable Class PosCatalogAndSalesStore
        Implements IPosCatalogAndSalesStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function SearchCatalogAsync(
            searchTerm As String,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.SearchCatalogAsync

            Dim safeLimit As Integer = If(limit <= 0, 100, Math.Min(limit, 500))
            Dim trimmed As String = If(searchTerm, String.Empty).Trim()

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = String.Empty
                    If Not String.IsNullOrEmpty(trimmed) Then
                        whereSql = "WHERE Sku LIKE CONCAT('%', @q, '%') ESCAPE '\\' OR ProductName LIKE CONCAT('%', @q, '%') ESCAPE '\\' "
                        cmd.Parameters.AddWithValue("@q", PosStoreSqlHelper.EscapeLikePattern(trimmed))
                    End If

                    cmd.CommandText =
                        "SELECT ProductId, Sku, ProductName, DefaultVatTreatment, RetailPrice, AvailableStock, IsLowStock " &
                        $"FROM v_ProductCatalog {whereSql}" &
                        "ORDER BY ProductName ASC, ProductId ASC LIMIT @lim;"
                    cmd.Parameters.AddWithValue("@lim", safeLimit)

                    Dim items As New List(Of PosProductCatalogItem)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            items.Add(New PosProductCatalogItem() With {
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .DefaultVatTreatment = CType(reader.GetInt32Safe("DefaultVatTreatment"), VatTreatment),
                                .RetailPrice = reader.GetDecimalSafe("RetailPrice"),
                                .AvailableStock = reader.GetInt32Safe("AvailableStock"),
                                .IsLowStock = reader.GetBooleanSafe("IsLowStock"),
                                .IsActive = True
                            })
                        End While
                    End Using
                    Return items
                End Using
            End Using
        End Function

        Public Async Function GetCatalogItemsByIdsAsync(
            productIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetCatalogItemsByIdsAsync

            Dim result As New Dictionary(Of Integer, PosProductCatalogItem)()
            If productIds Is Nothing OrElse productIds.Count = 0 Then
                Return result
            End If

            Dim distinctIds As List(Of Integer) = productIds.Where(Function(id) id > 0).Distinct().OrderBy(Function(id) id).ToList()
            If distinctIds.Count = 0 Then
                Return result
            End If

            Dim manilaTodayStartUtc As DateTime = PosDateNormalization.GetManilaDayRangeUtc(ManilaBusinessClock.TodayManila()).StartUtc

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim paramNames As New List(Of String)(distinctIds.Count)
                    For i As Integer = 0 To distinctIds.Count - 1
                        Dim pName As String = $"@id{i}"
                        paramNames.Add(pName)
                        cmd.Parameters.AddWithValue(pName, distinctIds(i))
                    Next
                    cmd.Parameters.AddWithValue("@todayUtc", manilaTodayStartUtc)

                    cmd.CommandText =
                        "SELECT p.Id AS ProductId, p.Sku, p.Name AS ProductName, p.DefaultVatTreatment, p.RetailPrice, " &
                        "p.IsActive, p.IsDeleted, p.MinimumThreshold, " &
                        "CAST(COALESCE(SUM(b.QuantityRemaining), 0) AS SIGNED) AS AvailableStock " &
                        "FROM Inv_Products p " &
                        "LEFT JOIN Inv_StockBatches b ON b.ProductId = p.Id AND b.QuantityRemaining > 0 AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= @todayUtc) " &
                        $"WHERE p.Id IN ({String.Join(", ", paramNames)}) " &
                        "GROUP BY p.Id, p.Sku, p.Name, p.DefaultVatTreatment, p.RetailPrice, p.IsActive, p.IsDeleted, p.MinimumThreshold;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim pid As Integer = reader.GetInt32Safe("ProductId")
                            Dim avail As Integer = reader.GetInt32Safe("AvailableStock")
                            Dim minThreshold As Integer = reader.GetInt32Safe("MinimumThreshold")
                            Dim isActive As Boolean = reader.GetBooleanSafe("IsActive") AndAlso Not reader.GetBooleanSafe("IsDeleted")

                            result(pid) = New PosProductCatalogItem() With {
                                .ProductId = pid,
                                .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .DefaultVatTreatment = CType(reader.GetInt32Safe("DefaultVatTreatment"), VatTreatment),
                                .RetailPrice = reader.GetDecimalSafe("RetailPrice"),
                                .AvailableStock = avail,
                                .IsLowStock = (avail <= minThreshold),
                                .IsActive = isActive
                            }
                        End While
                    End Using
                End Using
            End Using

            Return result
        End Function

        Public Async Function IsManilaPeriodOpenAsync(
            tx As IPosTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsManilaPeriodOpenAsync

            Dim periodId As Integer? = Await GetOpenManilaPeriodIdAsync(tx, utcTimestamp, ct).ConfigureAwait(False)
            Return periodId.HasValue
        End Function

        Public Async Function GetOpenManilaPeriodIdAsync(
            tx As IPosTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPosCatalogAndSalesStore.GetOpenManilaPeriodIdAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, IsClosed FROM Acc_FinancialPeriods " &
                    "WHERE PeriodType = 'Monthly' AND StartDate <= @ts AND @ts < EndDate " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@ts", PosDateNormalization.EnsureUtc(utcTimestamp, NameOf(utcTimestamp)))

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

        Public Async Function HasFiledVatReturnCoveringAsync(
            tx As IPosTransaction,
            utcTimestamp As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasFiledVatReturnCoveringAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim manilaDate As Date = PosDateNormalization.ToManilaDateTime(utcTimestamp).Date
            Dim quarter As Integer = ((manilaDate.Month - 1) \ 3) + 1

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Acc_VatReturns " &
                    "WHERE FilingStatus >= 2 AND ((PeriodType = 0 AND Year = @y AND Period = @m) OR (PeriodType = 1 AND Year = @y AND Period = @q)) " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@y", manilaDate.Year)
                cmd.Parameters.AddWithValue("@m", manilaDate.Month)
                cmd.Parameters.AddWithValue("@q", quarter)

                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
            End Using
        End Function

        Public Async Function GetProductsLockedForCheckoutAsync(
            tx As IPosTransaction,
            orderedProductIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, PosProductCatalogItem)) Implements IPosCatalogAndSalesStore.GetProductsLockedForCheckoutAsync

            Dim result As New Dictionary(Of Integer, PosProductCatalogItem)()
            If orderedProductIds Is Nothing OrElse orderedProductIds.Count = 0 Then
                Return result
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim sortedIds As List(Of Integer) = orderedProductIds.Distinct().OrderBy(Function(id) id).ToList()

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim paramNames As New List(Of String)(sortedIds.Count)
                For i As Integer = 0 To sortedIds.Count - 1
                    Dim pName As String = $"@id{i}"
                    paramNames.Add(pName)
                    cmd.Parameters.AddWithValue(pName, sortedIds(i))
                Next

                cmd.CommandText =
                    "SELECT Id, Sku, Name, DefaultVatTreatment, RetailPrice, IsActive, IsDeleted " &
                    $"FROM Inv_Products WHERE Id IN ({String.Join(", ", paramNames)}) " &
                    "ORDER BY Id ASC LOCK IN SHARE MODE;"

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim pid As Integer = reader.GetInt32Safe("Id")
                        Dim isActive As Boolean = reader.GetBooleanSafe("IsActive") AndAlso Not reader.GetBooleanSafe("IsDeleted")
                        result(pid) = New PosProductCatalogItem() With {
                            .ProductId = pid,
                            .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                            .ProductName = If(reader.GetNullableString("Name"), String.Empty),
                            .DefaultVatTreatment = CType(reader.GetInt32Safe("DefaultVatTreatment"), VatTreatment),
                            .RetailPrice = reader.GetDecimalSafe("RetailPrice"),
                            .IsActive = isActive
                        }
                    End While
                End Using
            End Using

            Return result
        End Function

        Public Async Function GetAvailableBatchesLockedAsync(
            tx As IPosTransaction,
            productId As Integer,
            manilaTodayStartUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetAvailableBatchesLockedAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, ProductId, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, RowVersion " &
                    "FROM Inv_StockBatches FORCE INDEX (IX_Inv_StockBatches_ProductId_ReceiptDate) " &
                    "WHERE ProductId = @pid AND QuantityRemaining > 0 AND (ExpiryDate IS NULL OR ExpiryDate >= @todayUtc) " &
                    "ORDER BY ReceiptDate ASC, Id ASC FOR UPDATE;"
                cmd.Parameters.AddWithValue("@pid", productId)
                cmd.Parameters.AddWithValue("@todayUtc", PosDateNormalization.EnsureUtc(manilaTodayStartUtc, NameOf(manilaTodayStartUtc)))

                Dim result As New List(Of StockBatchSnapshot)()
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        result.Add(MapBatch(reader))
                    End While
                End Using
                Return result
            End Using
        End Function

        Public Async Function GetBatchesByIdsLockedAsync(
            tx As IPosTransaction,
            orderedBatchIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, StockBatchSnapshot)) Implements IPosCatalogAndSalesStore.GetBatchesByIdsLockedAsync

            Dim result As New Dictionary(Of Integer, StockBatchSnapshot)()
            If orderedBatchIds Is Nothing OrElse orderedBatchIds.Count = 0 Then
                Return result
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim distinctIds As List(Of Integer) = orderedBatchIds.Distinct().OrderBy(Function(id) id).ToList()

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim paramNames As New List(Of String)(distinctIds.Count)
                For i As Integer = 0 To distinctIds.Count - 1
                    Dim pName As String = $"@bid{i}"
                    paramNames.Add(pName)
                    cmd.Parameters.AddWithValue(pName, distinctIds(i))
                Next

                cmd.CommandText =
                    "SELECT Id, ProductId, QuantityRemaining, UnitCost, InitialGlCost, RemainingGlCost, ReceiptDate, ExpiryDate, RowVersion " &
                    $"FROM Inv_StockBatches WHERE Id IN ({String.Join(", ", paramNames)}) " &
                    "ORDER BY ProductId ASC, ReceiptDate ASC, Id ASC FOR UPDATE;"

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim b As StockBatchSnapshot = MapBatch(reader)
                        result(b.BatchId) = b
                    End While
                End Using
            End Using

            Return result
        End Function

        Public Async Function DeductStockBatchAsync(
            tx As IPosTransaction,
            batchId As Integer,
            quantityToDeduct As Integer,
            glCostToDeduct As Decimal,
            expectedRowVersion As ULong,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.DeductStockBatchAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_StockBatches " &
                    "SET QuantityRemaining = QuantityRemaining - @qty, " &
                    "RemainingGlCost = CASE WHEN QuantityRemaining - @qty = 0 THEN 0.00 ELSE GREATEST(0.00, RemainingGlCost - @glCost) END, " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND QuantityRemaining >= @qty;"
                cmd.Parameters.AddWithValue("@qty", quantityToDeduct)
                cmd.Parameters.AddWithValue("@glCost", Math.Round(glCostToDeduct, 2, MidpointRounding.ToEven))
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@id", batchId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RestoreStockBatchAsync(
            tx As IPosTransaction,
            batchId As Integer,
            quantityToRestore As Integer,
            glCostToRestore As Decimal,
            expectedRowVersion As ULong,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.RestoreStockBatchAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_StockBatches " &
                    "SET QuantityRemaining = QuantityRemaining + @qty, " &
                    "RemainingGlCost = CASE WHEN InitialGlCost > 0.00 THEN LEAST(InitialGlCost, RemainingGlCost + @glCost) ELSE RemainingGlCost + @glCost END, " &
                    "ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv;"
                cmd.Parameters.AddWithValue("@qty", quantityToRestore)
                cmd.Parameters.AddWithValue("@glCost", Math.Round(glCostToRestore, 2, MidpointRounding.ToEven))
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@id", batchId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function AllocateTransactionNumberAsync(
            tx As IPosTransaction,
            terminalId As String,
            fiscalYear As Integer,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPosCatalogAndSalesStore.AllocateTransactionNumberAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim normalizedNow As DateTime = PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow))
            Dim nextVal As Integer? = Nothing

            Using selCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                selCmd.Transaction = mysqlTx.Transaction
                selCmd.CommandText =
                    "SELECT NextValue FROM Pos_TransactionSequences " &
                    "WHERE TerminalId = @tid AND FiscalYear = @fy FOR UPDATE;"
                selCmd.Parameters.AddWithValue("@tid", terminalId)
                selCmd.Parameters.AddWithValue("@fy", fiscalYear)
                Dim raw As Object = Await selCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                If raw IsNot Nothing AndAlso raw IsNot DBNull.Value Then
                    nextVal = Convert.ToInt32(raw)
                End If
            End Using

            If Not nextVal.HasValue Then
                Using insCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    insCmd.Transaction = mysqlTx.Transaction
                    insCmd.CommandText =
                        "INSERT IGNORE INTO Pos_TransactionSequences " &
                        "(TerminalId, FiscalYear, NextValue, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@tid, @fy, 1, @user, @now, 1);"
                    insCmd.Parameters.AddWithValue("@tid", terminalId)
                    insCmd.Parameters.AddWithValue("@fy", fiscalYear)
                    insCmd.Parameters.AddWithValue("@user", user)
                    insCmd.Parameters.AddWithValue("@now", normalizedNow)
                    Await insCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using

                Using reSelCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    reSelCmd.Transaction = mysqlTx.Transaction
                    reSelCmd.CommandText =
                        "SELECT NextValue FROM Pos_TransactionSequences " &
                        "WHERE TerminalId = @tid AND FiscalYear = @fy FOR UPDATE;"
                    reSelCmd.Parameters.AddWithValue("@tid", terminalId)
                    reSelCmd.Parameters.AddWithValue("@fy", fiscalYear)
                    Dim raw As Object = Await reSelCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                    If raw Is Nothing OrElse raw Is DBNull.Value Then
                        Throw New InvalidOperationException($"Unable to lock Pos_TransactionSequences ({terminalId}, {fiscalYear}).")
                    End If
                    nextVal = Convert.ToInt32(raw)
                End Using
            End If

            Using updCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                updCmd.Transaction = mysqlTx.Transaction
                updCmd.CommandText =
                    "UPDATE Pos_TransactionSequences " &
                    "SET NextValue = NextValue + 1, ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE TerminalId = @tid AND FiscalYear = @fy;"
                updCmd.Parameters.AddWithValue("@user", user)
                updCmd.Parameters.AddWithValue("@now", normalizedNow)
                updCmd.Parameters.AddWithValue("@tid", terminalId)
                updCmd.Parameters.AddWithValue("@fy", fiscalYear)
                Await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using

            Return $"TX-{terminalId}-{fiscalYear}-{nextVal.Value:D4}"
        End Function

        Public Async Function InsertSalesTransactionAsync(
            tx As IPosTransaction,
            record As SalesTransaction,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesTransactionAsync

            If record Is Nothing Then Throw New ArgumentNullException(NameOf(record))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pos_SalesTransactions " &
                        "(TransactionNumber, TerminalId, ShiftId, PaymentIntentId, TransactionDate, CustomerName, PaymentMethod, SubTotal, DiscountAmount, VatAmount, TotalAmount, " &
                        "AmountTendered, ChangeAmount, VatableSales, VatExemptSales, ZeroRatedSales, VatRateSnapshot, IsVatRegisteredSnapshot, " &
                        "IsVoided, VoidReason, CreditAccountId, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@txNum, @tid, @shiftId, @intentId, @txDate, @cust, @method, @sub, @disc, @vat, @total, " &
                        "@tendered, @change, @vatable, @exempt, @zeroRated, @vatRate, @isVat, " &
                        "@isVoided, @voidReason, @creditId, @createdBy, @createdAt, 1); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@txNum", record.TransactionNumber)
                    cmd.Parameters.AddWithValue("@tid", record.TerminalId)
                    cmd.Parameters.AddWithValue("@shiftId", PosStoreSqlHelper.ToDbValue(record.ShiftId))
                    cmd.Parameters.AddWithValue("@intentId", PosStoreSqlHelper.ToDbValue(record.PaymentIntentId))
                    cmd.Parameters.AddWithValue("@txDate", PosDateNormalization.EnsureUtc(record.TransactionDate, NameOf(record.TransactionDate)))
                    cmd.Parameters.AddWithValue("@cust", PosStoreSqlHelper.ToDbValue(record.CustomerName))
                    cmd.Parameters.AddWithValue("@method", CInt(record.PaymentMethod))
                    cmd.Parameters.AddWithValue("@sub", record.SubTotal)
                    cmd.Parameters.AddWithValue("@disc", record.DiscountAmount)
                    cmd.Parameters.AddWithValue("@vat", record.VatAmount)
                    cmd.Parameters.AddWithValue("@total", record.TotalAmount)
                    cmd.Parameters.AddWithValue("@tendered", record.AmountTendered)
                    cmd.Parameters.AddWithValue("@change", record.ChangeAmount)
                    cmd.Parameters.AddWithValue("@vatable", record.VatableSales)
                    cmd.Parameters.AddWithValue("@exempt", record.VatExemptSales)
                    cmd.Parameters.AddWithValue("@zeroRated", record.ZeroRatedSales)
                    cmd.Parameters.AddWithValue("@vatRate", record.VatRateSnapshot)
                    cmd.Parameters.AddWithValue("@isVat", If(record.IsVatRegisteredSnapshot, 1, 0))
                    cmd.Parameters.AddWithValue("@isVoided", If(record.IsVoided, 1, 0))
                    cmd.Parameters.AddWithValue("@voidReason", PosStoreSqlHelper.ToDbValue(record.VoidReason))
                    cmd.Parameters.AddWithValue("@creditId", PosStoreSqlHelper.ToDbValue(record.CreditAccountId))
                    cmd.Parameters.AddWithValue("@createdBy", record.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(record.CreatedAt, NameOf(record.CreatedAt)))
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex) OrElse DatabaseConstraintHelper.IsSignal45000(ex)
                Throw PosStoreSqlHelper.TranslateConstraintException(ex)
            End Try
        End Function

        Public Async Function InsertSalesTransactionLinesAsync(
            tx As IPosTransaction,
            lines As IReadOnlyList(Of SalesTransactionLine),
            Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSalesTransactionLinesAsync

            If lines Is Nothing OrElse lines.Count = 0 Then Return
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            For Each line As SalesTransactionLine In lines
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pos_SalesTransactionLines " &
                        "(TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, Treatment, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, CreatedBy, CreatedAt) " &
                        "VALUES (@txId, @pid, @pName, @qty, @price, @disc, @total, @treat, @vatable, @exempt, @zeroRated, @vat, @createdBy, @createdAt);"
                    cmd.Parameters.AddWithValue("@txId", line.TransactionId)
                    cmd.Parameters.AddWithValue("@pid", line.ProductId)
                    cmd.Parameters.AddWithValue("@pName", line.ProductName)
                    cmd.Parameters.AddWithValue("@qty", line.Quantity)
                    cmd.Parameters.AddWithValue("@price", line.UnitPrice)
                    cmd.Parameters.AddWithValue("@disc", line.DiscountAmount)
                    cmd.Parameters.AddWithValue("@total", line.LineTotal)
                    cmd.Parameters.AddWithValue("@treat", CInt(line.Treatment))
                    cmd.Parameters.AddWithValue("@vatable", line.VatableAmount)
                    cmd.Parameters.AddWithValue("@exempt", line.VatExemptAmount)
                    cmd.Parameters.AddWithValue("@zeroRated", line.ZeroRatedAmount)
                    cmd.Parameters.AddWithValue("@vat", line.OutputVat)
                    cmd.Parameters.AddWithValue("@createdBy", line.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(line.CreatedAt, NameOf(line.CreatedAt)))
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function InsertStockMovementsAsync(
            tx As IPosTransaction,
            movements As IReadOnlyList(Of PosStockMovementInsertDto),
            Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertStockMovementsAsync

            If movements Is Nothing OrElse movements.Count = 0 Then Return
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            For Each m As PosStockMovementInsertDto In movements
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Inv_StockMovements (ProductId, MovementType, Quantity, OccurredAt, SourceApp, CreatedBy, CreatedAt) " &
                        "VALUES (@pid, @type, @qty, @occ, 'VISTA.PointOfSale', @createdBy, @createdAt);"
                    cmd.Parameters.AddWithValue("@pid", m.ProductId)
                    cmd.Parameters.AddWithValue("@type", m.MovementType)
                    cmd.Parameters.AddWithValue("@qty", m.Quantity)
                    cmd.Parameters.AddWithValue("@occ", PosDateNormalization.EnsureUtc(m.OccurredAt, NameOf(m.OccurredAt)))
                    cmd.Parameters.AddWithValue("@createdBy", m.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(m.CreatedAt, NameOf(m.CreatedAt)))
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function InsertSaleCogsAsync(
            tx As IPosTransaction,
            allocations As IReadOnlyList(Of SaleCogsRecord),
            Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertSaleCogsAsync

            If allocations Is Nothing OrElse allocations.Count = 0 Then Return
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            For Each c As SaleCogsRecord In allocations
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Inv_SaleCogs (TransactionId, ProductId, BatchId, QuantityDeducted, UnitCost, Cogs, GlCostDeducted, DeductedAt, SourceApp, CreatedBy) " &
                        "VALUES (@txId, @pid, @bid, @qty, @cost, @cogs, @glCost, @dedAt, @src, @createdBy);"
                    cmd.Parameters.AddWithValue("@txId", c.TransactionId)
                    cmd.Parameters.AddWithValue("@pid", c.ProductId)
                    cmd.Parameters.AddWithValue("@bid", c.BatchId)
                    cmd.Parameters.AddWithValue("@qty", c.QuantityDeducted)
                    cmd.Parameters.AddWithValue("@cost", c.UnitCost)
                    cmd.Parameters.AddWithValue("@cogs", c.Cogs)
                    cmd.Parameters.AddWithValue("@glCost", c.GlCostDeducted)
                    cmd.Parameters.AddWithValue("@dedAt", PosDateNormalization.EnsureUtc(c.DeductedAt, NameOf(c.DeductedAt)))
                    cmd.Parameters.AddWithValue("@src", If(String.IsNullOrWhiteSpace(c.SourceApp), "VISTA.PointOfSale", c.SourceApp))
                    cmd.Parameters.AddWithValue("@createdBy", c.CreatedBy)
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function InsertRevenueRecordsAsync(
            tx As IPosTransaction,
            rows As IReadOnlyList(Of RevenueRecordInsertDto),
            Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertRevenueRecordsAsync

            If rows Is Nothing OrElse rows.Count = 0 Then Return
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            For Each r As RevenueRecordInsertDto In rows
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Acc_RevenueRecords " &
                        "(RecordDate, SourceTransactionId, PaymentMethod, ProductId, ProductName, QuantitySold, GrossAmount, DiscountAmount, NetAmount, " &
                        "VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, VatTreatment, COGS, GrossProfit, SourceApp, CreatedBy, CreatedAt) " &
                        "VALUES (@recDate, @txId, @method, @pid, @pName, @qty, @gross, @disc, @net, " &
                        "@vatable, @exempt, @zeroRated, @vat, @treat, @cogs, @gp, 'VISTA.PointOfSale', @createdBy, @createdAt);"
                    cmd.Parameters.AddWithValue("@recDate", PosDateNormalization.EnsureUtc(r.RecordDate, NameOf(r.RecordDate)))
                    cmd.Parameters.AddWithValue("@txId", r.SourceTransactionId)
                    cmd.Parameters.AddWithValue("@method", CInt(r.PaymentMethod))
                    cmd.Parameters.AddWithValue("@pid", r.ProductId)
                    cmd.Parameters.AddWithValue("@pName", r.ProductName)
                    cmd.Parameters.AddWithValue("@qty", r.QuantitySold)
                    cmd.Parameters.AddWithValue("@gross", r.GrossAmount)
                    cmd.Parameters.AddWithValue("@disc", r.DiscountAmount)
                    cmd.Parameters.AddWithValue("@net", r.NetAmount)
                    cmd.Parameters.AddWithValue("@vatable", r.VatableAmount)
                    cmd.Parameters.AddWithValue("@exempt", r.VatExemptAmount)
                    cmd.Parameters.AddWithValue("@zeroRated", r.ZeroRatedAmount)
                    cmd.Parameters.AddWithValue("@vat", r.OutputVat)
                    cmd.Parameters.AddWithValue("@treat", CInt(r.VatTreatment))
                    cmd.Parameters.AddWithValue("@cogs", r.COGS)
                    cmd.Parameters.AddWithValue("@gp", r.GrossProfit)
                    cmd.Parameters.AddWithValue("@createdBy", r.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(r.CreatedAt, NameOf(r.CreatedAt)))
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Public Async Function GetTransactionsPageAsync(
            request As TransactionPageRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of TransactionPageResult) Implements IPosCatalogAndSalesStore.GetTransactionsPageAsync

            Dim req As TransactionPageRequest = If(request, New TransactionPageRequest())
            Dim pageSize As Integer = If(req.PageSize <= 0, 100, Math.Min(req.PageSize, 500))

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim clauses As New List(Of String)()

                    If req.FromUtc.HasValue Then
                        clauses.Add("t.TransactionDate >= @fromUtc")
                        cmd.Parameters.AddWithValue("@fromUtc", PosDateNormalization.EnsureUtc(req.FromUtc.Value, NameOf(req.FromUtc)))
                    End If
                    If req.ToUtcExclusive.HasValue Then
                        clauses.Add("t.TransactionDate < @toUtc")
                        cmd.Parameters.AddWithValue("@toUtc", PosDateNormalization.EnsureUtc(req.ToUtcExclusive.Value, NameOf(req.ToUtcExclusive)))
                    End If
                    If req.PaymentMethodFilter.HasValue Then
                        clauses.Add("t.PaymentMethod = @method")
                        cmd.Parameters.AddWithValue("@method", CInt(req.PaymentMethodFilter.Value))
                    End If
                    Dim q As String = If(req.QueryText, String.Empty).Trim()
                    If Not String.IsNullOrEmpty(q) Then
                        clauses.Add("(t.TransactionNumber LIKE CONCAT('%', @q, '%') ESCAPE '\\' OR r.ReceiptNumber LIKE CONCAT('%', @q, '%') ESCAPE '\\')")
                        cmd.Parameters.AddWithValue("@q", PosStoreSqlHelper.EscapeLikePattern(q))
                    End If
                    If req.CursorDateUtc.HasValue AndAlso req.CursorId.HasValue Then
                        clauses.Add("(t.TransactionDate < @cDate OR (t.TransactionDate = @cDate AND t.Id < @cId))")
                        cmd.Parameters.AddWithValue("@cDate", PosDateNormalization.EnsureUtc(req.CursorDateUtc.Value, NameOf(req.CursorDateUtc)))
                        cmd.Parameters.AddWithValue("@cId", req.CursorId.Value)
                    End If

                    Dim whereSql As String = If(clauses.Count = 0, String.Empty, "WHERE " & String.Join(" AND ", clauses))
                    cmd.CommandText =
                        "SELECT t.Id, t.TransactionNumber, COALESCE(r.Id, 0) AS ReceiptId, COALESCE(r.ReceiptNumber, '') AS ReceiptNumber, " &
                        "t.TransactionDate, t.CustomerName, t.PaymentMethod, t.SubTotal, t.DiscountAmount, t.VatAmount, t.TotalAmount, t.IsVoided, t.RowVersion, " &
                        "EXISTS (SELECT 1 FROM Pos_SalesReturns sr WHERE sr.OriginalTransactionId = t.Id) AS HasReturns " &
                        "FROM Pos_SalesTransactions t " &
                        "LEFT JOIN Pos_OfficialReceipts r ON r.TransactionId = t.Id " &
                        $"{whereSql} " &
                        "ORDER BY t.TransactionDate DESC, t.Id DESC LIMIT @limPlusOne;"
                    cmd.Parameters.AddWithValue("@limPlusOne", pageSize + 1)

                    Dim rows As New List(Of TransactionSummaryRow)()
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New TransactionSummaryRow() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .TransactionNumber = If(reader.GetNullableString("TransactionNumber"), String.Empty),
                                .ReceiptId = reader.GetInt32Safe("ReceiptId"),
                                .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                                .TransactionDate = reader.GetUtcDateTime("TransactionDate"),
                                .CustomerName = reader.GetNullableString("CustomerName"),
                                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                                .SubTotal = reader.GetDecimalSafe("SubTotal"),
                                .DiscountAmount = reader.GetDecimalSafe("DiscountAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .IsVoided = reader.GetBooleanSafe("IsVoided"),
                                .HasReturns = reader.GetBooleanSafe("HasReturns"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            })
                        End While
                    End Using

                    Dim hasMore As Boolean = rows.Count > pageSize
                    If hasMore Then
                        rows.RemoveAt(rows.Count - 1)
                    End If

                    Dim nextDate As DateTime? = Nothing
                    Dim nextId As Integer? = Nothing
                    If hasMore AndAlso rows.Count > 0 Then
                        Dim lastRow As TransactionSummaryRow = rows(rows.Count - 1)
                        nextDate = lastRow.TransactionDate
                        nextId = lastRow.Id
                    End If

                    Return New TransactionPageResult() With {
                        .Items = rows,
                        .HasMore = hasMore,
                        .NextCursorDateUtc = nextDate,
                        .NextCursorId = nextId
                    }
                End Using
            End Using
        End Function

        Public Async Function GetTransactionDetailAsync(
            transactionId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of (Transaction As SalesTransaction, Receipt As OfficialReceipt, Returns As IReadOnlyList(Of SalesReturn))) Implements IPosCatalogAndSalesStore.GetTransactionDetailAsync

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Dim txRecord As SalesTransaction = Await ReadTransactionByIdAsync(conn, Nothing, transactionId, RowLockMode.None, ct).ConfigureAwait(False)
                If txRecord Is Nothing Then
                    Return (Nothing, Nothing, Array.Empty(Of SalesReturn)())
                End If

                txRecord.Lines = Await ReadTransactionLinesAsync(conn, Nothing, transactionId, RowLockMode.None, ct).ConfigureAwait(False)

                Dim receipt As OfficialReceipt = Nothing
                Using rCmd As MySqlCommand = conn.CreateCommand()
                    rCmd.CommandText =
                        "SELECT Id, TransactionId, ReceiptNumber, BusinessName, BusinessAddress, BusinessTIN, IssueDate, " &
                        "TotalAmount, VatAmount, IsVatRegistered, IntegrityHash, CreatedBy, CreatedAt " &
                        "FROM Pos_OfficialReceipts WHERE TransactionId = @txId LIMIT 1;"
                    rCmd.Parameters.AddWithValue("@txId", transactionId)
                    Using reader As MySqlDataReader = Await rCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            receipt = New OfficialReceipt() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .TransactionId = reader.GetInt32Safe("TransactionId"),
                                .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                                .BusinessName = If(reader.GetNullableString("BusinessName"), String.Empty),
                                .BusinessAddress = reader.GetNullableString("BusinessAddress"),
                                .BusinessTIN = reader.GetNullableString("BusinessTIN"),
                                .IssueDate = reader.GetUtcDateTime("IssueDate"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .VatAmount = reader.GetDecimalSafe("VatAmount"),
                                .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                                .IntegrityHash = If(reader.GetNullableString("IntegrityHash"), String.Empty),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            }
                        End If
                    End Using
                End Using

                Dim returns As New List(Of SalesReturn)()
                Using srCmd As MySqlCommand = conn.CreateCommand()
                    srCmd.CommandText =
                        "SELECT Id, OriginalTransactionId, ShiftId, ReturnDate, ProductId, ProductName, QuantityReturned, UnitPrice, RefundAmount, RefundPaymentMethod, GlCostRestored, Reason, IsRestocked, AuthorizedBy, CreatedBy, CreatedAt " &
                        "FROM Pos_SalesReturns WHERE OriginalTransactionId = @txId ORDER BY ReturnDate ASC, Id ASC;"
                    srCmd.Parameters.AddWithValue("@txId", transactionId)
                    Using reader As MySqlDataReader = Await srCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim refMethodRaw As Integer? = reader.GetNullableInt32("RefundPaymentMethod")
                            returns.Add(New SalesReturn() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .OriginalTransactionId = reader.GetInt32Safe("OriginalTransactionId"),
                                .ShiftId = reader.GetNullableInt32("ShiftId"),
                                .ReturnDate = reader.GetUtcDateTime("ReturnDate"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .QuantityReturned = reader.GetInt32Safe("QuantityReturned"),
                                .UnitPrice = reader.GetDecimalSafe("UnitPrice"),
                                .RefundAmount = reader.GetDecimalSafe("RefundAmount"),
                                .RefundPaymentMethod = If(refMethodRaw.HasValue, CType(refMethodRaw.Value, PaymentMethod?), CType(Nothing, PaymentMethod?)),
                                .GlCostRestored = reader.GetDecimalSafe("GlCostRestored"),
                                .Reason = If(reader.GetNullableString("Reason"), String.Empty),
                                .IsRestocked = reader.GetBooleanSafe("IsRestocked"),
                                .AuthorizedBy = If(reader.GetNullableString("AuthorizedBy"), String.Empty),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                End Using

                Return (txRecord, receipt, returns)
            End Using
        End Function

        Public Async Function GetTransactionByIdAsync(
            id As Integer,
            Optional tx As IPosTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of SalesTransaction) Implements IPosCatalogAndSalesStore.GetTransactionByIdAsync

            If tx Is Nothing Then
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Return Await ReadTransactionByIdAsync(conn, Nothing, id, RowLockMode.None, ct).ConfigureAwait(False)
                End Using
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadTransactionByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, id, lockMode, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetTransactionLinesLockedAsync(
            tx As IPosTransaction,
            transactionId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SalesTransactionLine)) Implements IPosCatalogAndSalesStore.GetTransactionLinesLockedAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Return Await ReadTransactionLinesAsync(mysqlTx.Connection, mysqlTx.Transaction, transactionId, RowLockMode.Share, ct).ConfigureAwait(False)
        End Function

        Public Async Function GetPriorReturnAndReversalTotalsAsync(
            tx As IPosTransaction,
            transactionId As Integer,
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PriorReturnAndReversalTotals) Implements IPosCatalogAndSalesStore.GetPriorReturnAndReversalTotalsAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim totals As New PriorReturnAndReversalTotals()

            Using srCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                srCmd.Transaction = mysqlTx.Transaction
                srCmd.CommandText =
                    "SELECT " &
                    "CAST(COALESCE(SUM(QuantityReturned), 0) AS SIGNED) AS ReturnedQty, " &
                    "CAST(COALESCE(SUM(CASE WHEN IsRestocked = 1 THEN QuantityReturned ELSE 0 END), 0) AS SIGNED) AS RestockedQty, " &
                    "COALESCE(SUM(RefundAmount), 0.0000) AS RefundedNet, " &
                    "COALESCE(SUM(GlCostRestored), 0.00) AS GlRestored " &
                    "FROM Pos_SalesReturns WHERE OriginalTransactionId = @txId AND ProductId = @pid LOCK IN SHARE MODE;"
                srCmd.Parameters.AddWithValue("@txId", transactionId)
                srCmd.Parameters.AddWithValue("@pid", productId)

                Using reader As MySqlDataReader = Await srCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        totals.PriorReturnedQty = reader.GetInt32Safe("ReturnedQty")
                        totals.PriorRestockedQty = reader.GetInt32Safe("RestockedQty")
                        totals.PriorRefundedNet = reader.GetDecimalSafe("RefundedNet")
                        totals.PriorGlCostRestored = reader.GetDecimalSafe("GlRestored")
                    End If
                End Using
            End Using

            Using revCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                revCmd.Transaction = mysqlTx.Transaction
                revCmd.CommandText =
                    "SELECT " &
                    "COALESCE(SUM(-GrossAmount), 0.0000) AS RevGross, " &
                    "COALESCE(SUM(-DiscountAmount), 0.0000) AS RevDiscount, " &
                    "COALESCE(SUM(-VatableAmount), 0.0000) AS RevVatable, " &
                    "COALESCE(SUM(-VatExemptAmount), 0.0000) AS RevExempt, " &
                    "COALESCE(SUM(-ZeroRatedAmount), 0.0000) AS RevZeroRated, " &
                    "COALESCE(SUM(-OutputVat), 0.0000) AS RevOutputVat " &
                    "FROM Acc_RevenueRecords " &
                    "WHERE SourceTransactionId = @txId AND ProductId = @pid AND QuantitySold < 0 AND SourceApp = 'VISTA.PointOfSale';"
                revCmd.Parameters.AddWithValue("@txId", transactionId)
                revCmd.Parameters.AddWithValue("@pid", productId)

                Using reader As MySqlDataReader = Await revCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        totals.PriorRevGross = reader.GetDecimalSafe("RevGross")
                        totals.PriorRevDiscount = reader.GetDecimalSafe("RevDiscount")
                        totals.PriorRevVatable = reader.GetDecimalSafe("RevVatable")
                        totals.PriorRevExempt = reader.GetDecimalSafe("RevExempt")
                        totals.PriorRevZeroRated = reader.GetDecimalSafe("RevZeroRated")
                        totals.PriorRevOutputVat = reader.GetDecimalSafe("RevOutputVat")
                    End If
                End Using
            End Using

            Return totals
        End Function

        Public Async Function HasAnyReturnsForTransactionAsync(
            tx As IPosTransaction,
            transactionId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.HasAnyReturnsForTransactionAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Pos_SalesReturns WHERE OriginalTransactionId = @txId LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@txId", transactionId)
                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
            End Using
        End Function

        Public Async Function GetSaleCogsForTransactionAsync(
            tx As IPosTransaction,
            transactionId As Integer,
            Optional productId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of SaleCogsRecord)) Implements IPosCatalogAndSalesStore.GetSaleCogsForTransactionAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim prodFilter As String = If(productId.HasValue, " AND ProductId = @pid", String.Empty)
                cmd.CommandText =
                    "SELECT Id, TransactionId, ProductId, BatchId, QuantityDeducted, UnitCost, Cogs, GlCostDeducted, DeductedAt, SourceApp, CreatedBy " &
                    $"FROM Inv_SaleCogs WHERE TransactionId = @txId{prodFilter} ORDER BY Id ASC LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@txId", transactionId)
                If productId.HasValue Then
                    cmd.Parameters.AddWithValue("@pid", productId.Value)
                End If

                Dim list As New List(Of SaleCogsRecord)()
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        list.Add(New SaleCogsRecord() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .TransactionId = reader.GetInt32Safe("TransactionId"),
                            .ProductId = reader.GetInt32Safe("ProductId"),
                            .BatchId = reader.GetInt32Safe("BatchId"),
                            .QuantityDeducted = reader.GetInt32Safe("QuantityDeducted"),
                            .UnitCost = reader.GetDecimalSafe("UnitCost"),
                            .Cogs = reader.GetDecimalSafe("Cogs"),
                            .GlCostDeducted = reader.GetDecimalSafe("GlCostDeducted"),
                            .DeductedAt = reader.GetUtcDateTime("DeductedAt"),
                            .SourceApp = If(reader.GetNullableString("SourceApp"), String.Empty),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty)
                        })
                    End While
                End Using
                Return list
            End Using
        End Function

        Public Async Function InsertSalesReturnAsync(
            tx As IPosTransaction,
            record As SalesReturn,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertSalesReturnAsync

            If record Is Nothing Then Throw New ArgumentNullException(NameOf(record))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Pos_SalesReturns " &
                    "(OriginalTransactionId, ShiftId, ReturnDate, ProductId, ProductName, QuantityReturned, UnitPrice, RefundAmount, RefundPaymentMethod, GlCostRestored, Reason, IsRestocked, AuthorizedBy, CreatedBy, CreatedAt) " &
                    "VALUES (@origTxId, @shiftId, @retDate, @pid, @pName, @qty, @price, @refund, @refundMethod, @glRestored, @reason, @restock, @authBy, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@origTxId", record.OriginalTransactionId)
                cmd.Parameters.AddWithValue("@shiftId", PosStoreSqlHelper.ToDbValue(record.ShiftId))
                cmd.Parameters.AddWithValue("@retDate", PosDateNormalization.EnsureUtc(record.ReturnDate, NameOf(record.ReturnDate)))
                cmd.Parameters.AddWithValue("@pid", record.ProductId)
                cmd.Parameters.AddWithValue("@pName", record.ProductName)
                cmd.Parameters.AddWithValue("@qty", record.QuantityReturned)
                cmd.Parameters.AddWithValue("@price", record.UnitPrice)
                cmd.Parameters.AddWithValue("@refund", record.RefundAmount)
                cmd.Parameters.AddWithValue("@refundMethod", If(record.RefundPaymentMethod.HasValue, CObj(CInt(record.RefundPaymentMethod.Value)), DBNull.Value))
                cmd.Parameters.AddWithValue("@glRestored", record.GlCostRestored)
                cmd.Parameters.AddWithValue("@reason", record.Reason)
                cmd.Parameters.AddWithValue("@restock", If(record.IsRestocked, 1, 0))
                cmd.Parameters.AddWithValue("@authBy", record.AuthorizedBy)
                cmd.Parameters.AddWithValue("@createdBy", record.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", PosDateNormalization.EnsureUtc(record.CreatedAt, NameOf(record.CreatedAt)))
                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function MarkTransactionVoidedAsync(
            tx As IPosTransaction,
            transactionId As Integer,
            expectedRowVersion As ULong,
            voidReason As String,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.MarkTransactionVoidedAsync

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pos_SalesTransactions " &
                    "SET IsVoided = 1, VoidReason = @reason, ModifiedBy = @user, ModifiedAt = @now, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND IsVoided = 0;"
                cmd.Parameters.AddWithValue("@reason", voidReason)
                cmd.Parameters.AddWithValue("@user", user)
                cmd.Parameters.AddWithValue("@now", PosDateNormalization.EnsureUtc(utcNow, NameOf(utcNow)))
                cmd.Parameters.AddWithValue("@id", transactionId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertJournalEntryAsync(
            tx As IPosTransaction,
            draft As JournalPostingDraft,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPosCatalogAndSalesStore.InsertJournalEntryAsync

            If draft Is Nothing Then Throw New ArgumentNullException(NameOf(draft))
            If draft.Lines Is Nothing OrElse draft.Lines.Count < 2 OrElse draft.TotalDebit <> draft.TotalCredit Then
                Throw New InvalidOperationException("GL journal draft must contain at least two balanced lines.")
            End If

            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim fiscalYear As Integer = PosDateNormalization.ToManilaDateTime(draft.EntryDateUtc).Year
            Dim sourceApp As String = "VISTA.PointOfSale"
            Dim defaultPrefix As String = "JE-POS"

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
            Dim createdAtUtc As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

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
                    insLine.Parameters.AddWithValue("@memo", PosStoreSqlHelper.ToDbValue(line.LineMemo))
                    Await insLine.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next

            Return entryId
        End Function

        Public Async Function IsActiveAuthorizerAsync(
            tx As IPosTransaction,
            username As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPosCatalogAndSalesStore.IsActiveAuthorizerAsync

            If String.IsNullOrWhiteSpace(username) Then Return False
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Sys_UserAccounts " &
                    "WHERE Username = @username AND Role IN (1, 3) AND IsActive = 1 AND LastPasswordChangeAt IS NOT NULL " &
                    "AND (LockedUntil IS NULL OR LockedUntil <= @utcNow) " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@username", username.Trim())
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                Dim raw As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return raw IsNot Nothing AndAlso raw IsNot DBNull.Value
            End Using
        End Function

        Public Async Function GetPeriodSalesAndReturnsAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of (PaymentBuckets As IReadOnlyList(Of PaymentBreakdownDto), ReturnCount As Integer, ReturnValue As Decimal, TopProducts As IReadOnlyList(Of TopProductSalesDto))) Implements IPosCatalogAndSalesStore.GetPeriodSalesAndReturnsAsync

            Dim startNormalized As DateTime = PosDateNormalization.EnsureUtc(startUtc, NameOf(startUtc))
            Dim endNormalized As DateTime = PosDateNormalization.EnsureUtc(endUtcExclusive, NameOf(endUtcExclusive))

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Dim buckets As New List(Of PaymentBreakdownDto)()
                Using payCmd As MySqlCommand = conn.CreateCommand()
                    payCmd.CommandText =
                        "SELECT PaymentMethod, COUNT(*) AS TxCount, COALESCE(SUM(TotalAmount), 0.0000) AS TotalAmt " &
                        "FROM Pos_SalesTransactions " &
                        "WHERE IsVoided = 0 AND TransactionDate >= @startUtc AND TransactionDate < @endUtc " &
                        "GROUP BY PaymentMethod;"
                    payCmd.Parameters.AddWithValue("@startUtc", startNormalized)
                    payCmd.Parameters.AddWithValue("@endUtc", endNormalized)

                    Using reader As MySqlDataReader = Await payCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            buckets.Add(New PaymentBreakdownDto() With {
                                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                                .TransactionCount = reader.GetInt32Safe("TxCount"),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmt")
                            })
                        End While
                    End Using
                End Using

                Dim returnCount As Integer = 0
                Dim returnValue As Decimal = 0D
                Using retCmd As MySqlCommand = conn.CreateCommand()
                    retCmd.CommandText =
                        "SELECT COUNT(*) AS RetCount, COALESCE(SUM(r.RefundAmount), 0.0000) AS RetValue " &
                        "FROM Pos_SalesReturns r " &
                        "INNER JOIN Pos_SalesTransactions t ON r.OriginalTransactionId = t.Id " &
                        "WHERE t.IsVoided = 0 AND r.ReturnDate >= @startUtc AND r.ReturnDate < @endUtc;"
                    retCmd.Parameters.AddWithValue("@startUtc", startNormalized)
                    retCmd.Parameters.AddWithValue("@endUtc", endNormalized)

                    Using reader As MySqlDataReader = Await retCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            returnCount = reader.GetInt32Safe("RetCount")
                            returnValue = reader.GetDecimalSafe("RetValue")
                        End If
                    End Using
                End Using

                Dim topProducts As New List(Of TopProductSalesDto)()
                Using topCmd As MySqlCommand = conn.CreateCommand()
                    topCmd.CommandText =
                        "SELECT l.ProductId, l.ProductName, " &
                        "CAST(COALESCE(SUM(l.Quantity), 0) AS SIGNED) AS QtySold, " &
                        "COALESCE(SUM(l.LineTotal), 0.0000) AS TotalRev " &
                        "FROM Pos_SalesTransactionLines l " &
                        "INNER JOIN Pos_SalesTransactions t ON l.TransactionId = t.Id " &
                        "WHERE t.IsVoided = 0 AND t.TransactionDate >= @startUtc AND t.TransactionDate < @endUtc " &
                        "GROUP BY l.ProductId, l.ProductName " &
                        "ORDER BY QtySold DESC, TotalRev DESC, l.ProductId ASC " &
                        "LIMIT 5;"
                    topCmd.Parameters.AddWithValue("@startUtc", startNormalized)
                    topCmd.Parameters.AddWithValue("@endUtc", endNormalized)

                    Using reader As MySqlDataReader = Await topCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            topProducts.Add(New TopProductSalesDto() With {
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .QuantitySold = reader.GetInt32Safe("QtySold"),
                                .TotalRevenue = reader.GetDecimalSafe("TotalRev")
                            })
                        End While
                    End Using
                End Using

                Return (buckets, returnCount, returnValue, topProducts)
            End Using
        End Function

        Private Shared Async Function ReadTransactionByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            id As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of SalesTransaction)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, TransactionNumber, TerminalId, ShiftId, PaymentIntentId, TransactionDate, CustomerName, PaymentMethod, SubTotal, DiscountAmount, " &
                    "VatAmount, TotalAmount, AmountTendered, ChangeAmount, VatableSales, VatExemptSales, ZeroRatedSales, " &
                    "VatRateSnapshot, IsVatRegisteredSnapshot, IsVoided, VoidReason, CreditAccountId, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    $"FROM Pos_SalesTransactions WHERE Id = @id LIMIT 1{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@id", id)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return Nothing
                    End If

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

        Private Shared Async Function ReadTransactionLinesAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            transactionId As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of IReadOnlyList(Of SalesTransactionLine))

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, TransactionId, ProductId, ProductName, Quantity, UnitPrice, DiscountAmount, LineTotal, " &
                    "Treatment, VatableAmount, VatExemptAmount, ZeroRatedAmount, OutputVat, CreatedBy, CreatedAt " &
                    $"FROM Pos_SalesTransactionLines WHERE TransactionId = @txId ORDER BY Id ASC{PosStoreSqlHelper.LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@txId", transactionId)

                Dim lines As New List(Of SalesTransactionLine)()
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        lines.Add(New SalesTransactionLine() With {
                            .Id = reader.GetInt32Safe("Id"),
                            .TransactionId = reader.GetInt32Safe("TransactionId"),
                            .ProductId = reader.GetInt32Safe("ProductId"),
                            .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                            .Quantity = reader.GetInt32Safe("Quantity"),
                            .UnitPrice = reader.GetDecimalSafe("UnitPrice"),
                            .DiscountAmount = reader.GetDecimalSafe("DiscountAmount"),
                            .LineTotal = reader.GetDecimalSafe("LineTotal"),
                            .Treatment = CType(reader.GetInt32Safe("Treatment"), VatTreatment),
                            .VatableAmount = reader.GetDecimalSafe("VatableAmount"),
                            .VatExemptAmount = reader.GetDecimalSafe("VatExemptAmount"),
                            .ZeroRatedAmount = reader.GetDecimalSafe("ZeroRatedAmount"),
                            .OutputVat = reader.GetDecimalSafe("OutputVat"),
                            .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                            .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                        })
                    End While
                End Using
                Return lines
            End Using
        End Function

        Private Shared Function MapBatch(reader As MySqlDataReader) As StockBatchSnapshot
            Return New StockBatchSnapshot() With {
                .BatchId = reader.GetInt32Safe("Id"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .QuantityRemaining = reader.GetInt32Safe("QuantityRemaining"),
                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                .InitialGlCost = reader.GetDecimalSafe("InitialGlCost"),
                .RemainingGlCost = reader.GetDecimalSafe("RemainingGlCost"),
                .ReceiptDate = reader.GetUtcDateTime("ReceiptDate"),
                .ExpiryDate = reader.GetNullableUtcDateTime("ExpiryDate"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Public Async Function GetPeriodReferencesAsync(
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of DailySummaryReferenceRowDto)) Implements IPosCatalogAndSalesStore.GetPeriodReferencesAsync

            PosDateNormalization.EnsureUtc(startUtc, NameOf(startUtc))
            PosDateNormalization.EnsureUtc(endUtcExclusive, NameOf(endUtcExclusive))
            If limit <= 0 Then limit = 100

            Dim rows As New List(Of DailySummaryReferenceRowDto)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT st.TransactionNumber, COALESCE(r.ReceiptNumber, '') AS ReceiptNumber, " &
                        "st.PaymentMethod, COALESCE(pi.GatewayReferenceNumber, '') AS GatewayReferenceNumber, " &
                        "st.TotalAmount, st.TransactionDate AS OccurredAtUtc " &
                        "FROM Pos_SalesTransactions st " &
                        "LEFT JOIN Pos_OfficialReceipts r ON r.TransactionId = st.Id " &
                        "LEFT JOIN Pos_PaymentIntents pi ON pi.Id = st.PaymentIntentId " &
                        "WHERE st.IsVoided = 0 AND st.TransactionDate >= @startUtc AND st.TransactionDate < @endUtc " &
                        "ORDER BY st.TransactionDate DESC, st.Id DESC LIMIT @limit;"
                    cmd.Parameters.AddWithValue("@startUtc", startUtc)
                    cmd.Parameters.AddWithValue("@endUtc", endUtcExclusive)
                    cmd.Parameters.AddWithValue("@limit", limit)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            rows.Add(New DailySummaryReferenceRowDto() With {
                                .TransactionNumber = If(reader.GetNullableString("TransactionNumber"), String.Empty),
                                .ReceiptNumber = If(reader.GetNullableString("ReceiptNumber"), String.Empty),
                                .PaymentMethod = CType(reader.GetInt32Safe("PaymentMethod"), PaymentMethod),
                                .GatewayReferenceNumber = If(reader.GetNullableString("GatewayReferenceNumber"), String.Empty),
                                .TotalAmount = reader.GetDecimalSafe("TotalAmount"),
                                .OccurredAtUtc = reader.GetUtcDateTime("OccurredAtUtc")
                            })
                        End While
                    End Using
                End Using
            End Using

            Return rows
        End Function

        Public Async Function InsertActivityLogAsync(
            tx As IPosTransaction,
            entry As VISTA.Shared.Security.ActivityLogEntry,
            Optional ct As CancellationToken = Nothing) As Task Implements IPosCatalogAndSalesStore.InsertActivityLogAsync

            If entry Is Nothing Then Throw New ArgumentNullException(NameOf(entry))
            Dim mysqlTx As MySqlPosTransaction = PosStoreSqlHelper.UnwrapTransaction(tx)
            Await VISTA.Shared.Security.ActivityLogWriter.InsertInTransactionAsync(
                mysqlTx.Connection,
                mysqlTx.Transaction,
                entry,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
