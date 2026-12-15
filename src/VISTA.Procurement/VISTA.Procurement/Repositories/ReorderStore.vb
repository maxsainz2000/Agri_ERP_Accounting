Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Runtime.ExceptionServices
Imports System.Threading
Imports MySqlConnector
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Data

Namespace Repositories
    Public NotInheritable Class ReorderStore
        Implements IReorderStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function ExecuteUnderReorderLockAsync(Of T)(
            lockName As String,
            timeoutSeconds As Integer,
            work As Func(Of CancellationToken, Task(Of T)),
            Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IReorderStore.ExecuteUnderReorderLockAsync

            If work Is Nothing Then Throw New ArgumentNullException(NameOf(work))

            Using lockConn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Dim acquired As Boolean = False
                Using lockCmd As MySqlCommand = lockConn.CreateCommand()
                    lockCmd.CommandText = "SELECT GET_LOCK(@lockName, @timeoutSeconds);"
                    lockCmd.Parameters.AddWithValue("@lockName", lockName)
                    lockCmd.Parameters.AddWithValue("@timeoutSeconds", timeoutSeconds)
                    Dim scalar As Object = Await lockCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                    acquired = scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value AndAlso Convert.ToInt32(scalar) = 1
                End Using

                If Not acquired Then
                    Throw New TimeoutException($"Could not acquire reorder generation lock '{lockName}' within {timeoutSeconds}s.")
                End If

                Dim captured As ExceptionDispatchInfo = Nothing
                Dim result As T = Nothing
                Try
                    result = Await work(ct).ConfigureAwait(False)
                Catch ex As Exception
                    captured = ExceptionDispatchInfo.Capture(ex)
                End Try

                Try
                    Using relCmd As MySqlCommand = lockConn.CreateCommand()
                        relCmd.CommandText = "SELECT RELEASE_LOCK(@lockName);"
                        relCmd.Parameters.AddWithValue("@lockName", lockName)
                        Await relCmd.ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(False)
                    End Using
                Catch
                End Try

                If captured IsNot Nothing Then
                    captured.Throw()
                End If

                Return result
            End Using
        End Function

        Public Async Function GetCurrentStockLevelsAsync(
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CurrentStockDto)) Implements IReorderStore.GetCurrentStockLevelsAsync

            Dim results As New List(Of CurrentStockDto)()
            Dim sql As String =
                "SELECT ProductId, ProductName, MinimumThreshold, CurrentQuantity, IsBelowThreshold " &
                "FROM v_CurrentStock ORDER BY ProductName ASC;"

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapCurrentStock(reader))
                        End While
                    End Using
                End Using
                Return results
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapCurrentStock(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetAllReorderConfigsByProductAsync(
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderConfig)) Implements IReorderStore.GetAllReorderConfigsByProductAsync

            Dim map As New Dictionary(Of Integer, ReorderConfig)()
            Dim sql As String =
                "SELECT c.Id, c.ProductId, c.ProductName, c.PreferredVendorId, COALESCE(v.Name, '') AS PreferredVendorName, " &
                "c.MinimumThreshold, c.SafetyStock, c.DefaultOrderQuantity, c.LeadTimeDays, " &
                "c.IsSeasonalItem, c.SeasonalMultiplier, c.IsActive, " &
                "c.CreatedBy, c.CreatedAt, c.ModifiedBy, c.ModifiedAt, c.RowVersion " &
                "FROM Pur_ReorderConfigs c " &
                "LEFT JOIN Pur_Vendors v ON v.Id = c.PreferredVendorId AND v.IsDeleted = 0;"

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim cfg As ReorderConfig = MapReorderConfig(reader)
                            map(cfg.ProductId) = cfg
                        End While
                    End Using
                End Using
                Return map
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim cfg As ReorderConfig = MapReorderConfig(reader)
                            map(cfg.ProductId) = cfg
                        End While
                    End Using
                End Using
            End Using

            Return map
        End Function

        Public Async Function GetConfigurationGridRowsAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig)) Implements IReorderStore.GetConfigurationGridRowsAsync

            Dim results As New List(Of ReorderConfig)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT p.Id AS ProductId, p.Name AS ProductName, p.MinimumThreshold AS ProductMinThreshold, " &
                        "c.Id AS ConfigId, c.PreferredVendorId, v.Name AS PreferredVendorName, " &
                        "c.MinimumThreshold AS ConfigMinThreshold, c.SafetyStock, c.DefaultOrderQuantity, c.LeadTimeDays, " &
                        "c.IsSeasonalItem, c.SeasonalMultiplier, c.IsActive, c.RowVersion " &
                        "FROM Inv_Products p " &
                        "LEFT JOIN Pur_ReorderConfigs c ON c.ProductId = p.Id " &
                        "LEFT JOIN Pur_Vendors v ON v.Id = c.PreferredVendorId AND v.IsDeleted = 0 " &
                        "WHERE p.IsDeleted = 0 AND p.IsActive = 1 " &
                        "ORDER BY p.Name ASC;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim configId As Integer? = reader.GetNullableInt32("ConfigId")
                            If configId.HasValue Then
                                results.Add(New ReorderConfig() With {
                                    .Id = configId.Value,
                                    .ProductId = reader.GetInt32Safe("ProductId"),
                                    .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                    .PreferredVendorId = reader.GetNullableInt32("PreferredVendorId"),
                                    .PreferredVendorName = reader.GetNullableString("PreferredVendorName"),
                                    .MinimumThreshold = reader.GetInt32Safe("ConfigMinThreshold"),
                                    .SafetyStock = reader.GetInt32Safe("SafetyStock"),
                                    .DefaultOrderQuantity = reader.GetInt32Safe("DefaultOrderQuantity"),
                                    .LeadTimeDays = reader.GetInt32Safe("LeadTimeDays"),
                                    .IsSeasonalItem = reader.GetBooleanSafe("IsSeasonalItem"),
                                    .SeasonalMultiplier = reader.GetDecimalSafe("SeasonalMultiplier"),
                                    .IsActive = reader.GetBooleanSafe("IsActive"),
                                    .RowVersion = reader.GetUInt64Safe("RowVersion")
                                })
                            Else
                                results.Add(New ReorderConfig() With {
                                    .Id = 0,
                                    .ProductId = reader.GetInt32Safe("ProductId"),
                                    .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                    .PreferredVendorId = Nothing,
                                    .PreferredVendorName = Nothing,
                                    .MinimumThreshold = reader.GetInt32Safe("ProductMinThreshold"),
                                    .SafetyStock = 0,
                                    .DefaultOrderQuantity = 0,
                                    .LeadTimeDays = 0,
                                    .IsSeasonalItem = False,
                                    .SeasonalMultiplier = 1.0000D,
                                    .IsActive = True,
                                    .RowVersion = 0UL
                                })
                            End If
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetActiveCatalogVendorOptionsAsync(
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))) Implements IReorderStore.GetActiveCatalogVendorOptionsAsync

            Dim grouped As New Dictionary(Of Integer, List(Of CatalogVendorOptionDto))()
            Dim sql As String =
                "SELECT vp.ProductId, vp.VendorId, v.Name AS VendorName, v.DefaultLeadTimeDays, vp.LastUnitCost " &
                "FROM Pur_VendorProducts vp " &
                "INNER JOIN Pur_Vendors v ON v.Id = vp.VendorId " &
                "WHERE vp.IsDeleted = 0 AND v.IsDeleted = 0 AND vp.LastUnitCost > 0 " &
                "ORDER BY vp.ProductId ASC, vp.LastUnitCost ASC, vp.VendorId ASC;"

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            AddVendorOption(grouped, reader)
                        End While
                    End Using
                End Using
            Else
                Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                    Using cmd As MySqlCommand = conn.CreateCommand()
                        cmd.CommandText = sql
                        Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                            While Await reader.ReadAsync(ct).ConfigureAwait(False)
                                AddVendorOption(grouped, reader)
                            End While
                        End Using
                    End Using
                End Using
            End If

            Dim result As New Dictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))(grouped.Count)
            For Each kvp In grouped
                result(kvp.Key) = kvp.Value
            Next
            Return result
        End Function

        Public Async Function GetLatestSuggestionsByProductAsync(
            tx As IPurchasingTransaction,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion)) Implements IReorderStore.GetLatestSuggestionsByProductAsync

            Dim map As New Dictionary(Of Integer, ReorderSuggestion)()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT s.Id, s.ProductId, s.ProductName, s.CurrentStock, s.ReorderPoint, s.SuggestedQuantity, " &
                    "s.PreferredVendorId, s.PreferredVendorName, s.EstimatedLeadTimeDays, s.IsSeasonalAdjusted, " &
                    "s.Status, s.ConvertedToPOId, s.CreatedBy, s.CreatedAt, s.ModifiedBy, s.ModifiedAt " &
                    "FROM Pur_ReorderSuggestions s " &
                    "INNER JOIN (SELECT ProductId, MAX(Id) AS MaxId FROM Pur_ReorderSuggestions GROUP BY ProductId) latest " &
                    "ON latest.MaxId = s.Id;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim s As ReorderSuggestion = MapSuggestion(reader)
                        map(s.ProductId) = s
                    End While
                End Using
            End Using

            Return map
        End Function

        Public Async Function GetOpenConvertedPoIdsAsync(
            tx As IPurchasingTransaction,
            poIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IReorderStore.GetOpenConvertedPoIdsAsync

            Dim openIds As New HashSet(Of Integer)()
            If poIds Is Nothing OrElse poIds.Count = 0 Then
                Return openIds
            End If

            Dim distinctIds As List(Of Integer) = poIds.Distinct().ToList()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim paramNames As New List(Of String)(distinctIds.Count)
                For i As Integer = 0 To distinctIds.Count - 1
                    Dim pName As String = $"@p{i}"
                    paramNames.Add(pName)
                    cmd.Parameters.AddWithValue(pName, distinctIds(i))
                Next
                cmd.CommandText =
                    $"SELECT Id FROM Pur_PurchaseOrders WHERE Id IN ({String.Join(", ", paramNames)}) AND IsDeleted = 0 AND Status IN (1, 2);"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        openIds.Add(reader.GetInt32Safe("Id"))
                    End While
                End Using
            End Using

            Return openIds
        End Function

        Public Async Function GetSuggestionsAsync(
            Optional statusFilter As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsAsync

            Dim results As New List(Of ReorderSuggestion)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereSql As String = String.Empty
                    If Not String.IsNullOrWhiteSpace(statusFilter) AndAlso Not String.Equals(statusFilter, "All", StringComparison.OrdinalIgnoreCase) Then
                        whereSql = " WHERE Status = @status"
                        cmd.Parameters.AddWithValue("@status", statusFilter.Trim())
                    End If

                    cmd.CommandText =
                        "SELECT Id, ProductId, ProductName, CurrentStock, ReorderPoint, SuggestedQuantity, " &
                        "PreferredVendorId, PreferredVendorName, EstimatedLeadTimeDays, IsSeasonalAdjusted, " &
                        "Status, ConvertedToPOId, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt " &
                        $"FROM Pur_ReorderSuggestions{whereSql} " &
                        "ORDER BY FIELD(Status, 'Pending', 'Accepted', 'Dismissed'), CreatedAt DESC, Id DESC;"
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapSuggestion(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetSuggestionByIdForUpdateAsync(
            tx As IPurchasingTransaction,
            suggestionId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of ReorderSuggestion) Implements IReorderStore.GetSuggestionByIdForUpdateAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT Id, ProductId, ProductName, CurrentStock, ReorderPoint, SuggestedQuantity, " &
                    "PreferredVendorId, PreferredVendorName, EstimatedLeadTimeDays, IsSeasonalAdjusted, " &
                    "Status, ConvertedToPOId, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt " &
                    "FROM Pur_ReorderSuggestions WHERE Id = @id LIMIT 1 FOR UPDATE;"
                cmd.Parameters.AddWithValue("@id", suggestionId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return MapSuggestion(reader)
                    End If
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function InsertSuggestionsAsync(
            tx As IPurchasingTransaction,
            suggestions As IReadOnlyList(Of ReorderSuggestion),
            Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.InsertSuggestionsAsync

            If suggestions Is Nothing OrElse suggestions.Count = 0 Then
                Return
            End If

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            For Each s As ReorderSuggestion In suggestions
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pur_ReorderSuggestions " &
                        "(ProductId, ProductName, CurrentStock, ReorderPoint, SuggestedQuantity, PreferredVendorId, " &
                        "PreferredVendorName, EstimatedLeadTimeDays, IsSeasonalAdjusted, Status, ConvertedToPOId, CreatedBy, CreatedAt) " &
                        "VALUES (@productId, @productName, @currentStock, @reorderPoint, @suggestedQty, @prefVendorId, " &
                        "@prefVendorName, @leadDays, @isSeasonal, @status, @convertedPoId, @createdBy, @createdAt); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@productId", s.ProductId)
                    cmd.Parameters.AddWithValue("@productName", s.ProductName)
                    cmd.Parameters.AddWithValue("@currentStock", s.CurrentStock)
                    cmd.Parameters.AddWithValue("@reorderPoint", s.ReorderPoint)
                    cmd.Parameters.AddWithValue("@suggestedQty", s.SuggestedQuantity)
                    cmd.Parameters.AddWithValue("@prefVendorId", ToDbValue(s.PreferredVendorId))
                    cmd.Parameters.AddWithValue("@prefVendorName", ToDbValue(s.PreferredVendorName))
                    cmd.Parameters.AddWithValue("@leadDays", s.EstimatedLeadTimeDays)
                    cmd.Parameters.AddWithValue("@isSeasonal", If(s.IsSeasonalAdjusted, 1, 0))
                    cmd.Parameters.AddWithValue("@status", s.Status)
                    cmd.Parameters.AddWithValue("@convertedPoId", ToDbValue(s.ConvertedToPOId))
                    cmd.Parameters.AddWithValue("@createdBy", s.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", s.CreatedAt)
                    s.Id = Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Next
        End Function

        Public Async Function MarkSuggestionAcceptedAsync(
            tx As IPurchasingTransaction,
            suggestionId As Integer,
            convertedPoId As Integer,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionAcceptedAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_ReorderSuggestions " &
                    "SET Status = 'Accepted', ConvertedToPOId = @poId, ModifiedBy = @modBy, ModifiedAt = @modAt " &
                    "WHERE Id = @id AND Status = 'Pending';"
                cmd.Parameters.AddWithValue("@poId", convertedPoId)
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", suggestionId)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function MarkSuggestionDismissedAsync(
            tx As IPurchasingTransaction,
            suggestionId As Integer,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionDismissedAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_ReorderSuggestions " &
                    "SET Status = 'Dismissed', ModifiedBy = @modBy, ModifiedAt = @modAt " &
                    "WHERE Id = @id AND Status = 'Pending';"
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", suggestionId)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function UpsertReorderConfigAsync(
            tx As IPurchasingTransaction,
            config As ReorderConfig,
            expectedRowVersion As ULong?,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.UpsertReorderConfigAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            If config.Id <= 0 Then
                Try
                    Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                        cmd.Transaction = mysqlTx.Transaction
                        cmd.CommandText =
                            "INSERT INTO Pur_ReorderConfigs " &
                            "(ProductId, ProductName, PreferredVendorId, MinimumThreshold, SafetyStock, DefaultOrderQuantity, " &
                            "LeadTimeDays, IsSeasonalItem, SeasonalMultiplier, IsActive, CreatedBy, CreatedAt, RowVersion) " &
                            "VALUES (@productId, @productName, @prefVendorId, @minThr, @safetyStock, @orderQty, " &
                            "@leadDays, @isSeasonal, @multiplier, @isActive, @user, @utcNow, 1); " &
                            "SELECT LAST_INSERT_ID();"
                        cmd.Parameters.AddWithValue("@productId", config.ProductId)
                        cmd.Parameters.AddWithValue("@productName", config.ProductName)
                        cmd.Parameters.AddWithValue("@prefVendorId", ToDbValue(config.PreferredVendorId))
                        cmd.Parameters.AddWithValue("@minThr", config.MinimumThreshold)
                        cmd.Parameters.AddWithValue("@safetyStock", config.SafetyStock)
                        cmd.Parameters.AddWithValue("@orderQty", config.DefaultOrderQuantity)
                        cmd.Parameters.AddWithValue("@leadDays", config.LeadTimeDays)
                        cmd.Parameters.AddWithValue("@isSeasonal", If(config.IsSeasonalItem, 1, 0))
                        cmd.Parameters.AddWithValue("@multiplier", config.SeasonalMultiplier)
                        cmd.Parameters.AddWithValue("@isActive", If(config.IsActive, 1, 0))
                        cmd.Parameters.AddWithValue("@user", user)
                        cmd.Parameters.AddWithValue("@utcNow", utcNow)
                        config.Id = Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                        config.RowVersion = 1UL
                        Return 1
                    End Using
                Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                    Throw New ConcurrencyConflictException("Pur_ReorderConfigs", config.ProductId.ToString(), Nothing, ex)
                End Try
            End If

            Using updCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                updCmd.Transaction = mysqlTx.Transaction
                updCmd.CommandText =
                    "UPDATE Pur_ReorderConfigs " &
                    "SET ProductName = @productName, PreferredVendorId = @prefVendorId, MinimumThreshold = @minThr, " &
                    "SafetyStock = @safetyStock, DefaultOrderQuantity = @orderQty, LeadTimeDays = @leadDays, " &
                    "IsSeasonalItem = @isSeasonal, SeasonalMultiplier = @multiplier, IsActive = @isActive, " &
                    "ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                updCmd.Parameters.AddWithValue("@productName", config.ProductName)
                updCmd.Parameters.AddWithValue("@prefVendorId", ToDbValue(config.PreferredVendorId))
                updCmd.Parameters.AddWithValue("@minThr", config.MinimumThreshold)
                updCmd.Parameters.AddWithValue("@safetyStock", config.SafetyStock)
                updCmd.Parameters.AddWithValue("@orderQty", config.DefaultOrderQuantity)
                updCmd.Parameters.AddWithValue("@leadDays", config.LeadTimeDays)
                updCmd.Parameters.AddWithValue("@isSeasonal", If(config.IsSeasonalItem, 1, 0))
                updCmd.Parameters.AddWithValue("@multiplier", config.SeasonalMultiplier)
                updCmd.Parameters.AddWithValue("@isActive", If(config.IsActive, 1, 0))
                updCmd.Parameters.AddWithValue("@user", user)
                updCmd.Parameters.AddWithValue("@utcNow", utcNow)
                updCmd.Parameters.AddWithValue("@id", config.Id)
                updCmd.Parameters.AddWithValue("@expectedRowVersion", If(expectedRowVersion.HasValue, expectedRowVersion.Value, 0UL))
                Return Await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SyncProductMinimumThresholdAsync(
            tx As IPurchasingTransaction,
            productId As Integer,
            minimumThreshold As Integer,
            modifiedBy As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.SyncProductMinimumThresholdAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Dim currentProdMin As Integer? = Nothing
            Using selCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                selCmd.Transaction = mysqlTx.Transaction
                selCmd.CommandText = "SELECT MinimumThreshold FROM Inv_Products WHERE Id = @pid AND IsDeleted = 0 LIMIT 1 FOR UPDATE;"
                selCmd.Parameters.AddWithValue("@pid", productId)
                Dim scalar As Object = Await selCmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                If scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value Then
                    currentProdMin = Convert.ToInt32(scalar)
                End If
            End Using

            If currentProdMin.HasValue AndAlso currentProdMin.Value <> minimumThreshold Then
                Using updProd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    updProd.Transaction = mysqlTx.Transaction
                    updProd.CommandText =
                        "UPDATE Inv_Products SET MinimumThreshold = @minThr, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                        "WHERE Id = @pid AND IsDeleted = 0;"
                    updProd.Parameters.AddWithValue("@minThr", minimumThreshold)
                    updProd.Parameters.AddWithValue("@user", modifiedBy)
                    updProd.Parameters.AddWithValue("@utcNow", utcNow)
                    updProd.Parameters.AddWithValue("@pid", productId)
                    Await updProd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            End If

            Using updAlert As MySqlCommand = mysqlTx.Connection.CreateCommand()
                updAlert.Transaction = mysqlTx.Transaction
                updAlert.CommandText =
                    "UPDATE Inv_StockAlertConfigs SET MinimumThreshold = @minThr, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE ProductId = @pid AND MinimumThreshold <> @minThr;"
                updAlert.Parameters.AddWithValue("@minThr", minimumThreshold)
                updAlert.Parameters.AddWithValue("@user", modifiedBy)
                updAlert.Parameters.AddWithValue("@utcNow", utcNow)
                updAlert.Parameters.AddWithValue("@pid", productId)
                Await updAlert.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetNetPosSales30DaysAsync(
            windowStartUtc As DateTime,
            windowEndUtcExclusive As DateTime,
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetNetPosSales30DaysAsync

            Dim sql As String =
                "WITH sold AS (" &
                "    SELECT l.ProductId, SUM(l.Quantity) AS SoldQty " &
                "    FROM Pos_SalesTransactionLines l " &
                "    INNER JOIN Pos_SalesTransactions t ON t.Id = l.TransactionId " &
                "    WHERE t.TransactionDate >= @startUtc AND t.TransactionDate < @endUtc AND t.IsVoided = 0 " &
                "    GROUP BY l.ProductId" &
                "), returned AS (" &
                "    SELECT r.ProductId, SUM(r.QuantityReturned) AS ReturnedQty " &
                "    FROM Pos_SalesReturns r " &
                "    INNER JOIN Pos_SalesTransactions t ON t.Id = r.OriginalTransactionId " &
                "    WHERE r.ReturnDate >= @startUtc AND r.ReturnDate < @endUtc AND t.IsVoided = 0 " &
                "    GROUP BY r.ProductId" &
                ") " &
                "SELECT s.ProductId, CAST(GREATEST(0, COALESCE(s.SoldQty, 0) - COALESCE(r.ReturnedQty, 0)) AS SIGNED) AS NetSold " &
                "FROM sold s LEFT JOIN returned r ON r.ProductId = s.ProductId;"

            Dim result As New Dictionary(Of Integer, Integer)()
            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@startUtc", windowStartUtc)
                    cmd.Parameters.AddWithValue("@endUtc", windowEndUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result(reader.GetInt32Safe("ProductId")) = reader.GetInt32Safe("NetSold")
                        End While
                    End Using
                End Using
                Return result
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@startUtc", windowStartUtc)
                    cmd.Parameters.AddWithValue("@endUtc", windowEndUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result(reader.GetInt32Safe("ProductId")) = reader.GetInt32Safe("NetSold")
                        End While
                    End Using
                End Using
            End Using
            Return result
        End Function

        Public Async Function GetOnOrderQuantitiesByProductAsync(
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetOnOrderQuantitiesByProductAsync

            Dim sql As String =
                "SELECT l.ProductId, CAST(COALESCE(SUM(l.QuantityOrdered), 0) AS SIGNED) AS OnOrderQty " &
                "FROM Pur_PurchaseOrderLines l " &
                "INNER JOIN Pur_PurchaseOrders po ON po.Id = l.PurchaseOrderId " &
                "WHERE po.IsDeleted = 0 AND po.Status IN (1, 2) " &
                "GROUP BY l.ProductId;"
            Dim result As New Dictionary(Of Integer, Integer)()
            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result(reader.GetInt32Safe("ProductId")) = reader.GetInt32Safe("OnOrderQty")
                        End While
                    End Using
                End Using
                Return result
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result(reader.GetInt32Safe("ProductId")) = reader.GetInt32Safe("OnOrderQty")
                        End While
                    End Using
                End Using
            End Using
            Return result
        End Function

        Public Async Function GetExpiringStockByProductAsync(
            manilaTodayStartUtc As DateTime,
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))) Implements IReorderStore.GetExpiringStockByProductAsync

            Dim sql As String =
                "SELECT ProductId, QuantityRemaining, ExpiryDate " &
                "FROM Inv_StockBatches " &
                "WHERE QuantityRemaining > 0 AND ExpiryDate IS NOT NULL AND ExpiryDate >= @cutoffUtc;"
            Dim result As New List(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))()
            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@cutoffUtc", manilaTodayStartUtc)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add((reader.GetInt32Safe("ProductId"), reader.GetInt32Safe("QuantityRemaining"), reader.GetUtcDateTime("ExpiryDate")))
                        End While
                    End Using
                End Using
                Return result
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@cutoffUtc", manilaTodayStartUtc)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result.Add((reader.GetInt32Safe("ProductId"), reader.GetInt32Safe("QuantityRemaining"), reader.GetUtcDateTime("ExpiryDate")))
                        End While
                    End Using
                End Using
            End Using
            Return result
        End Function

        Public Async Function GetRestockRequestsAsync(
            Optional statusFilter As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsAsync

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
                        "ORDER BY CASE WHEN Status = 'Open' THEN 0 ELSE 1 END ASC, " &
                        "CASE Urgency WHEN 'Critical' THEN 0 WHEN 'High' THEN 1 ELSE 2 END ASC, RequestedAt DESC, Id DESC;"
                    If Not String.IsNullOrWhiteSpace(statusFilter) Then
                        cmd.Parameters.AddWithValue("@status", statusFilter.Trim())
                    End If
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapRestockRequest(reader))
                        End While
                    End Using
                End Using
            End Using
            Return results
        End Function

        Public Async Function GetRestockRequestsByIdsForUpdateAsync(
            tx As IPurchasingTransaction,
            requestIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsByIdsForUpdateAsync

            Dim results As New List(Of RestockRequest)()
            If requestIds Is Nothing OrElse requestIds.Count = 0 Then Return results

            Dim sortedIds As List(Of Integer) = requestIds.Distinct().OrderBy(Function(x) x).ToList()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim pNames As New List(Of String)(sortedIds.Count)
                For i As Integer = 0 To sortedIds.Count - 1
                    Dim pn As String = $"@r{i}"
                    pNames.Add(pn)
                    cmd.Parameters.AddWithValue(pn, sortedIds(i))
                Next
                cmd.CommandText =
                    "SELECT Id, ProductId, ProductName, RequestedQuantity, CurrentStockSnapshot, AvgDailySalesSnapshot, " &
                    "EstimatedDaysToStockout, Urgency, Reason, Status, ConvertedToPOId, RequestedBy, RequestedAt, " &
                    "ReviewedBy, ReviewedAt, ReviewNotes, RowVersion " &
                    $"FROM Pur_RestockRequests WHERE Id IN ({String.Join(", ", pNames)}) ORDER BY Id ASC FOR UPDATE;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        results.Add(MapRestockRequest(reader))
                    End While
                End Using
            End Using
            Return results
        End Function

        Public Async Function MarkRestockRequestsConvertedAsync(
            tx As IPurchasingTransaction,
            requestIds As IReadOnlyList(Of Integer),
            convertedPoId As Integer,
            reviewedBy As String,
            utcNow As DateTime,
            reviewNotes As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkRestockRequestsConvertedAsync

            If requestIds Is Nothing OrElse requestIds.Count = 0 Then Return 0
            Dim sortedIds As List(Of Integer) = requestIds.Distinct().OrderBy(Function(x) x).ToList()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim pNames As New List(Of String)(sortedIds.Count)
                For i As Integer = 0 To sortedIds.Count - 1
                    Dim pn As String = $"@r{i}"
                    pNames.Add(pn)
                    cmd.Parameters.AddWithValue(pn, sortedIds(i))
                Next
                cmd.CommandText =
                    "UPDATE Pur_RestockRequests " &
                    "SET Status = 'ConvertedToPO', ConvertedToPOId = @poId, ReviewedBy = @user, ReviewedAt = @utcNow, " &
                    "ReviewNotes = @notes, RowVersion = RowVersion + 1 " &
                    $"WHERE Id IN ({String.Join(", ", pNames)}) AND Status = 'Open';"
                cmd.Parameters.AddWithValue("@poId", convertedPoId)
                cmd.Parameters.AddWithValue("@user", reviewedBy)
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                cmd.Parameters.AddWithValue("@notes", ToDbValue(reviewNotes))
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function DismissRestockRequestAsync(
            tx As IPurchasingTransaction,
            requestId As Integer,
            expectedRowVersion As ULong,
            reviewedBy As String,
            utcNow As DateTime,
            reviewNotes As String,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.DismissRestockRequestAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_RestockRequests " &
                    "SET Status = 'Dismissed', ReviewedBy = @user, ReviewedAt = @utcNow, ReviewNotes = @notes, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @rv AND Status = 'Open';"
                cmd.Parameters.AddWithValue("@user", reviewedBy)
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                cmd.Parameters.AddWithValue("@notes", ToDbValue(reviewNotes))
                cmd.Parameters.AddWithValue("@id", requestId)
                cmd.Parameters.AddWithValue("@rv", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetSuggestionsByIdsForUpdateAsync(
            tx As IPurchasingTransaction,
            suggestionIds As IReadOnlyList(Of Integer),
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsByIdsForUpdateAsync

            Dim results As New List(Of ReorderSuggestion)()
            If suggestionIds Is Nothing OrElse suggestionIds.Count = 0 Then Return results

            Dim sortedIds As List(Of Integer) = suggestionIds.Distinct().OrderBy(Function(x) x).ToList()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim pNames As New List(Of String)(sortedIds.Count)
                For i As Integer = 0 To sortedIds.Count - 1
                    Dim pn As String = $"@s{i}"
                    pNames.Add(pn)
                    cmd.Parameters.AddWithValue(pn, sortedIds(i))
                Next
                cmd.CommandText =
                    "SELECT Id, ProductId, ProductName, CurrentStock, ReorderPoint, SuggestedQuantity, " &
                    "PreferredVendorId, PreferredVendorName, EstimatedLeadTimeDays, IsSeasonalAdjusted, Status, ConvertedToPOId, " &
                    "CreatedBy, CreatedAt, ModifiedBy, ModifiedAt " &
                    $"FROM Pur_ReorderSuggestions WHERE Id IN ({String.Join(", ", pNames)}) ORDER BY Id ASC FOR UPDATE;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        results.Add(MapSuggestion(reader))
                    End While
                End Using
            End Using
            Return results
        End Function

        Public Async Function MarkSuggestionsAcceptedAsync(
            tx As IPurchasingTransaction,
            suggestionIds As IReadOnlyList(Of Integer),
            convertedPoId As Integer,
            modifiedBy As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionsAcceptedAsync

            If suggestionIds Is Nothing OrElse suggestionIds.Count = 0 Then Return 0
            Dim sortedIds As List(Of Integer) = suggestionIds.Distinct().OrderBy(Function(x) x).ToList()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim pNames As New List(Of String)(sortedIds.Count)
                For i As Integer = 0 To sortedIds.Count - 1
                    Dim pn As String = $"@s{i}"
                    pNames.Add(pn)
                    cmd.Parameters.AddWithValue(pn, sortedIds(i))
                Next
                cmd.CommandText =
                    "UPDATE Pur_ReorderSuggestions " &
                    "SET Status = 'Accepted', ConvertedToPOId = @poId, ModifiedBy = @user, ModifiedAt = @utcNow " &
                    $"WHERE Id IN ({String.Join(", ", pNames)}) AND Status = 'Pending';"
                cmd.Parameters.AddWithValue("@poId", convertedPoId)
                cmd.Parameters.AddWithValue("@user", modifiedBy)
                cmd.Parameters.AddWithValue("@utcNow", utcNow)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Function MapRestockRequest(reader As MySqlDataReader) As RestockRequest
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

        Private Shared Sub AddVendorOption(grouped As Dictionary(Of Integer, List(Of CatalogVendorOptionDto)), reader As MySqlDataReader)
            Dim productId As Integer = reader.GetInt32Safe("ProductId")
            Dim list As List(Of CatalogVendorOptionDto) = Nothing
            If Not grouped.TryGetValue(productId, list) Then
                list = New List(Of CatalogVendorOptionDto)()
                grouped(productId) = list
            End If

            list.Add(New CatalogVendorOptionDto() With {
                .ProductId = productId,
                .VendorId = reader.GetInt32Safe("VendorId"),
                .VendorName = If(reader.GetNullableString("VendorName"), String.Empty),
                .DefaultLeadTimeDays = reader.GetInt32Safe("DefaultLeadTimeDays"),
                .LastUnitCost = reader.GetDecimalSafe("LastUnitCost")
            })
        End Sub

        Private Shared Function MapCurrentStock(reader As MySqlDataReader) As CurrentStockDto
            Return New CurrentStockDto() With {
                .ProductId = reader.GetInt32Safe("ProductId"),
                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                .MinimumThreshold = reader.GetInt32Safe("MinimumThreshold"),
                .CurrentQuantity = reader.GetInt64Safe("CurrentQuantity"),
                .IsBelowThreshold = reader.GetBooleanSafe("IsBelowThreshold")
            }
        End Function

        Private Shared Function MapReorderConfig(reader As MySqlDataReader) As ReorderConfig
            Return New ReorderConfig() With {
                .Id = reader.GetInt32Safe("Id"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                .PreferredVendorId = reader.GetNullableInt32("PreferredVendorId"),
                .PreferredVendorName = reader.GetNullableString("PreferredVendorName"),
                .MinimumThreshold = reader.GetInt32Safe("MinimumThreshold"),
                .SafetyStock = reader.GetInt32Safe("SafetyStock"),
                .DefaultOrderQuantity = reader.GetInt32Safe("DefaultOrderQuantity"),
                .LeadTimeDays = reader.GetInt32Safe("LeadTimeDays"),
                .IsSeasonalItem = reader.GetBooleanSafe("IsSeasonalItem"),
                .SeasonalMultiplier = reader.GetDecimalSafe("SeasonalMultiplier"),
                .IsActive = reader.GetBooleanSafe("IsActive"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function

        Private Shared Function MapSuggestion(reader As MySqlDataReader) As ReorderSuggestion
            Return New ReorderSuggestion() With {
                .Id = reader.GetInt32Safe("Id"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                .CurrentStock = reader.GetInt32Safe("CurrentStock"),
                .ReorderPoint = reader.GetInt32Safe("ReorderPoint"),
                .SuggestedQuantity = reader.GetInt32Safe("SuggestedQuantity"),
                .PreferredVendorId = reader.GetNullableInt32("PreferredVendorId"),
                .PreferredVendorName = reader.GetNullableString("PreferredVendorName"),
                .EstimatedLeadTimeDays = reader.GetInt32Safe("EstimatedLeadTimeDays"),
                .IsSeasonalAdjusted = reader.GetBooleanSafe("IsSeasonalAdjusted"),
                .Status = If(reader.GetNullableString("Status"), String.Empty),
                .ConvertedToPOId = reader.GetNullableInt32("ConvertedToPOId"),
                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt")
            }
        End Function
    End Class
End Namespace
