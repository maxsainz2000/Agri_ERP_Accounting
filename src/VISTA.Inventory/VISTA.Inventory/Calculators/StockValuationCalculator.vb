Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Domain

Namespace Calculators
    Public NotInheritable Class StockValuationCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeValuation(
            batches As IReadOnlyList(Of StockBatch),
            manilaTodayStartUtc As DateTime) As StockValuationResult

            InventoryDateNormalization.EnsureUtc(manilaTodayStartUtc, NameOf(manilaTodayStartUtc))

            If batches Is Nothing OrElse batches.Count = 0 Then
                Return New StockValuationResult()
            End If

            Dim active As New List(Of StockBatch)()
            For Each b As StockBatch In batches
                If b Is Nothing OrElse b.QuantityRemaining <= 0 Then Continue For
                If b.ExpiryDate.HasValue Then
                    Dim expUtc As DateTime = InventoryDateNormalization.EnsureUtc(b.ExpiryDate.Value, NameOf(batches))
                    If expUtc < manilaTodayStartUtc Then Continue For
                End If
                active.Add(b)
            Next

            If active.Count = 0 Then
                Return New StockValuationResult()
            End If

            active.Sort(Function(a, b)
                            Dim cmp As Integer = DateTime.Compare(a.ReceiptDate, b.ReceiptDate)
                            If cmp <> 0 Then Return cmp
                            Return a.Id.CompareTo(b.Id)
                        End Function)

            Dim totalQty As Integer = 0
            Dim totalVal As Decimal = 0D
            For Each b As StockBatch In active
                totalQty += b.QuantityRemaining
                totalVal += CDec(b.QuantityRemaining) * b.UnitCost
            Next

            Dim avgCost As Decimal = Math.Round(totalVal / CDec(totalQty), 4, MidpointRounding.ToEven)
            Return New StockValuationResult() With {
                .CurrentStock = totalQty,
                .TotalStockValue = totalVal,
                .WeightedAverageUnitCost = avgCost,
                .FifoOldestUnitCost = active(0).UnitCost
            }
        End Function
    End Class
End Namespace
