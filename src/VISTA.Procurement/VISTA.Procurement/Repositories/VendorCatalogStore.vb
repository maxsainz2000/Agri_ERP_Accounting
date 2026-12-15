Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class VendorCatalogStore
        Implements IVendorCatalogStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetVendorsAsync(
            includeDeleted As Boolean,
            Optional searchTerm As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor)) Implements IVendorCatalogStore.GetVendorsAsync

            Dim results As New List(Of Vendor)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim whereClauses As New List(Of String)()
                    If Not includeDeleted Then
                        whereClauses.Add("IsDeleted = 0")
                    End If
                    If Not String.IsNullOrWhiteSpace(searchTerm) Then
                        whereClauses.Add("(Name LIKE @term OR ContactPerson LIKE @term OR Phone LIKE @term OR COALESCE(Email, '') LIKE @term)")
                        cmd.Parameters.AddWithValue("@term", $"%{searchTerm.Trim()}%")
                    End If

                    Dim whereSql As String = If(whereClauses.Count > 0, " WHERE " & String.Join(" AND ", whereClauses), String.Empty)
                    cmd.CommandText =
                        "SELECT Id, Name, ContactPerson, Phone, Email, Address, DefaultLeadTimeDays, TaxIdNumber, PaymentTermsDays, Notes, " &
                        "IsDeleted, DeletedBy, DeletedAt, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                        $"FROM Pur_Vendors{whereSql} ORDER BY IsDeleted ASC, Name ASC;"

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapVendor(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetVendorByIdAsync(
            id As Integer,
            Optional tx As IPurchasingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of Vendor) Implements IVendorCatalogStore.GetVendorByIdAsync

            Dim sql As String =
                "SELECT Id, Name, ContactPerson, Phone, Email, Address, DefaultLeadTimeDays, TaxIdNumber, PaymentTermsDays, Notes, " &
                "IsDeleted, DeletedBy, DeletedAt, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                $"FROM Pur_Vendors WHERE Id = @id LIMIT 1{LockClause(lockMode)};"

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", id)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVendor(reader)
                        End If
                    End Using
                End Using
                Return Nothing
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", id)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVendor(reader)
                        End If
                    End Using
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function HasOpenPurchaseOrdersAsync(
            tx As IPurchasingTransaction,
            vendorId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasOpenPurchaseOrdersAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Pur_PurchaseOrders WHERE VendorId = @vendorId AND IsDeleted = 0 AND Status IN (1, 2, 3, 4) LIMIT 1;"
                cmd.Parameters.AddWithValue("@vendorId", vendorId)
                Dim scalar As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value
            End Using
        End Function

        Public Async Function HasUnpaidPayablesAsync(
            tx As IPurchasingTransaction,
            vendorId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasUnpaidPayablesAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT 1 FROM Pur_AccountsPayable WHERE VendorId = @vendorId AND IsPaid = 0 LIMIT 1;"
                cmd.Parameters.AddWithValue("@vendorId", vendorId)
                Dim scalar As Object = Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False)
                Return scalar IsNot Nothing AndAlso scalar IsNot DBNull.Value
            End Using
        End Function

        Public Async Function InsertVendorAsync(
            tx As IPurchasingTransaction,
            vendor As Vendor,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertVendorAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pur_Vendors " &
                        "(Name, ContactPerson, Phone, Email, Address, DefaultLeadTimeDays, TaxIdNumber, PaymentTermsDays, Notes, IsDeleted, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@name, @contact, @phone, @email, @address, @leadDays, @tin, @termsDays, @notes, 0, @createdBy, @createdAt, 1); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@name", vendor.Name)
                    cmd.Parameters.AddWithValue("@contact", vendor.ContactPerson)
                    cmd.Parameters.AddWithValue("@phone", vendor.Phone)
                    cmd.Parameters.AddWithValue("@email", ToDbValue(vendor.Email))
                    cmd.Parameters.AddWithValue("@address", vendor.Address)
                    cmd.Parameters.AddWithValue("@leadDays", vendor.DefaultLeadTimeDays)
                    cmd.Parameters.AddWithValue("@tin", ToDbValue(vendor.TaxIdNumber))
                    cmd.Parameters.AddWithValue("@termsDays", vendor.PaymentTermsDays)
                    cmd.Parameters.AddWithValue("@notes", ToDbValue(vendor.Notes))
                    cmd.Parameters.AddWithValue("@createdBy", vendor.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", vendor.CreatedAt)
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException($"An active vendor named '{vendor.Name}' already exists.", ex)
            End Try
        End Function

        Public Async Function UpdateVendorAsync(
            tx As IPurchasingTransaction,
            vendor As Vendor,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateVendorAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "UPDATE Pur_Vendors " &
                        "SET Name = @name, ContactPerson = @contact, Phone = @phone, Email = @email, " &
                        "Address = @address, DefaultLeadTimeDays = @leadDays, TaxIdNumber = @tin, PaymentTermsDays = @termsDays, Notes = @notes, " &
                        "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                        "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0;"
                    cmd.Parameters.AddWithValue("@name", vendor.Name)
                    cmd.Parameters.AddWithValue("@contact", vendor.ContactPerson)
                    cmd.Parameters.AddWithValue("@phone", vendor.Phone)
                    cmd.Parameters.AddWithValue("@email", ToDbValue(vendor.Email))
                    cmd.Parameters.AddWithValue("@address", vendor.Address)
                    cmd.Parameters.AddWithValue("@leadDays", vendor.DefaultLeadTimeDays)
                    cmd.Parameters.AddWithValue("@tin", ToDbValue(vendor.TaxIdNumber))
                    cmd.Parameters.AddWithValue("@termsDays", vendor.PaymentTermsDays)
                    cmd.Parameters.AddWithValue("@notes", ToDbValue(vendor.Notes))
                    cmd.Parameters.AddWithValue("@modBy", ToDbValue(vendor.ModifiedBy))
                    cmd.Parameters.AddWithValue("@modAt", ToDbValue(vendor.ModifiedAt))
                    cmd.Parameters.AddWithValue("@id", vendor.Id)
                    cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                    Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException($"An active vendor named '{vendor.Name}' already exists.", ex)
            End Try
        End Function

        Public Async Function SoftDeleteVendorAsync(
            tx As IPurchasingTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            deletedBy As String,
            deletedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteVendorAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_Vendors " &
                    "SET IsDeleted = 1, DeletedBy = @deletedBy, DeletedAt = @deletedAt, " &
                    "ModifiedBy = @deletedBy, ModifiedAt = @deletedAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0;"
                cmd.Parameters.AddWithValue("@deletedBy", deletedBy)
                cmd.Parameters.AddWithValue("@deletedAt", deletedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RestoreVendorAsync(
            tx As IPurchasingTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreVendorAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "UPDATE Pur_Vendors " &
                        "SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, " &
                        "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                        "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 1;"
                    cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                    cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                    cmd.Parameters.AddWithValue("@id", id)
                    cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                    Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException("Cannot restore vendor because another active vendor already uses this name.", ex)
            End Try
        End Function

        Public Async Function GetCatalogByVendorAsync(
            vendorId As Integer,
            includeDeleted As Boolean,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct)) Implements IVendorCatalogStore.GetCatalogByVendorAsync

            Dim results As New List(Of VendorProduct)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    Dim deletedFilter As String = If(includeDeleted, String.Empty, " AND vp.IsDeleted = 0")
                    cmd.CommandText =
                        "SELECT vp.Id, vp.VendorId, vp.ProductId, COALESCE(p.Sku, '') AS Sku, vp.ProductName, " &
                        "vp.LastUnitCost, vp.Notes, vp.IsDeleted, vp.DeletedBy, vp.DeletedAt, " &
                        "vp.CreatedBy, vp.CreatedAt, vp.ModifiedBy, vp.ModifiedAt, vp.RowVersion " &
                        "FROM Pur_VendorProducts vp " &
                        "LEFT JOIN Inv_Products p ON p.Id = vp.ProductId " &
                        $"WHERE vp.VendorId = @vendorId{deletedFilter} " &
                        "ORDER BY vp.IsDeleted ASC, vp.ProductName ASC, vp.Id DESC;"
                    cmd.Parameters.AddWithValue("@vendorId", vendorId)

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapVendorProduct(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetCatalogEntryByIdAsync(
            id As Integer,
            Optional tx As IPurchasingTransaction = Nothing,
            Optional lockMode As RowLockMode = RowLockMode.None,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetCatalogEntryByIdAsync

            Dim sql As String =
                "SELECT vp.Id, vp.VendorId, vp.ProductId, COALESCE(p.Sku, '') AS Sku, vp.ProductName, " &
                "vp.LastUnitCost, vp.Notes, vp.IsDeleted, vp.DeletedBy, vp.DeletedAt, " &
                "vp.CreatedBy, vp.CreatedAt, vp.ModifiedBy, vp.ModifiedAt, vp.RowVersion " &
                "FROM Pur_VendorProducts vp " &
                "LEFT JOIN Inv_Products p ON p.Id = vp.ProductId " &
                $"WHERE vp.Id = @id LIMIT 1{LockClause(lockMode)};"

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", id)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVendorProduct(reader)
                        End If
                    End Using
                End Using
                Return Nothing
            End If

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText = sql
                    cmd.Parameters.AddWithValue("@id", id)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            Return MapVendorProduct(reader)
                        End If
                    End Using
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function GetActiveCatalogEntryAsync(
            tx As IPurchasingTransaction,
            vendorId As Integer,
            productId As Integer,
            Optional lockMode As RowLockMode = RowLockMode.Share,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetActiveCatalogEntryAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "SELECT vp.Id, vp.VendorId, vp.ProductId, COALESCE(p.Sku, '') AS Sku, vp.ProductName, " &
                    "vp.LastUnitCost, vp.Notes, vp.IsDeleted, vp.DeletedBy, vp.DeletedAt, " &
                    "vp.CreatedBy, vp.CreatedAt, vp.ModifiedBy, vp.ModifiedAt, vp.RowVersion " &
                    "FROM Pur_VendorProducts vp " &
                    "LEFT JOIN Inv_Products p ON p.Id = vp.ProductId " &
                    $"WHERE vp.ActiveVendorId = @vendorId AND vp.ActiveProductId = @productId LIMIT 1{LockClause(lockMode)};"
                cmd.Parameters.AddWithValue("@vendorId", vendorId)
                cmd.Parameters.AddWithValue("@productId", productId)
                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                        Return MapVendorProduct(reader)
                    End If
                End Using
            End Using

            Return Nothing
        End Function

        Public Async Function GetActiveProductsLookupAsync(
            Optional tx As IPurchasingTransaction = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsLookupAsync

            Dim results As New List(Of ProductLookupDto)()
            Dim sql As String =
                "SELECT Id, Sku, Name, DefaultVatTreatment, RetailPrice, HasExpiry, Unit, MinimumThreshold, RowVersion " &
                "FROM Inv_Products WHERE IsDeleted = 0 AND IsActive = 1 ORDER BY Name ASC;"

            If tx IsNot Nothing Then
                Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText = sql
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            results.Add(MapProductLookup(reader))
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
                            results.Add(MapProductLookup(reader))
                        End While
                    End Using
                End Using
            End Using

            Return results
        End Function

        Public Async Function GetActiveProductsByIdsAsync(
            tx As IPurchasingTransaction,
            sortedProductIds As IReadOnlyList(Of Integer),
            Optional lockMode As RowLockMode = RowLockMode.Share,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsByIdsAsync

            Dim map As New Dictionary(Of Integer, ProductLookupDto)()
            If sortedProductIds Is Nothing OrElse sortedProductIds.Count = 0 Then
                Return map
            End If

            Dim distinctSorted As List(Of Integer) = sortedProductIds.Distinct().OrderBy(Function(x) x).ToList()
            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)

            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                Dim paramNames As New List(Of String)(distinctSorted.Count)
                For i As Integer = 0 To distinctSorted.Count - 1
                    Dim pName As String = $"@p{i}"
                    paramNames.Add(pName)
                    cmd.Parameters.AddWithValue(pName, distinctSorted(i))
                Next

                cmd.CommandText =
                    "SELECT Id, Sku, Name, DefaultVatTreatment, RetailPrice, HasExpiry, Unit, MinimumThreshold, RowVersion " &
                    $"FROM Inv_Products WHERE Id IN ({String.Join(", ", paramNames)}) AND IsDeleted = 0 AND IsActive = 1 " &
                    $"ORDER BY Id ASC{LockClause(lockMode)};"

                Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                    While Await reader.ReadAsync(ct).ConfigureAwait(False)
                        Dim dto As ProductLookupDto = MapProductLookup(reader)
                        map(dto.Id) = dto
                    End While
                End Using
            End Using

            Return map
        End Function

        Public Async Function InsertCatalogEntryAsync(
            tx As IPurchasingTransaction,
            entry As VendorProduct,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertCatalogEntryAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pur_VendorProducts " &
                        "(VendorId, ProductId, ProductName, LastUnitCost, Notes, IsDeleted, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@vendorId, @productId, @productName, @lastUnitCost, @notes, 0, @createdBy, @createdAt, 1); " &
                        "SELECT LAST_INSERT_ID();"
                    cmd.Parameters.AddWithValue("@vendorId", entry.VendorId)
                    cmd.Parameters.AddWithValue("@productId", entry.ProductId)
                    cmd.Parameters.AddWithValue("@productName", entry.ProductName)
                    cmd.Parameters.AddWithValue("@lastUnitCost", entry.LastUnitCost)
                    cmd.Parameters.AddWithValue("@notes", ToDbValue(entry.Notes))
                    cmd.Parameters.AddWithValue("@createdBy", entry.CreatedBy)
                    cmd.Parameters.AddWithValue("@createdAt", entry.CreatedAt)
                    Return Convert.ToInt32(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException("This product is already active in the selected vendor's catalog.", ex)
            End Try
        End Function

        Public Async Function UpdateCatalogEntryAsync(
            tx As IPurchasingTransaction,
            id As Integer,
            lastUnitCost As Decimal,
            notes As String,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateCatalogEntryAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_VendorProducts " &
                    "SET LastUnitCost = @lastUnitCost, Notes = @notes, " &
                    "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0;"
                cmd.Parameters.AddWithValue("@lastUnitCost", lastUnitCost)
                cmd.Parameters.AddWithValue("@notes", ToDbValue(notes))
                cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function SoftDeleteCatalogEntryAsync(
            tx As IPurchasingTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            deletedBy As String,
            deletedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteCatalogEntryAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                cmd.Transaction = mysqlTx.Transaction
                cmd.CommandText =
                    "UPDATE Pur_VendorProducts " &
                    "SET IsDeleted = 1, DeletedBy = @deletedBy, DeletedAt = @deletedAt, " &
                    "ModifiedBy = @deletedBy, ModifiedAt = @deletedAt, RowVersion = RowVersion + 1 " &
                    "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 0;"
                cmd.Parameters.AddWithValue("@deletedBy", deletedBy)
                cmd.Parameters.AddWithValue("@deletedAt", deletedAtUtc)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
            End Using
        End Function

        Public Async Function RestoreCatalogEntryAsync(
            tx As IPurchasingTransaction,
            id As Integer,
            expectedRowVersion As ULong,
            modifiedBy As String,
            modifiedAtUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreCatalogEntryAsync

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            Try
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "UPDATE Pur_VendorProducts " &
                        "SET IsDeleted = 0, DeletedBy = NULL, DeletedAt = NULL, " &
                        "ModifiedBy = @modBy, ModifiedAt = @modAt, RowVersion = RowVersion + 1 " &
                        "WHERE Id = @id AND RowVersion = @expectedRowVersion AND IsDeleted = 1;"
                    cmd.Parameters.AddWithValue("@modBy", modifiedBy)
                    cmd.Parameters.AddWithValue("@modAt", modifiedAtUtc)
                    cmd.Parameters.AddWithValue("@id", id)
                    cmd.Parameters.AddWithValue("@expectedRowVersion", expectedRowVersion)
                    Return Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                Throw New InvalidOperationException("Cannot restore catalog item because an active entry already exists for this vendor and product.", ex)
            End Try
        End Function

        Public Async Function UpsertActiveCatalogCostsAsync(
            tx As IPurchasingTransaction,
            vendorId As Integer,
            items As IReadOnlyList(Of CatalogIntakeUpsertItem),
            user As String,
            utcNow As DateTime,
            Optional ct As CancellationToken = Nothing) As Task Implements IVendorCatalogStore.UpsertActiveCatalogCostsAsync

            If items Is Nothing OrElse items.Count = 0 Then
                Return
            End If

            Dim mysqlTx As MySqlPurchasingTransaction = UnwrapTransaction(tx)
            For Each item As CatalogIntakeUpsertItem In items.OrderBy(Function(x) x.ProductId)
                Using cmd As MySqlCommand = mysqlTx.Connection.CreateCommand()
                    cmd.Transaction = mysqlTx.Transaction
                    cmd.CommandText =
                        "INSERT INTO Pur_VendorProducts " &
                        "(VendorId, ProductId, ProductName, LastUnitCost, Notes, IsDeleted, CreatedBy, CreatedAt, RowVersion) " &
                        "VALUES (@vendorId, @productId, @productName, @lastUnitCost, NULL, 0, @user, @utcNow, 1) " &
                        "ON DUPLICATE KEY UPDATE " &
                        "LastUnitCost = VALUES(LastUnitCost), " &
                        "ProductName = VALUES(ProductName), " &
                        "ModifiedBy = VALUES(CreatedBy), " &
                        "ModifiedAt = VALUES(CreatedAt), " &
                        "RowVersion = RowVersion + 1;"
                    cmd.Parameters.AddWithValue("@vendorId", vendorId)
                    cmd.Parameters.AddWithValue("@productId", item.ProductId)
                    cmd.Parameters.AddWithValue("@productName", item.ProductName)
                    cmd.Parameters.AddWithValue("@lastUnitCost", item.LastUnitCost)
                    cmd.Parameters.AddWithValue("@user", user)
                    cmd.Parameters.AddWithValue("@utcNow", utcNow)
                    Await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(False)
                End Using
            Next
        End Function

        Private Shared Function MapVendor(reader As MySqlDataReader) As Vendor
            Return New Vendor() With {
                .Id = reader.GetInt32Safe("Id"),
                .Name = If(reader.GetNullableString("Name"), String.Empty),
                .ContactPerson = If(reader.GetNullableString("ContactPerson"), String.Empty),
                .Phone = If(reader.GetNullableString("Phone"), String.Empty),
                .Email = reader.GetNullableString("Email"),
                .Address = If(reader.GetNullableString("Address"), String.Empty),
                .DefaultLeadTimeDays = reader.GetInt32Safe("DefaultLeadTimeDays"),
                .TaxIdNumber = reader.GetNullableString("TaxIdNumber"),
                .PaymentTermsDays = reader.GetInt32Safe("PaymentTermsDays"),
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

        Private Shared Function MapVendorProduct(reader As MySqlDataReader) As VendorProduct
            Return New VendorProduct() With {
                .Id = reader.GetInt32Safe("Id"),
                .VendorId = reader.GetInt32Safe("VendorId"),
                .ProductId = reader.GetInt32Safe("ProductId"),
                .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                .LastUnitCost = reader.GetDecimalSafe("LastUnitCost"),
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

        Private Shared Function MapProductLookup(reader As MySqlDataReader) As ProductLookupDto
            Return New ProductLookupDto() With {
                .Id = reader.GetInt32Safe("Id"),
                .Sku = If(reader.GetNullableString("Sku"), String.Empty),
                .Name = If(reader.GetNullableString("Name"), String.Empty),
                .DefaultVatTreatment = CType(reader.GetInt32Safe("DefaultVatTreatment"), VatTreatment),
                .RetailPrice = reader.GetDecimalSafe("RetailPrice"),
                .HasExpiry = reader.GetBooleanSafe("HasExpiry"),
                .Unit = reader.GetNullableString("Unit"),
                .MinimumThreshold = reader.GetInt32Safe("MinimumThreshold"),
                .RowVersion = reader.GetUInt64Safe("RowVersion")
            }
        End Function
    End Class
End Namespace
