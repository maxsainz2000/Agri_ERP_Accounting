Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports VISTA.Inventory.Repositories

Namespace Services
    Public NotInheritable Class StockDashboardService
        Private Const VelocityLookbackDays As Integer = 30
        Private ReadOnly _analyticsStore As IInventoryAnalyticsStore

        Public Sub New(analyticsStore As IInventoryAnalyticsStore)
            If analyticsStore Is Nothing Then Throw New ArgumentNullException(NameOf(analyticsStore))
            _analyticsStore = analyticsStore
        End Sub

        Public Async Function GetDashboardDataAsync(
            Optional ct As CancellationToken = Nothing) As Task(Of StockDashboardDto)

            InventoryAccessGuard.AssertCanView()
            Dim manilaToday As DateTime = InventoryDateNormalization.ManilaToday()
            Dim manilaTodayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim windowStartUtc As DateTime = manilaTodayStartUtc.AddDays(-(VelocityLookbackDays - 1))
            Dim windowEndUtcExclusive As DateTime = manilaTodayStartUtc.AddDays(1)

            Dim snapshot = Await _analyticsStore.GetActiveDashboardSnapshotAsync(ct).ConfigureAwait(False)
            Dim netSalesByProduct As IReadOnlyDictionary(Of Integer, Integer) = Await _analyticsStore.GetNetPosSalesByProductAsync(
                windowStartUtc,
                windowEndUtcExclusive,
                Nothing,
                ct).ConfigureAwait(False)

            Dim batchesByProduct As New Dictionary(Of Integer, List(Of StockBatch))()
            For Each b As StockBatch In snapshot.NonZeroBatches
                Dim list As List(Of StockBatch) = Nothing
                If Not batchesByProduct.TryGetValue(b.ProductId, list) Then
                    list = New List(Of StockBatch)()
                    batchesByProduct(b.ProductId) = list
                End If
                list.Add(b)
            Next

            Dim rows As New List(Of ProductDashboardRowDto)(snapshot.Products.Count)
            Dim totalStockValue As Decimal = 0D
            Dim criticalStockCount As Integer = 0
            Dim lowStockCount As Integer = 0
            Dim nearExpiryBatchCount As Integer = 0
            Dim expiredBatchCount As Integer = 0

            Dim monthBounds = VISTA.Shared.Data.ManilaBusinessClock.GetMonthBoundsUtc(manilaToday.Year, manilaToday.Month)
            Dim monthlyShrinkageValue As Decimal = Await _analyticsStore.GetTotalShrinkageValueAsync(
                monthBounds.StartUtc,
                monthBounds.EndUtcExclusive,
                ct).ConfigureAwait(False)

            For Each p As Product In snapshot.Products
                Dim cfg As StockAlertConfig = Nothing
                snapshot.AlertConfigs.TryGetValue(p.Id, cfg)

                Dim expiryAlertDays As Integer = If(cfg IsNot Nothing, cfg.ExpiryAlertDays, 30)
                Dim isAlertEnabled As Boolean = If(cfg IsNot Nothing, cfg.IsAlertEnabled, True)

                Dim prodBatches As List(Of StockBatch) = Nothing
                If Not batchesByProduct.TryGetValue(p.Id, prodBatches) Then
                    prodBatches = New List(Of StockBatch)()
                End If

                Dim valuation As StockValuationResult = StockValuationCalculator.ComputeValuation(prodBatches, manilaTodayStartUtc)
                totalStockValue += valuation.TotalStockValue

                Dim worstExpiry As ExpiryBucket = ExpiryBucket.Ok
                For Each b As StockBatch In prodBatches
                    If b.QuantityRemaining <= 0 OrElse Not b.ExpiryDate.HasValue Then Continue For
                    Dim bucket As ExpiryBucket = ExpiryCalculator.ClassifyBatch(b.ExpiryDate, manilaTodayStartUtc, expiryAlertDays)
                    If bucket = ExpiryBucket.Expired Then
                        expiredBatchCount += 1
                        worstExpiry = ExpiryBucket.Expired
                    ElseIf bucket = ExpiryBucket.NearExpiry Then
                        nearExpiryBatchCount += 1
                        If worstExpiry = ExpiryBucket.Ok Then
                            worstExpiry = ExpiryBucket.NearExpiry
                        End If
                    End If
                Next

                Dim netUnits As Integer = 0
                netSalesByProduct.TryGetValue(p.Id, netUnits)

                Dim vel As VelocityClassificationResult = VelocityAndStockoutCalculator.ComputeVelocity(netUnits, VelocityLookbackDays)
                Dim forecast As StockoutForecastResult = VelocityAndStockoutCalculator.EstimateStockout(valuation.CurrentStock, vel.AvgDailySales, manilaToday)

                Dim stockStatus As String
                If Not isAlertEnabled Then
                    stockStatus = "Alerts Off"
                ElseIf valuation.CurrentStock = 0 Then
                    stockStatus = "Out"
                    criticalStockCount += 1
                ElseIf forecast.RiskLevel = StockoutRiskLevel.Critical Then
                    stockStatus = "Critical"
                    criticalStockCount += 1
                ElseIf valuation.CurrentStock <= p.MinimumThreshold Then
                    stockStatus = "Low"
                    lowStockCount += 1
                Else
                    stockStatus = "Normal"
                End If

                rows.Add(New ProductDashboardRowDto() With {
                    .ProductId = p.Id,
                    .Sku = p.Sku,
                    .ProductName = p.Name,
                    .CategoryName = p.CategoryName,
                    .CurrentStock = valuation.CurrentStock,
                    .Unit = p.Unit,
                    .RetailPrice = p.RetailPrice,
                    .AverageUnitCost = valuation.WeightedAverageUnitCost,
                    .FifoOldestUnitCost = valuation.FifoOldestUnitCost,
                    .StockValue = valuation.TotalStockValue,
                    .MinimumThreshold = p.MinimumThreshold,
                    .ExpiryAlertDays = expiryAlertDays,
                    .IsAlertEnabled = isAlertEnabled,
                    .HasExpiry = p.HasExpiry,
                    .VelocityTier = vel.Tier,
                    .AvgDailySales = vel.AvgDailySales,
                    .DaysUntilStockout = forecast.EstimatedDaysUntilStockout,
                    .StockoutRisk = forecast.RiskLevel,
                    .StockStatus = stockStatus,
                    .ExpiryBucket = worstExpiry
                })
            Next

            Return New StockDashboardDto() With {
                .TotalActiveProducts = snapshot.Products.Count,
                .TotalStockValue = totalStockValue,
                .CriticalStockCount = criticalStockCount,
                .LowStockCount = lowStockCount,
                .NearExpiryBatchCount = nearExpiryBatchCount,
                .ExpiredBatchCount = expiredBatchCount,
                .MonthlyShrinkageValue = monthlyShrinkageValue,
                .Products = rows
            }
        End Function

        Public Async Function GetProductDetailAsync(
            productId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of ProductDetailDto)

            InventoryAccessGuard.AssertCanView()
            If productId <= 0 Then Throw New ArgumentException("Valid product ID is required.", NameOf(productId))

            Dim manilaTodayStartUtc As DateTime = InventoryDateNormalization.GetManilaTodayStartUtc()
            Dim movementCutoffUtc As DateTime = manilaTodayStartUtc.AddDays(-(VelocityLookbackDays - 1))

            Dim data = Await _analyticsStore.GetProductDetailDataAsync(productId, movementCutoffUtc, ct).ConfigureAwait(False)
            If data.Product Is Nothing OrElse data.Product.IsDeleted Then
                Throw New InvalidOperationException($"Product #{productId} was not found or is archived.")
            End If

            Dim valuation As StockValuationResult = StockValuationCalculator.ComputeValuation(data.Batches, manilaTodayStartUtc)
            Return New ProductDetailDto() With {
                .Product = data.Product,
                .CurrentStock = valuation.CurrentStock,
                .StockValue = valuation.TotalStockValue,
                .StockBatches = data.Batches,
                .ShrinkageHistory = data.ShrinkageHistory,
                .RecentMovements = data.RecentMovements
            }
        End Function
    End Class
End Namespace
