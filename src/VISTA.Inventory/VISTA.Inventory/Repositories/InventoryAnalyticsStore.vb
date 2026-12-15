Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports MySqlConnector
Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums

Namespace Repositories
    Public NotInheritable Class InventoryAnalyticsStore
        Implements IInventoryAnalyticsStore

        Private ReadOnly _connectionFactory As DbConnectionFactory

        Public Sub New(connectionFactory As DbConnectionFactory)
            If connectionFactory Is Nothing Then Throw New ArgumentNullException(NameOf(connectionFactory))
            _connectionFactory = connectionFactory
        End Sub

        Public Async Function GetActiveDashboardSnapshotAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of (Products As IReadOnlyList(Of Product), NonZeroBatches As IReadOnlyList(Of StockBatch), AlertConfigs As IReadOnlyDictionary(Of Integer, StockAlertConfig))) Implements IInventoryAnalyticsStore.GetActiveDashboardSnapshotAsync

            Dim products As New List(Of Product)()
            Dim batches As New List(Of StockBatch)()
            Dim configs As New Dictionary(Of Integer, StockAlertConfig)()

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using prodCmd As MySqlCommand = conn.CreateCommand()
                    prodCmd.CommandText =
                        "SELECT p.Id, p.Name, p.Sku, p.CategoryId, COALESCE(c.Name, '') AS CategoryName, " &
                        "p.Description, p.RetailPrice, p.Unit, p.HasExpiry, p.DefaultVatTreatment, " &
                        "p.MinimumThreshold, p.IsActive, p.IsDeleted, p.DeletedBy, p.DeletedAt, " &
                        "p.CreatedBy, p.CreatedAt, p.ModifiedBy, p.ModifiedAt, p.RowVersion " &
                        "FROM Inv_Products p " &
                        "LEFT JOIN Inv_ProductCategories c ON c.Id = p.CategoryId " &
                        "WHERE p.IsDeleted = 0 AND p.IsActive = 1 " &
                        "ORDER BY p.Name ASC, p.Id ASC;"

                    Using reader As MySqlDataReader = Await prodCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            products.Add(New Product() With {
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
                            })
                        End While
                    End Using
                End Using

                Using batchCmd As MySqlCommand = conn.CreateCommand()
                    batchCmd.CommandText =
                        "SELECT b.Id, b.ProductId, b.QuantityReceived, b.QuantityRemaining, b.UnitCost, " &
                        "b.ReceiptDate, b.ExpiryDate, b.SourceApp, b.SourcePurchaseOrderId, b.SupplierLotNumber, " &
                        "b.CreatedBy, b.CreatedAt, b.ModifiedBy, b.ModifiedAt, b.RowVersion " &
                        "FROM Inv_StockBatches b " &
                        "INNER JOIN Inv_Products p ON p.Id = b.ProductId " &
                        "WHERE p.IsDeleted = 0 AND p.IsActive = 1 AND b.QuantityRemaining > 0 " &
                        "ORDER BY b.ProductId ASC, b.ReceiptDate ASC, b.Id ASC;"

                    Using reader As MySqlDataReader = Await batchCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            batches.Add(New StockBatch() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .QuantityReceived = reader.GetInt32Safe("QuantityReceived"),
                                .QuantityRemaining = reader.GetInt32Safe("QuantityRemaining"),
                                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                                .ReceiptDate = reader.GetUtcDateTime("ReceiptDate"),
                                .ExpiryDate = reader.GetNullableUtcDateTime("ExpiryDate"),
                                .SourceApp = If(reader.GetNullableString("SourceApp"), String.Empty),
                                .SourcePurchaseOrderId = reader.GetNullableInt32("SourcePurchaseOrderId"),
                                .SupplierLotNumber = reader.GetNullableString("SupplierLotNumber"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            })
                        End While
                    End Using
                End Using

                Using cfgCmd As MySqlCommand = conn.CreateCommand()
                    cfgCmd.CommandText =
                        "SELECT c.Id, c.ProductId, p.Name AS ProductName, p.MinimumThreshold AS ProductMinimumThreshold, " &
                        "c.ExpiryAlertDays, c.IsAlertEnabled, c.CreatedBy, c.CreatedAt, c.ModifiedBy, c.ModifiedAt, c.RowVersion " &
                        "FROM Inv_StockAlertConfigs c " &
                        "INNER JOIN Inv_Products p ON p.Id = c.ProductId " &
                        "WHERE p.IsDeleted = 0;"

                    Using reader As MySqlDataReader = Await cfgCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            Dim pid As Integer = reader.GetInt32Safe("ProductId")
                            configs(pid) = New StockAlertConfig() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = pid,
                                .ProductName = If(reader.GetNullableString("ProductName"), String.Empty),
                                .ProductMinimumThreshold = reader.GetInt32Safe("ProductMinimumThreshold"),
                                .ExpiryAlertDays = reader.GetInt32Safe("ExpiryAlertDays"),
                                .IsAlertEnabled = reader.GetBooleanSafe("IsAlertEnabled"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            }
                        End While
                    End Using
                End Using
            End Using

            Return (products, batches, configs)
        End Function

        Public Async Function GetProductDetailDataAsync(
            productId As Integer,
            movementCutoffUtc As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of (Product As Product, Batches As IReadOnlyList(Of StockBatch), ShrinkageHistory As IReadOnlyList(Of ShrinkageRecord), RecentMovements As IReadOnlyList(Of StockMovementRowDto))) Implements IInventoryAnalyticsStore.GetProductDetailDataAsync

            InventoryDateNormalization.EnsureUtc(movementCutoffUtc, NameOf(movementCutoffUtc))

            Dim prod As Product = Nothing
            Dim batches As New List(Of StockBatch)()
            Dim shrinkage As New List(Of ShrinkageRecord)()
            Dim movements As New List(Of StockMovementRowDto)()

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using prodCmd As MySqlCommand = conn.CreateCommand()
                    prodCmd.CommandText =
                        "SELECT p.Id, p.Name, p.Sku, p.CategoryId, COALESCE(c.Name, '') AS CategoryName, " &
                        "p.Description, p.RetailPrice, p.Unit, p.HasExpiry, p.DefaultVatTreatment, " &
                        "p.MinimumThreshold, p.IsActive, p.IsDeleted, p.DeletedBy, p.DeletedAt, " &
                        "p.CreatedBy, p.CreatedAt, p.ModifiedBy, p.ModifiedAt, p.RowVersion " &
                        "FROM Inv_Products p " &
                        "LEFT JOIN Inv_ProductCategories c ON c.Id = p.CategoryId " &
                        "WHERE p.Id = @productId AND p.IsDeleted = 0 LIMIT 1;"
                    prodCmd.Parameters.AddWithValue("@productId", productId)

                    Using reader As MySqlDataReader = Await prodCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        If Await reader.ReadAsync(ct).ConfigureAwait(False) Then
                            prod = New Product() With {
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
                        End If
                    End Using
                End Using

                If prod Is Nothing Then
                    Return (Nothing, batches, shrinkage, movements)
                End If

                Using batchCmd As MySqlCommand = conn.CreateCommand()
                    batchCmd.CommandText =
                        "SELECT Id, ProductId, QuantityReceived, QuantityRemaining, UnitCost, ReceiptDate, ExpiryDate, " &
                        "SourceApp, SourcePurchaseOrderId, SupplierLotNumber, CreatedBy, CreatedAt, ModifiedBy, ModifiedAt, RowVersion " &
                        "FROM Inv_StockBatches " &
                        "WHERE ProductId = @productId AND QuantityRemaining > 0 " &
                        "ORDER BY ReceiptDate ASC, Id ASC;"
                    batchCmd.Parameters.AddWithValue("@productId", productId)

                    Using reader As MySqlDataReader = Await batchCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            batches.Add(New StockBatch() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .QuantityReceived = reader.GetInt32Safe("QuantityReceived"),
                                .QuantityRemaining = reader.GetInt32Safe("QuantityRemaining"),
                                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                                .ReceiptDate = reader.GetUtcDateTime("ReceiptDate"),
                                .ExpiryDate = reader.GetNullableUtcDateTime("ExpiryDate"),
                                .SourceApp = If(reader.GetNullableString("SourceApp"), String.Empty),
                                .SourcePurchaseOrderId = reader.GetNullableInt32("SourcePurchaseOrderId"),
                                .SupplierLotNumber = reader.GetNullableString("SupplierLotNumber"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt"),
                                .ModifiedBy = reader.GetNullableString("ModifiedBy"),
                                .ModifiedAt = reader.GetNullableUtcDateTime("ModifiedAt"),
                                .RowVersion = reader.GetUInt64Safe("RowVersion")
                            })
                        End While
                    End Using
                End Using

                Using shrCmd As MySqlCommand = conn.CreateCommand()
                    shrCmd.CommandText =
                        "SELECT Id, ProductId, StockBatchId, QuantityLost, UnitCost, TotalValue, Reason, Notes, " &
                        "RecordedDate, AuthorizedBy, CreatedBy, CreatedAt " &
                        "FROM Inv_ShrinkageRecords " &
                        "WHERE ProductId = @productId " &
                        "ORDER BY RecordedDate DESC, Id DESC LIMIT 200;"
                    shrCmd.Parameters.AddWithValue("@productId", productId)

                    Using reader As MySqlDataReader = Await shrCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            shrinkage.Add(New ShrinkageRecord() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .ProductId = reader.GetInt32Safe("ProductId"),
                                .ProductName = prod.Name,
                                .StockBatchId = reader.GetNullableInt32("StockBatchId"),
                                .QuantityLost = reader.GetInt32Safe("QuantityLost"),
                                .UnitCost = reader.GetDecimalSafe("UnitCost"),
                                .TotalValue = reader.GetDecimalSafe("TotalValue"),
                                .Reason = If(reader.GetNullableString("Reason"), String.Empty),
                                .Notes = If(reader.GetNullableString("Notes"), String.Empty),
                                .RecordedDate = reader.GetUtcDateTime("RecordedDate"),
                                .AuthorizedBy = reader.GetNullableString("AuthorizedBy"),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty),
                                .CreatedAt = reader.GetUtcDateTime("CreatedAt")
                            })
                        End While
                    End Using
                End Using

                Using mvCmd As MySqlCommand = conn.CreateCommand()
                    mvCmd.CommandText =
                        "SELECT Id, OccurredAt, MovementType, Quantity, SourceApp, CreatedBy " &
                        "FROM Inv_StockMovements " &
                        "WHERE ProductId = @productId AND OccurredAt >= @cutoffUtc " &
                        "ORDER BY OccurredAt DESC, Id DESC LIMIT 100;"
                    mvCmd.Parameters.AddWithValue("@productId", productId)
                    mvCmd.Parameters.AddWithValue("@cutoffUtc", movementCutoffUtc)

                    Using reader As MySqlDataReader = Await mvCmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            movements.Add(New StockMovementRowDto() With {
                                .Id = reader.GetInt32Safe("Id"),
                                .OccurredAt = reader.GetUtcDateTime("OccurredAt"),
                                .MovementType = If(reader.GetNullableString("MovementType"), String.Empty),
                                .Quantity = reader.GetInt32Safe("Quantity"),
                                .SourceApp = If(reader.GetNullableString("SourceApp"), String.Empty),
                                .CreatedBy = If(reader.GetNullableString("CreatedBy"), String.Empty)
                            })
                        End While
                    End Using
                End Using
            End Using

            Return (prod, batches, shrinkage, movements)
        End Function

        Public Async Function GetNetPosSalesByProductAsync(
            windowStartUtc As DateTime,
            windowEndUtcExclusive As DateTime,
            Optional productId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IInventoryAnalyticsStore.GetNetPosSalesByProductAsync

            InventoryDateNormalization.EnsureUtc(windowStartUtc, NameOf(windowStartUtc))
            InventoryDateNormalization.EnsureUtc(windowEndUtcExclusive, NameOf(windowEndUtcExclusive))

            Dim result As New Dictionary(Of Integer, Integer)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "WITH sold AS ( " &
                        "    SELECT l.ProductId, SUM(l.Quantity) AS SoldQty " &
                        "    FROM Pos_SalesTransactionLines l " &
                        "    INNER JOIN Pos_SalesTransactions t ON t.Id = l.TransactionId " &
                        "    WHERE t.TransactionDate >= @startUtc AND t.TransactionDate < @endUtc AND t.IsVoided = 0 " &
                        If(productId.HasValue, "AND l.ProductId = @productId ", String.Empty) &
                        "    GROUP BY l.ProductId " &
                        "), " &
                        "returned AS ( " &
                        "    SELECT r.ProductId, SUM(r.QuantityReturned) AS ReturnedQty " &
                        "    FROM Pos_SalesReturns r " &
                        "    INNER JOIN Pos_SalesTransactions t ON t.Id = r.OriginalTransactionId " &
                        "    WHERE r.ReturnDate >= @startUtc AND r.ReturnDate < @endUtc AND t.IsVoided = 0 " &
                        If(productId.HasValue, "AND r.ProductId = @productId ", String.Empty) &
                        "    GROUP BY r.ProductId " &
                        ") " &
                        "SELECT s.ProductId, " &
                        "CAST(GREATEST(0, COALESCE(s.SoldQty, 0) - COALESCE(r.ReturnedQty, 0)) AS SIGNED) AS NetSold " &
                        "FROM sold s " &
                        "LEFT JOIN returned r ON r.ProductId = s.ProductId;"

                    cmd.Parameters.AddWithValue("@startUtc", windowStartUtc)
                    cmd.Parameters.AddWithValue("@endUtc", windowEndUtcExclusive)
                    If productId.HasValue Then
                        cmd.Parameters.AddWithValue("@productId", productId.Value)
                    End If

                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            result(reader.GetInt32Safe("ProductId")) = reader.GetInt32Safe("NetSold")
                        End While
                    End Using
                End Using
            End Using

            Return result
        End Function

        Public Async Function GetTotalShrinkageValueAsync(
            fromUtc As DateTime,
            toUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of Decimal) Implements IInventoryAnalyticsStore.GetTotalShrinkageValueAsync

            InventoryDateNormalization.EnsureUtc(fromUtc, NameOf(fromUtc))
            InventoryDateNormalization.EnsureUtc(toUtcExclusive, NameOf(toUtcExclusive))

            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT COALESCE(SUM(TotalValue), 0.0000) " &
                        "FROM Inv_ShrinkageRecords " &
                        "WHERE RecordedDate >= @fromUtc AND RecordedDate < @toUtc;"
                    cmd.Parameters.AddWithValue("@fromUtc", fromUtc)
                    cmd.Parameters.AddWithValue("@toUtc", toUtcExclusive)
                    Return Convert.ToDecimal(Await cmd.ExecuteScalarAsync(ct).ConfigureAwait(False))
                End Using
            End Using
        End Function

        Public Async Function GetProductIdsWithShrinkageAsync(
            fromUtc As DateTime,
            toUtcExclusive As DateTime,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IInventoryAnalyticsStore.GetProductIdsWithShrinkageAsync

            InventoryDateNormalization.EnsureUtc(fromUtc, NameOf(fromUtc))
            InventoryDateNormalization.EnsureUtc(toUtcExclusive, NameOf(toUtcExclusive))

            Dim ids As New HashSet(Of Integer)()
            Using conn As MySqlConnection = Await _connectionFactory.OpenConnectionAsync(ct).ConfigureAwait(False)
                Using cmd As MySqlCommand = conn.CreateCommand()
                    cmd.CommandText =
                        "SELECT DISTINCT ProductId " &
                        "FROM Inv_ShrinkageRecords " &
                        "WHERE RecordedDate >= @fromUtc AND RecordedDate < @toUtc;"
                    cmd.Parameters.AddWithValue("@fromUtc", fromUtc)
                    cmd.Parameters.AddWithValue("@toUtc", toUtcExclusive)
                    Using reader As MySqlDataReader = Await cmd.ExecuteReaderAsync(ct).ConfigureAwait(False)
                        While Await reader.ReadAsync(ct).ConfigureAwait(False)
                            ids.Add(reader.GetInt32Safe("ProductId"))
                        End While
                    End Using
                End Using
            End Using
            Return ids
        End Function
    End Class
End Namespace
