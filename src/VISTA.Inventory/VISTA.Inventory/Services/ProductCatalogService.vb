Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class ProductCatalogService
        Private ReadOnly _txRunner As IInventoryTransactionRunner
        Private ReadOnly _catalogStore As IInventoryCatalogStore
        Private ReadOnly _operationsStore As IStockOperationsStore

        Public Sub New(
            txRunner As IInventoryTransactionRunner,
            catalogStore As IInventoryCatalogStore,
            operationsStore As IStockOperationsStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If operationsStore Is Nothing Then Throw New ArgumentNullException(NameOf(operationsStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
            _operationsStore = operationsStore
        End Sub

        Public Function GetCategoriesAsync(
            Optional includeDeleted As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductCategory))

            InventoryAccessGuard.AssertCanView()
            Return _catalogStore.GetCategoriesAsync(includeDeleted, ct)
        End Function

        Public Async Function CreateCategoryAsync(
            request As SaveCategoryRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim validated = ValidateCategoryRequest(request)

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of ProductCategory)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim cat As New ProductCategory() With {
                        .Name = validated.Name,
                        .Description = validated.Description,
                        .IsDeleted = False,
                        .CreatedBy = SessionContext.CurrentUsername,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    Try
                        cat.Id = Await _catalogStore.InsertCategoryAsync(tx, cat, attemptCt).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                        Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
                    End Try

                    Return cat
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function UpdateCategoryAsync(
            id As Integer,
            request As SaveCategoryRequest,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Valid category ID is required.", NameOf(id))
            Dim validated = ValidateCategoryRequest(request)

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of ProductCategory)
                    Dim existing As ProductCategory = Await _catalogStore.GetCategoryByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Category #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_ProductCategories", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Category '{existing.Name}' is archived and must be restored before editing.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    existing.Name = validated.Name
                    existing.Description = validated.Description
                    existing.ModifiedBy = SessionContext.CurrentUsername
                    existing.ModifiedAt = utcNow

                    Dim affected As Integer
                    Try
                        affected = Await _catalogStore.UpdateCategoryAsync(tx, existing, expectedRowVersion, attemptCt).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                        Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
                    End Try

                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_ProductCategories", id.ToString())
                    End If

                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function SoftDeleteCategoryAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Valid category ID is required.", NameOf(id))

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task
                    Dim existing As ProductCategory = Await _catalogStore.GetCategoryByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Category #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_ProductCategories", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Category '{existing.Name}' is already archived.")
                    End If

                    Dim hasChildren As Boolean = Await _catalogStore.HasNonDeletedProductsInCategoryAsync(tx, id, attemptCt).ConfigureAwait(False)
                    If hasChildren Then
                        Throw New InvalidOperationException($"Category '{existing.Name}' cannot be archived while active or inactive products still belong to it.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim affected As Integer = Await _catalogStore.SoftDeleteCategoryAsync(tx, id, expectedRowVersion, SessionContext.CurrentUsername, utcNow, attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_ProductCategories", id.ToString())
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function RestoreCategoryAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of ProductCategory)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Valid category ID is required.", NameOf(id))

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of ProductCategory)
                    Dim existing As ProductCategory = Await _catalogStore.GetCategoryByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Category #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_ProductCategories", id.ToString())
                    End If
                    If Not existing.IsDeleted Then
                        Throw New InvalidOperationException($"Category '{existing.Name}' is not archived.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim affected As Integer
                    Try
                        affected = Await _catalogStore.RestoreCategoryAsync(tx, id, expectedRowVersion, SessionContext.CurrentUsername, utcNow, attemptCt).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                        Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
                    End Try

                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_ProductCategories", id.ToString())
                    End If

                    existing.IsDeleted = False
                    existing.DeletedBy = Nothing
                    existing.DeletedAt = Nothing
                    existing.ModifiedBy = SessionContext.CurrentUsername
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Function GetProductsAsync(
            Optional includeDeleted As Boolean = False,
            Optional categoryId As Integer? = Nothing,
            Optional searchTerm As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Product))

            InventoryAccessGuard.AssertCanView()
            Return _catalogStore.GetProductsAsync(includeDeleted, categoryId, searchTerm, ct)
        End Function

        Public Async Function EvaluateRetailPriceMarginAsync(
            productId As Integer?,
            candidateRetailPrice As Decimal,
            defaultVatTreatment As VatTreatment,
            Optional ct As CancellationToken = Nothing) As Task(Of RetailMarginCheckResult)

            InventoryAccessGuard.AssertCanView()
            If candidateRetailPrice < 0.01D Then
                Throw New ArgumentException("Retail price must be at least 0.01.", NameOf(candidateRetailPrice))
            End If
            If Not System.Enum.IsDefined(GetType(VatTreatment), defaultVatTreatment) Then
                Throw New ArgumentException("Invalid VAT treatment.", NameOf(defaultVatTreatment))
            End If

            Dim vatConfig As VatConfigSnapshot = Await _catalogStore.GetVatConfigurationAsync(Nothing, ct).ConfigureAwait(False)
            Dim fifoCost As Decimal = 0D

            If productId.HasValue Then
                Dim existing As Product = Await _catalogStore.GetProductByIdAsync(productId.Value, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
                If existing Is Nothing OrElse existing.IsDeleted Then
                    Throw New InvalidOperationException($"Product #{productId.Value} was not found or is archived.")
                End If

                Dim batches As IReadOnlyList(Of StockBatch) = Await _operationsStore.GetBatchesForProductAsync(productId.Value, False, Nothing, RowLockMode.None, ct:=ct).ConfigureAwait(False)
                Dim valuation = StockValuationCalculator.ComputeValuation(batches, InventoryDateNormalization.GetManilaTodayStartUtc())
                fifoCost = valuation.FifoOldestUnitCost
            End If

            Return RetailPricingCalculator.EvaluateMargin(candidateRetailPrice, fifoCost, defaultVatTreatment, vatConfig)
        End Function

        Public Async Function CreateProductAsync(
            request As SaveProductRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Product)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim validated = ValidateProductRequest(request)

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of Product)
                    Dim cat As ProductCategory = Await _catalogStore.GetCategoryByIdAsync(validated.CategoryId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If cat Is Nothing OrElse cat.IsDeleted Then
                        Throw New InvalidOperationException($"Category #{validated.CategoryId} was not found or is archived.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim prod As New Product() With {
                        .Name = validated.Name,
                        .Sku = validated.Sku,
                        .CategoryId = validated.CategoryId,
                        .CategoryName = cat.Name,
                        .Description = validated.Description,
                        .RetailPrice = validated.RetailPrice,
                        .Unit = validated.Unit,
                        .HasExpiry = validated.HasExpiry,
                        .DefaultVatTreatment = validated.DefaultVatTreatment,
                        .MinimumThreshold = validated.MinimumThreshold,
                        .IsActive = validated.IsActive,
                        .IsDeleted = False,
                        .CreatedBy = SessionContext.CurrentUsername,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    Try
                        prod.Id = Await _catalogStore.InsertProductAsync(tx, prod, attemptCt).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex)
                        Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
                    End Try

                    Return prod
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function UpdateProductAsync(
            id As Integer,
            request As SaveProductRequest,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Product)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(id))
            Dim validated = ValidateProductRequest(request)

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of Product)
                    Dim cat As ProductCategory = Await _catalogStore.GetCategoryByIdAsync(validated.CategoryId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If cat Is Nothing OrElse cat.IsDeleted Then
                        Throw New InvalidOperationException($"Category #{validated.CategoryId} was not found or is archived.")
                    End If

                    Dim existing As Product = Await _catalogStore.GetProductByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Product #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_Products", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Product '{existing.Name}' is archived and must be restored before editing.")
                    End If

                    If existing.IsActive AndAlso Not validated.IsActive Then
                        Dim hasStock As Boolean = Await _catalogStore.HasRemainingStockForProductAsync(tx, id, attemptCt).ConfigureAwait(False)
                        If hasStock Then
                            Throw New InvalidOperationException($"Product '{existing.Name}' cannot be deactivated while remaining stock batches exist.")
                        End If
                    End If

                    Dim priceChanged As Boolean = (existing.RetailPrice <> validated.RetailPrice)
                    Dim effectiveAuthorizedBy As String = Nothing
                    Dim priceReason As String = String.Empty
                    Dim requiresAuthorizerLookup As Boolean = False

                    If priceChanged Then
                        priceReason = validated.PriceChangeReason
                        If String.IsNullOrWhiteSpace(priceReason) Then
                            Throw New ArgumentException("A reason is required when changing retail price.", NameOf(request))
                        End If

                        If SessionContext.CurrentRole = UserRole.Manager OrElse SessionContext.CurrentRole = UserRole.SuperAdmin Then
                            SessionWriteGuard.AssertHasPermission(PermissionCodes.INV_PRICE_OVERRIDE)
                            effectiveAuthorizedBy = SessionContext.CurrentUsername
                        Else
                            If String.IsNullOrWhiteSpace(validated.AuthorizedBy) Then
                                Throw New ArgumentException("Manager authorization is required for clerk retail price changes.", NameOf(request))
                            End If
                            effectiveAuthorizedBy = validated.AuthorizedBy.Trim()
                            requiresAuthorizerLookup = True
                        End If
                    End If

                    Dim oldPrice As Decimal = existing.RetailPrice
                    Dim minChanged As Boolean = (existing.MinimumThreshold <> validated.MinimumThreshold)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()

                    existing.Name = validated.Name
                    existing.Sku = validated.Sku
                    existing.CategoryId = validated.CategoryId
                    existing.CategoryName = cat.Name
                    existing.Description = validated.Description
                    existing.RetailPrice = validated.RetailPrice
                    existing.Unit = validated.Unit
                    existing.HasExpiry = validated.HasExpiry
                    existing.DefaultVatTreatment = validated.DefaultVatTreatment
                    existing.MinimumThreshold = validated.MinimumThreshold
                    existing.IsActive = validated.IsActive
                    existing.ModifiedBy = SessionContext.CurrentUsername
                    existing.ModifiedAt = utcNow

                    Dim affected As Integer
                    Try
                        affected = Await _catalogStore.UpdateProductAsync(tx, existing, expectedRowVersion, attemptCt).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex) OrElse DatabaseConstraintHelper.IsForeignKeyViolation(ex)
                        Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
                    End Try

                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_Products", id.ToString())
                    End If

                    If minChanged Then
                        Await _catalogStore.SyncExistingAlertConfigMinimumThresholdAsync(
                            tx,
                            id,
                            validated.MinimumThreshold,
                            SessionContext.CurrentUsername,
                            utcNow,
                            attemptCt).ConfigureAwait(False)
                    End If

                    If requiresAuthorizerLookup Then
                        Dim isAuth As Boolean = Await _catalogStore.IsActiveAuthorizerAsync(tx, effectiveAuthorizedBy, utcNow, attemptCt).ConfigureAwait(False)
                        If Not isAuth Then
                            Throw New UnauthorizedWriteException($"Authorizer '{effectiveAuthorizedBy}' is not an active, unlocked Manager or SuperAdmin.")
                        End If
                    End If

                    If priceChanged Then
                        Await _catalogStore.InsertProductPriceHistoryAsync(
                            tx,
                            id,
                            oldPrice,
                            validated.RetailPrice,
                            SessionContext.CurrentUsername,
                            effectiveAuthorizedBy,
                            priceReason,
                            utcNow,
                            attemptCt).ConfigureAwait(False)
                    End If

                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function SoftDeleteProductAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(id))

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task
                    Dim existing As Product = Await _catalogStore.GetProductByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Product #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_Products", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Product '{existing.Name}' is already archived.")
                    End If

                    Dim hasStock As Boolean = Await _catalogStore.HasRemainingStockForProductAsync(tx, id, attemptCt).ConfigureAwait(False)
                    If hasStock Then
                        Throw New InvalidOperationException($"Product '{existing.Name}' cannot be archived while stock batches with remaining quantity exist.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim affected As Integer = Await _catalogStore.SoftDeleteProductAsync(tx, id, expectedRowVersion, SessionContext.CurrentUsername, utcNow, attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_Products", id.ToString())
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function RestoreProductAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Product)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_CATALOG_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(id))

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task(Of Product)
                    Dim preRead As Product = Await _catalogStore.GetProductByIdAsync(id, tx, RowLockMode.None, attemptCt).ConfigureAwait(False)
                    If preRead Is Nothing Then
                        Throw New InvalidOperationException($"Product #{id} was not found.")
                    End If

                    Dim cat As ProductCategory = Await _catalogStore.GetCategoryByIdAsync(preRead.CategoryId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    Dim existing As Product = Await _catalogStore.GetProductByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Product #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Inv_Products", id.ToString())
                    End If
                    If existing.CategoryId <> preRead.CategoryId Then
                        cat = Await _catalogStore.GetCategoryByIdAsync(existing.CategoryId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    End If
                    If Not existing.IsDeleted Then
                        Throw New InvalidOperationException($"Product '{existing.Name}' is not archived.")
                    End If
                    If cat Is Nothing OrElse cat.IsDeleted Then
                        Throw New InvalidOperationException("Parent category is archived and must be restored before restoring this product.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim affected As Integer
                    Try
                        affected = Await _catalogStore.RestoreProductAsync(tx, id, expectedRowVersion, SessionContext.CurrentUsername, utcNow, attemptCt).ConfigureAwait(False)
                    Catch ex As MySqlException When DatabaseConstraintHelper.IsDuplicateKey(ex)
                        Throw New InvalidOperationException(DatabaseConstraintHelper.TranslateErrorMessage(ex), ex)
                    End Try

                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_Products", id.ToString())
                    End If

                    existing.IsDeleted = False
                    existing.DeletedBy = Nothing
                    existing.DeletedAt = Nothing
                    existing.ModifiedBy = SessionContext.CurrentUsername
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Function GetPriceHistoryAsync(
            Optional productId As Integer? = Nothing,
            Optional limit As Integer = 200,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductPriceHistoryEntry))

            InventoryAccessGuard.AssertCanView()
            If limit < 1 Then
                Throw New ArgumentException("Limit must be at least 1.", NameOf(limit))
            End If
            Return _catalogStore.GetPriceHistoryAsync(productId, limit, ct)
        End Function

        Public Async Function GetAlertConfigAsync(
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of StockAlertConfig)

            InventoryAccessGuard.AssertCanView()
            If productId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(productId))
            Dim cfg As StockAlertConfig = Await _catalogStore.GetAlertConfigByProductIdAsync(productId, Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If cfg Is Nothing Then
                Throw New InvalidOperationException($"Product #{productId} was not found or is archived.")
            End If
            Return cfg
        End Function

        Public Async Function SaveAlertConfigAsync(
            request As SaveAlertConfigRequest,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.INV_ALERT_MANAGE,
                UserRole.InventoryClerk,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.ProductId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(request))
            If request.ExpiryAlertDays < 1 OrElse request.ExpiryAlertDays > 365 Then
                Throw New ArgumentException("Expiry alert days must be between 1 and 365.", NameOf(request))
            End If

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IInventoryTransaction, attemptCt As CancellationToken) As Task
                    Dim prod As Product = Await _catalogStore.GetProductByIdAsync(request.ProductId, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                    If prod Is Nothing OrElse prod.IsDeleted Then
                        Throw New InvalidOperationException($"Product #{request.ProductId} was not found or is archived.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim affected As Integer = Await _catalogStore.UpsertAlertConfigAsync(
                        tx,
                        request.ProductId,
                        request.ExpiryAlertDays,
                        request.IsAlertEnabled,
                        prod.MinimumThreshold,
                        request.ExpectedConfigRowVersion,
                        SessionContext.CurrentUsername,
                        utcNow,
                        attemptCt).ConfigureAwait(False)

                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Inv_StockAlertConfigs", request.ProductId.ToString())
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function ValidateCategoryRequest(request As SaveCategoryRequest) As (Name As String, Description As String)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            Dim name As String = If(request.Name, String.Empty).Trim()
            If name.Length = 0 OrElse name.Length > 255 Then
                Throw New ArgumentException("Category name must be between 1 and 255 characters.", NameOf(request))
            End If
            Dim desc As String = If(request.Description, String.Empty).Trim()
            Return (name, desc)
        End Function

        Private Shared Function ValidateProductRequest(request As SaveProductRequest) As SaveProductRequest
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim name As String = If(request.Name, String.Empty).Trim()
            Dim sku As String = If(request.Sku, String.Empty).Trim()
            Dim unit As String = If(request.Unit, String.Empty).Trim()
            Dim desc As String = If(request.Description, String.Empty).Trim()
            Dim reason As String = If(request.PriceChangeReason, String.Empty).Trim()
            Dim authBy As String = If(request.AuthorizedBy, String.Empty).Trim()

            If name.Length = 0 OrElse name.Length > 255 Then
                Throw New ArgumentException("Product name must be between 1 and 255 characters.", NameOf(request))
            End If
            If sku.Length = 0 OrElse sku.Length > 128 Then
                Throw New ArgumentException("SKU must be between 1 and 128 characters.", NameOf(request))
            End If
            If request.CategoryId <= 0 Then
                Throw New ArgumentException("Valid category is required.", NameOf(request))
            End If
            If unit.Length = 0 OrElse unit.Length > 64 Then
                Throw New ArgumentException("Unit must be between 1 and 64 characters.", NameOf(request))
            End If
            If request.RetailPrice < 0.01D Then
                Throw New ArgumentException("Retail price must be at least 0.01.", NameOf(request))
            End If
            If request.MinimumThreshold < 0 Then
                Throw New ArgumentException("Minimum threshold cannot be negative.", NameOf(request))
            End If
            If Not System.Enum.IsDefined(GetType(VatTreatment), request.DefaultVatTreatment) Then
                Throw New ArgumentException("Invalid VAT treatment.", NameOf(request))
            End If

            Return New SaveProductRequest() With {
                .Name = name,
                .Sku = sku,
                .CategoryId = request.CategoryId,
                .Description = desc,
                .RetailPrice = request.RetailPrice,
                .Unit = unit,
                .HasExpiry = request.HasExpiry,
                .DefaultVatTreatment = request.DefaultVatTreatment,
                .MinimumThreshold = request.MinimumThreshold,
                .IsActive = request.IsActive,
                .PriceChangeReason = reason,
                .AuthorizedBy = authBy
            }
        End Function
    End Class
End Namespace
