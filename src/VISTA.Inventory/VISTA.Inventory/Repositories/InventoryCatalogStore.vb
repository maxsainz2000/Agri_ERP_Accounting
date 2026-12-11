Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class InventoryCatalogStore
        Implements IInventoryCatalogStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetCategoriesAsync(
            includeDeleted As Boolean,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory)) Implements IInventoryCatalogStore.GetCategoriesAsync

            Dim list As New List(Of ProductCategory)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT Id, Name, Description, IsDeleted, DeletedBy, DeletedAt, " &
                        "CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                        "FROM Inv_ProductCategories " &
                        If(includeDeleted, String.Empty, "WHERE IsDeleted = 0 ") &
                        "ORDER BY Name ASC, Id ASC;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapCategory(reader))
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetCategoryByIdAsync(
            id As Integer,
            Optional tx As IInventoryTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory) Implements IInventoryCatalogStore.GetCategoryByIdAsync

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadCategoryByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, id, lockMode, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadCategoryByIdAsync(conn, Nothing, id, RowLockMode.None, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadCategoryByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            id As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of ProductCategory)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT Id, Name, Description, IsDeleted, DeletedBy, DeletedAt, " &
                    "CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                    "FROM Inv_ProductCategories WHERE Id = @id LIMIT 1" &
                    InventoryStoreSqlHelper.LockClause(lockMode) & ";"
                cmd.Parameters.AddWithValue("@id", id)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return MapCategory(reader)
                    End If
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function HasNonDeletedProductsInCategoryAsync(
            tx As IInventoryTransaction,
            categoryId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasNonDeletedProductsInCategoryAsync

            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Inv_Products WHERE CategoryId = @categoryId AND IsDeleted = 0 LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@categoryId", categoryId)
                Dim res As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return res IsNot Nothing AndAlso res IsNot DBNull.Value
            End Using
        End Function

        Public Async Function InsertCategoryAsync(
            tx As IInventoryTransaction,
            category As ProductCategory,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertCategoryAsync

            If category Is Nothing Then Throw New ArgumentNullException(NameOf(category))
            InventoryDateNormalization.EnsureUtc(category.CreatedAt, NameOf(category.CreatedAt))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_ProductCategories (Name, Description, IsDeleted, CreatedBy, CreatedAt) " &
                    "VALUES (@name, @desc, 0, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@name", category.Name)
                cmd.Parameters.AddWithValue("@desc", InventoryStoreSqlHelper.ToDbValue(category.Description))
                cmd.Parameters.AddWithValue("@createdBy", category.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", category.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function UpdateCategoryAsync(
            tx As IInventoryTransaction,
            category As ProductCategory,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateCategoryAsync

            If category Is Nothing Then Throw New ArgumentNullException(NameOf(category))
            If category.ModifiedAt.HasValue Then
                InventoryDateNormalization.EnsureUtc(category.ModifiedAt.Value, NameOf(category.ModifiedAt))
            End If
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_ProductCategories " &
                    "SET Name = @name, Description = @desc, ModifiedBy = @modifiedBy, ModifiedAt = @modifiedAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@name", category.Name)
                cmd.Parameters.AddWithValue("@desc", InventoryStoreSqlHelper.ToDbValue(category.Description))
                cmd.Parameters.AddWithValue("@modifiedBy", InventoryStoreSqlHelper.ToDbValue(category.ModifiedBy))
                cmd.Parameters.AddWithValue("@modifiedAt", InventoryStoreSqlHelper.ToDbValue(category.ModifiedAt))
                cmd.Parameters.AddWithValue("@id", category.Id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SoftDeleteCategoryAsync(
            tx As IInventoryTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            deletedBy As String,
            deletedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteCategoryAsync

            InventoryDateNormalization.EnsureUtc(deletedAtUtc, NameOf(deletedAtUtc))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_ProductCategories " &
                    "SET IsDeleted = 1, DeletedBy = @user, DeletedAt = @utcNow, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@user", deletedBy)
                cmd.Parameters.AddWithValue("@utcNow", deletedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RestoreCategoryAsync(
            tx As IInventoryTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreCategoryAsync

            InventoryDateNormalization.EnsureUtc(modifiedAtUtc, NameOf(modifiedAtUtc))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_ProductCategories " &
                    "SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@user", modifiedBy)
                cmd.Parameters.AddWithValue("@utcNow", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetProductsAsync(
            includeDeleted As Boolean,
            Optional categoryId As Integer? = Nothing,
            Optional searchTerm As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product)) Implements IInventoryCatalogStore.GetProductsAsync

            Dim list As New List(Of Product)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereClauses As New List(Of String)()
                    If Not includeDeleted Then
                        whereClauses.Add("p.IsDeleted = 0")
                    End If
                    If categoryId.HasValue Then
                        whereClauses.Add("p.CategoryId = @categoryId")
                        cmd.Parameters.AddWithValue("@categoryId", categoryId.Value)
                    End If
                    If Not String.IsNullOrWhiteSpace(searchTerm) Then
                        whereClauses.Add("(p.Name LIKE @search OR p.Sku LIKE @search)")
                        cmd.Parameters.AddWithValue("@search", $"%{searchTerm.Trim()}%")
                    End If

                    Dim whereSql As String = If(whereClauses.Count > 0, "WHERE " & String.Join(" AND ", whereClauses) & " ", String.Empty)
                    cmd.CommandText =
                        "SELECT p.Id, p.Name, p.Sku, p.CategoryId, COALESCE(c.Name, '') AS CategoryName, " &
                        "p.Description, p.RetailPrice, p.Unit, p.HasExpiry, p.DefaultVatTreatment, " &
                        "p.MinimumThreshold, p.IsActive, p.IsDeleted, p.DeletedBy, p.DeletedAt, " &
                        "p.CreatedBy, p.CreatedAt, p.ModifiedBy, p.ModifiedAt, p.RowVersion " &
                        "FROM Inv_Products p " &
                        "LEFT JOIN Inv_ProductCategories c ON c.Id = p.CategoryId " &
                        whereSql &
                        "ORDER BY p.Name ASC, p.Id ASC;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(MapProduct(reader))
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetProductByIdAsync(
            id As Integer,
            Optional tx As IInventoryTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of Product) Implements IInventoryCatalogStore.GetProductByIdAsync

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadProductByIdAsync(mysqlTx.Connection, mysqlTx.Transaction, id, lockMode, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadProductByIdAsync(conn, Nothing, id, RowLockMode.None, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadProductByIdAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            id As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of Product)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT p.Id, p.Name, p.Sku, p.CategoryId, " &
                    "(SELECT c.Name FROM Inv_ProductCategories c WHERE c.Id = p.CategoryId LIMIT 1) AS CategoryName, " &
                    "p.Description, p.RetailPrice, p.Unit, p.HasExpiry, p.DefaultVatTreatment, " &
                    "p.MinimumThreshold, p.IsActive, p.IsDeleted, p.DeletedBy, p.DeletedAt, " &
                    "p.CreatedBy, p.CreatedAt, p.ModifiedBy, p.ModifiedAt, p.RowVersion " &
                    "FROM Inv_Products p WHERE p.Id = @id LIMIT 1" &
                    InventoryStoreSqlHelper.LockClause(lockMode) & ";"
                cmd.Parameters.AddWithValue("@id", id)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return MapProduct(reader)
                    End If
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function HasRemainingStockForProductAsync(
            tx As IInventoryTransaction,
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.HasRemainingStockForProductAsync

            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Inv_StockBatches WHERE ProductId = @productId AND QuantityRemaining > 0 LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@productId", productId)
                Dim res As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return res IsNot Nothing AndAlso res IsNot DBNull.Value
            End Using
        End Function

        Public Async Function InsertProductAsync(
            tx As IInventoryTransaction,
            product As Product,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.InsertProductAsync

            If product Is Nothing Then Throw New ArgumentNullException(NameOf(product))
            InventoryDateNormalization.EnsureUtc(product.CreatedAt, NameOf(product.CreatedAt))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_Products " &
                    "(Name, Sku, CategoryId, Description, RetailPrice, DefaultVatTreatment, Unit, HasExpiry, MinimumThreshold, IsActive, IsDeleted, CreatedBy, CreatedAt) " &
                    "VALUES (@name, @sku, @categoryId, @desc, @retailPrice, @vat, @unit, @hasExpiry, @minThr, @isActive, 0, @createdBy, @createdAt); " &
                    "SELECT LAST_INSERT_ID();"
                cmd.Parameters.AddWithValue("@name", product.Name)
                cmd.Parameters.AddWithValue("@sku", product.Sku)
                cmd.Parameters.AddWithValue("@categoryId", product.CategoryId)
                cmd.Parameters.AddWithValue("@desc", InventoryStoreSqlHelper.ToDbValue(product.Description))
                cmd.Parameters.AddWithValue("@retailPrice", product.RetailPrice)
                cmd.Parameters.AddWithValue("@vat", CInt(product.DefaultVatTreatment))
                cmd.Parameters.AddWithValue("@unit", product.Unit)
                cmd.Parameters.AddWithValue("@hasExpiry", If(product.HasExpiry, 1, 0))
                cmd.Parameters.AddWithValue("@minThr", product.MinimumThreshold)
                cmd.Parameters.AddWithValue("@isActive", If(product.IsActive, 1, 0))
                cmd.Parameters.AddWithValue("@createdBy", product.CreatedBy)
                cmd.Parameters.AddWithValue("@createdAt", product.CreatedAt)

                Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
            End Using
        End Function

        Public Async Function UpdateProductAsync(
            tx As IInventoryTransaction,
            product As Product,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpdateProductAsync

            If product Is Nothing Then Throw New ArgumentNullException(NameOf(product))
            If product.ModifiedAt.HasValue Then
                InventoryDateNormalization.EnsureUtc(product.ModifiedAt.Value, NameOf(product.ModifiedAt))
            End If
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_Products SET " &
                    "Name = @name, Sku = @sku, CategoryId = @categoryId, Description = @desc, " &
                    "RetailPrice = @retailPrice, DefaultVatTreatment = @vat, Unit = @unit, " &
                    "HasExpiry = @hasExpiry, MinimumThreshold = @minThr, IsActive = @isActive, " &
                    "ModifiedBy = @modifiedBy, ModifiedAt = @modifiedAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@name", product.Name)
                cmd.Parameters.AddWithValue("@sku", product.Sku)
                cmd.Parameters.AddWithValue("@categoryId", product.CategoryId)
                cmd.Parameters.AddWithValue("@desc", InventoryStoreSqlHelper.ToDbValue(product.Description))
                cmd.Parameters.AddWithValue("@retailPrice", product.RetailPrice)
                cmd.Parameters.AddWithValue("@vat", CInt(product.DefaultVatTreatment))
                cmd.Parameters.AddWithValue("@unit", product.Unit)
                cmd.Parameters.AddWithValue("@hasExpiry", If(product.HasExpiry, 1, 0))
                cmd.Parameters.AddWithValue("@minThr", product.MinimumThreshold)
                cmd.Parameters.AddWithValue("@isActive", If(product.IsActive, 1, 0))
                cmd.Parameters.AddWithValue("@modifiedBy", InventoryStoreSqlHelper.ToDbValue(product.ModifiedBy))
                cmd.Parameters.AddWithValue("@modifiedAt", InventoryStoreSqlHelper.ToDbValue(product.ModifiedAt))
                cmd.Parameters.AddWithValue("@id", product.Id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SoftDeleteProductAsync(
            tx As IInventoryTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            deletedBy As String,
            deletedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.SoftDeleteProductAsync

            InventoryDateNormalization.EnsureUtc(deletedAtUtc, NameOf(deletedAtUtc))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_Products " &
                    "SET IsDeleted = 1, DeletedBy = @user, DeletedAt = @utcNow, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@user", deletedBy)
                cmd.Parameters.AddWithValue("@utcNow", deletedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RestoreProductAsync(
            tx As IInventoryTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.RestoreProductAsync

            InventoryDateNormalization.EnsureUtc(modifiedAtUtc, NameOf(modifiedAtUtc))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_Products " &
                    "SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion;"
                cmd.Parameters.AddWithValue("@user", modifiedBy)
                cmd.Parameters.AddWithValue("@utcNow", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)

                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SyncExistingAlertConfigMinimumThresholdAsync(
            tx As IInventoryTransaction,
            productId As Integer,
            minimumThreshold As Integer,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.SyncExistingAlertConfigMinimumThresholdAsync

            InventoryDateNormalization.EnsureUtc(modifiedAtUtc, NameOf(modifiedAtUtc))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Inv_StockAlertConfigs " &
                    "SET MinimumThreshold = @minThr, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE ProductId = @productId;"
                cmd.Parameters.AddWithValue("@minThr", minimumThreshold)
                cmd.Parameters.AddWithValue("@user", modifiedBy)
                cmd.Parameters.AddWithValue("@utcNow", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@productId", productId)
                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function InsertProductPriceHistoryAsync(
            tx As IInventoryTransaction,
            productId As Integer,
            oldPrice As Decimal,
            newPrice As Decimal,
            changedBy As String,
            authorizedBy As String,
            reason As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task Implements IInventoryCatalogStore.InsertProductPriceHistoryAsync

            InventoryDateNormalization.EnsureUtc(utcNow, NameOf(utcNow))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "INSERT INTO Inv_ProductPriceHistory (ProductId, OldPrice, NewPrice, ChangedAt, ChangedBy, AuthorizedBy, Reason) " &
                    "VALUES (@productId, @oldPrice, @newPrice, @changedAt, @changedBy, @authorizedBy, @reason);"
                cmd.Parameters.AddWithValue("@productId", productId)
                cmd.Parameters.AddWithValue("@oldPrice", oldPrice)
                cmd.Parameters.AddWithValue("@newPrice", newPrice)
                cmd.Parameters.AddWithValue("@changedAt", utcNow)
                cmd.Parameters.AddWithValue("@changedBy", changedBy)
                cmd.Parameters.AddWithValue("@authorizedBy", InventoryStoreSqlHelper.ToDbValue(authorizedBy))
                cmd.Parameters.AddWithValue("@reason", InventoryStoreSqlHelper.ToDbValue(reason))
                Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function GetPriceHistoryAsync(
            Optional productId As Integer? = Nothing,
            Optional limit As Integer = 200,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry)) Implements IInventoryCatalogStore.GetPriceHistoryAsync

            Dim list As New List(Of ProductPriceHistoryEntry)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT h.Id, h.ProductId, COALESCE(p.Name, '') AS ProductName, " &
                        "h.OldPrice, h.NewPrice, h.ChangedAt, h.ChangedBy, h.AuthorizedBy, h.Reason " &
                        "FROM Inv_ProductPriceHistory h " &
                        "LEFT JOIN Inv_Products p ON p.Id = h.ProductId " &
                        If(productId.HasValue, "WHERE h.ProductId = @productId ", String.Empty) &
                        "ORDER BY h.ChangedAt DESC, h.Id DESC LIMIT @limit;"
                    If productId.HasValue Then
                        cmd.Parameters.AddWithValue("@productId", productId.Value)
                    End If
                    cmd.Parameters.AddWithValue("@limit", limit)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            list.Add(New ProductPriceHistoryEntry() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .OldPrice = reader.GetDecimalSafe("OldPrice"),
                                .NewPrice = reader.GetDecimalSafe("NewPrice"),
                                .ChangedAt = reader.GetUtcDateTime("ChangedAt"),
                                .ChangedBy = If(reader.GetNullableString("ChangedBy"), String.Empty),
                                .AuthorizedBy = reader.GetNullableString("AuthorizedBy"),
                                .Reason = If(reader.GetNullableString("Reason"), String.Empty)
                            })
                        End While
                    End Using
                End Using
            End Using

            Return list
        End Function

        Public Async Function GetVatConfigurationAsync(
            Optional tx As IInventoryTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IInventoryCatalogStore.GetVatConfigurationAsync

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadVatConfigAsync(mysqlTx.Connection, mysqlTx.Transaction, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadVatConfigAsync(conn, Nothing, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadVatConfigAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            ct As CancellationToken) As Task(Of VatConfigSnapshot)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText = "SELECT IsVatRegistered, VatRate FROM Pos_VatConfiguration WHERE Id = 1 LIMIT 1;"
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return New VatConfigSnapshot() With {
                            .IsVatRegistered = reader.GetBooleanSafe("IsVatRegistered"),
                            .VatRate = reader.GetDecimalSafe("VatRate")
                        }
                    End If
                End Using
            End Using

            Return New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.12D}
        End Function

        Public Async Function GetAlertConfigByProductIdAsync(
            productId As Integer,
            Optional tx As IInventoryTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig) Implements IInventoryCatalogStore.GetAlertConfigByProductIdAsync

            If tx IsNot Nothing Then
                Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)
                Return Await ReadAlertConfigAsync(mysqlTx.Connection, mysqlTx.Transaction, productId, lockMode, ct).ConfigureAwait(False)
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Return Await ReadAlertConfigAsync(conn, Nothing, productId, RowLockMode.None, ct).ConfigureAwait(False)
            End Using
        End Function

        Private Shared Async Function ReadAlertConfigAsync(
            conn As MySqlConnection,
            tx As MySqlTransaction,
            productId As Integer,
            lockMode As RowLockMode,
            ct As CancellationToken) As Task(Of StockAlertConfig)

            Using cmd As MySqlCommand = conn.CreateCommand()
                cmd.Transaction = tx
                cmd.CommandText =
                    "SELECT p.Id AS ProductId, p.Name AS ProductName, p.MinimumThreshold AS ProductMinimumThreshold, " &
                    "c.Id AS ConfigId, c.ExpiryAlertDays, c.IsAlertEnabled, c.CreatedBy, c.CreatedAt, c.ModifiedBy, c.ModifiedAt, c.RowVersion " &
                    "FROM Inv_Products p " &
                    "LEFT JOIN Inv_StockAlertConfigs c ON c.ProductId = p.Id " &
                    "WHERE p.Id = @productId AND p.IsDeleted = 0 LIMIT 1" &
                    InventoryStoreSqlHelper.LockClause(lockMode) & ";"
                cmd.Parameters.AddWithValue("@productId", productId)

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Not Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return Nothing
                    End If

                    Dim configId As Integer? = reader.GetNullableInt32("ConfigId")
                    If Not configId.HasValue Then
                        Return New StockAlertConfig() With {
                            .Id = 0,
                            .ProductId = reader.GetInt32Safe("ProductId"),
                            .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                            .ProductMinimumThreshold = reader.GetInt32Safe("ProductMinimumThreshold"),
                            .ExpiryAlertDays = 30,
                            .IsAlertEnabled = True,
                            .RowVersion = 0UL
                        }
                    End If

                    Return New StockAlertConfig() With {
                        .Id = configId.Value,
                        .ProductId = reader.GetInt32Safe("ProductId"),
                        .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                        .ProductMinimumThreshold = reader.GetInt32Safe("ProductMinimumThreshold"),
                        .ExpiryAlertDays = reader.GetInt32Safe("ExpiryAlertDays"),
                        .IsAlertEnabled = reader.GetBooleanSafe("IsAlertEnabled"),
                        .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                        .CreatedAt = If(reader.GetNullableUtcDateTime("CreatedAt"), DateTime.MinValue),
                        .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                        .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                        .RowVersion = reader.GetUInt64Safe("RowVersion")
                    }
                End Using
            End Using
        End Function

        Public Async Function UpsertAlertConfigAsync(
            tx As IInventoryTransaction,
            productId As Integer,
            expiryAlertDays As Integer,
            isAlertEnabled As Boolean,
            initialMinimumThreshold As Integer,
            expectedConfigRowVersion As ULong?,
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IInventoryCatalogStore.UpsertAlertConfigAsync

            InventoryDateNormalization.EnsureUtc(utcNow, NameOf(utcNow))
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            If Not expectedConfigRowVersion.HasValue OrElse expectedConfigRowVersion.Value = 0UL Then
                Try
                    Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                        cmd.Transaction = mysqlTx.Transaction
                        cmd.CommandText =
                            "INSERT INTO Inv_StockAlertConfigs " &
                            "(ProductId, MinimumThreshold, ExpiryAlertDays, IsAlertEnabled, CreatedBy, CreatedAt) " &
                            "VALUES (@productId, @minThr, @expiryDays, @enabled, @user, @utcNow);"
                        cmd.Parameters.AddWithValue("@productId", productId)
                        cmd.Parameters.AddWithValue("@minThr", initialMinimumThreshold)
                        cmd.Parameters.AddWithValue("@expiryDays", expiryAlertDays)
                        cmd.Parameters.AddWithValue("@enabled", If(isAlertEnabled, 1, 0))
                        cmd.Parameters.AddWithValue("@user", user)
                        cmd.Parameters.AddWithValue("@utcNow", utcNow)
                        Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                    End Using
                Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                    Throw New ConcurrencyConflictException("Inv_StockAlertConfigs", productId.ToString())
                End Try
            End If

            Using updCmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                updCmd.Transaction = mysqlTx.Transaction
                updCmd.CommandText =
                    "UPDATE Inv_StockAlertConfigs " &
                    "SET ExpiryAlertDays = @expiryDays, IsAlertEnabled = @enabled, ModifiedBy = @user, ModifiedAt = @utcNow, RowVersion = RowVersion + 1 " &
                    "WHERE ProductId = @productId AND RowVersion = @expectedRowVersion;"
                updCmd.Parameters.AddWithValue("@expiryDays", expiryAlertDays)
                updCmd.Parameters.AddWithValue("@enabled", If(isAlertEnabled, 1, 0))
                updCmd.Parameters.AddWithValue("@user", user)
                updCmd.Parameters.AddWithValue("@utcNow", utcNow)
                updCmd.Parameters.AddWithValue("@productId", productId)
                updCmd.Parameters.AddWithValue("@expectedRowVersion", expectedConfigRowVersion.Value)
                Return Await updCmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function IsActiveAuthorizerAsync(
            tx As IInventoryTransaction,
            username As String,
            Optional utcNow As DateTime? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IInventoryCatalogStore.IsActiveAuthorizerAsync

            If String.IsNullOrWhiteSpace(username) Then Return False
            Dim effectiveUtcNow As DateTime = If(
                utcNow.HasValue,
                InventoryDateNormalization.EnsureUtc(utcNow.Value, NameOf(utcNow)),
                ManilaBusinessClock.UtcNow())
            Dim mysqlTx = InventoryStoreSqlHelper.UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Sys_UserAccounts " &
                    "WHERE Username = @username AND Role IN (1, 3) AND IsActive = 1 " &
                    "AND LastPasswordChangeAt IS NOT NULL AND (LockedUntil IS NULL OR LockedUntil <= @utcNow) " &
                    "LIMIT 1 LOCK IN SHARE MODE;"
                cmd.Parameters.AddWithValue("@username", username.Trim())
                cmd.Parameters.AddWithValue("@utcNow", effectiveUtcNow)
                Dim res As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return res IsNot Nothing AndAlso res IsNot DBNull.Value
            End Using
        End Function

        Private Shared Function MapCategory(reader As MySqlDataReader) As ProductCategory
            Return New ProductCategory() With {
                .Id = reader.GetInt32Safe("Id"),
                .Name = If(reader.GetNullableString("Name"), String.Empty),
                .Description = If(reader.GetNullableString("Description"), String.Empty),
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

        Private Shared Function MapProduct(reader As MySqlDataReader) As Product
            Return New Product() With {
                .Id = reader.GetInt32Safe("Id"),
                .Name = If(reader.GetNullableString("Name"), String.Empty),
                .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                .CategoryId = reader.GetInt32Safe("CategoryId"),
                .CategoryName = If(reader.GetNullableString("CategoryName"), String.Empty),
                .Description = If(reader.GetNullableString("Description"), String.Empty),
                .RetailPrice = reader.GetDecimalSafe("RetailPrice"),
                .Unit = If(reader.GetNullableString("Unit"), String.Empty),
                .HasExpiry = reader.GetBooleanSafe("HasExpiry"),
                .DefaultVatTreatment = CType(reader.GetInt32Safe("DefaultVatTreatment"), VatTreatment),
                .MinimumThreshold = reader.GetInt32Safe("MinimumThreshold"),
                .IsActive = reader.GetBooleanSafe("IsActive"),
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
