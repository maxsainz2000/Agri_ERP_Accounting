Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class VendorProductService
        Private ReadOnly _txRunner As IPurchasingTransactionRunner
        Private ReadOnly _catalogStore As IVendorCatalogStore

        Public Sub New(txRunner As IPurchasingTransactionRunner, catalogStore As IVendorCatalogStore)
            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
        End Sub

        Public Function GetByVendorAsync(
            vendorId As Integer,
            Optional includeDeleted As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct))

            ProcurementAccessGuard.AssertCanView()
            Return _catalogStore.GetCatalogByVendorAsync(vendorId, includeDeleted, ct)
        End Function

        Public Function GetActiveProductsLookupAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto))
            ProcurementAccessGuard.AssertCanView()
            Return _catalogStore.GetActiveProductsLookupAsync(Nothing, ct)
        End Function

        Public Function AddCatalogEntryAsync(
            vendorId As Integer,
            productId As Integer,
            lastUnitCost As Decimal,
            Optional notes As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)
            If lastUnitCost < 0.01D Then
                Throw New ArgumentOutOfRangeException(NameOf(lastUnitCost), "Catalog unit cost must be at least 0.01.")
            End If

            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(notes), Nothing, notes.Trim())
            Dim roundedCost As Decimal = Math.Round(lastUnitCost, 4, MidpointRounding.ToEven)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of VendorProduct)
                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(vendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException($"Active vendor {vendorId} was not found.")
                    End If

                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, New Integer() {productId}, RowLockMode.Share, txCt).ConfigureAwait(False)
                    Dim product As ProductLookupDto = Nothing
                    If Not products.TryGetValue(productId, product) Then
                        Throw New InvalidOperationException($"Active product {productId} was not found.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim entry As New VendorProduct() With {
                        .VendorId = vendorId,
                        .ProductId = productId,
                        .Sku = product.Sku,
                        .ProductName = product.Name,
                        .LastUnitCost = roundedCost,
                        .Notes = trimmedNotes,
                        .IsDeleted = False,
                        .CreatedBy = user,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    entry.Id = Await _catalogStore.InsertCatalogEntryAsync(tx, entry, txCt).ConfigureAwait(False)
                    Return entry
                End Function,
                ct)
        End Function

        Public Function UpdateCatalogEntryAsync(
            id As Integer,
            lastUnitCost As Decimal,
            notes As String,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)
            If lastUnitCost < 0.01D Then
                Throw New ArgumentOutOfRangeException(NameOf(lastUnitCost), "Catalog unit cost must be at least 0.01.")
            End If

            Dim trimmedNotes As String = If(String.IsNullOrWhiteSpace(notes), Nothing, notes.Trim())
            Dim roundedCost As Decimal = Math.Round(lastUnitCost, 4, MidpointRounding.ToEven)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of VendorProduct)
                    Dim existing As VendorProduct = Await _catalogStore.GetCatalogEntryByIdAsync(id, tx, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Catalog entry {id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_VendorProducts", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException("Archived catalog entries must be restored before editing.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim rows As Integer = Await _catalogStore.UpdateCatalogEntryAsync(
                        tx, id, roundedCost, trimmedNotes, expectedRowVersion, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_VendorProducts", id.ToString())
                    End If

                    existing.LastUnitCost = roundedCost
                    existing.Notes = trimmedNotes
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function

        Public Function RemoveCatalogEntryAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task
                    Dim existing As VendorProduct = Await _catalogStore.GetCatalogEntryByIdAsync(id, tx, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Catalog entry {id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_VendorProducts", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException("Catalog entry is already archived.")
                    End If

                    Dim rows As Integer = Await _catalogStore.SoftDeleteCatalogEntryAsync(
                        tx, id, expectedRowVersion, SessionContext.CurrentUsername, ManilaBusinessClock.UtcNow(), txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_VendorProducts", id.ToString())
                    End If
                End Function,
                ct)
        End Function

        Public Function RestoreCatalogEntryAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of VendorProduct)
                    Dim existing As VendorProduct = Await _catalogStore.GetCatalogEntryByIdAsync(id, tx, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Catalog entry {id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_VendorProducts", id.ToString())
                    End If
                    If Not existing.IsDeleted Then
                        Throw New InvalidOperationException("Catalog entry is already active.")
                    End If

                    Dim vendor As Vendor = Await _catalogStore.GetVendorByIdAsync(existing.VendorId, tx, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If vendor Is Nothing OrElse vendor.IsDeleted Then
                        Throw New InvalidOperationException("Cannot restore catalog entry for an archived or missing vendor.")
                    End If

                    Dim products As IReadOnlyDictionary(Of Integer, ProductLookupDto) =
                        Await _catalogStore.GetActiveProductsByIdsAsync(tx, New Integer() {existing.ProductId}, RowLockMode.Share, txCt).ConfigureAwait(False)
                    If Not products.ContainsKey(existing.ProductId) Then
                        Throw New InvalidOperationException("Cannot restore catalog entry for an inactive or archived product.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim rows As Integer = Await _catalogStore.RestoreCatalogEntryAsync(
                        tx, id, expectedRowVersion, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_VendorProducts", id.ToString())
                    End If

                    existing.IsDeleted = False
                    existing.DeletedBy = Nothing
                    existing.DeletedAt = Nothing
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function
    End Class
End Namespace
