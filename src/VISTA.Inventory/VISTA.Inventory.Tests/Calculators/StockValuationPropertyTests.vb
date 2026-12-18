Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Calculators
Imports VISTA.Inventory.Domain
Imports Xunit

Namespace Calculators
    Public Class StockValuationPropertyTests
        Private Const Seed As Integer = 20261217

        Public Shared Iterator Function ValuationBatchCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed)
            Dim todayUtc As New DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc)
            For caseIdx As Integer = 0 To 104
                Dim count As Integer = rng.Next(2, 15)
                Dim list As New List(Of StockBatch)(count)
                Dim hasActive As Boolean = False
                For i As Integer = 0 To count - 1
                    Dim qty As Integer = If(i = 0 OrElse rng.Next(0, 5) <> 0, rng.Next(1, 50), 0)
                    Dim unitCost As Decimal = CDec(rng.Next(100, 100000)) / 10000D
                    Dim receiptDate As DateTime = todayUtc.AddDays(-rng.Next(1, 90))
                    Dim expiry As DateTime? = Nothing
                    Dim expRoll As Integer = rng.Next(0, 4)
                    If expRoll = 1 Then
                        expiry = todayUtc.AddDays(-rng.Next(1, 15))
                    ElseIf expRoll = 2 Then
                        expiry = todayUtc.AddDays(rng.Next(0, 60))
                    End If

                    If qty > 0 AndAlso (Not expiry.HasValue OrElse expiry.Value >= todayUtc) Then
                        hasActive = True
                    End If

                    list.Add(New StockBatch() With {
                        .Id = i + 1,
                        .ProductId = 1,
                        .QuantityReceived = Math.Max(qty, 1),
                        .QuantityRemaining = qty,
                        .UnitCost = unitCost,
                        .ReceiptDate = receiptDate,
                        .ExpiryDate = expiry
                    })
                Next

                If Not hasActive Then
                    list(0).QuantityRemaining = 5
                    list(0).ExpiryDate = Nothing
                End If

                Dim shuffled = list.OrderBy(Function(x) rng.Next()).ToArray()
                Yield New Object() {caseIdx, todayUtc, list.ToArray(), shuffled}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(ValuationBatchCases))>
        Public Sub ComputeValuation_SeededBatches_IsPermutationInvariantAndFifoBounded(
            caseIdx As Integer,
            todayUtc As DateTime,
            batches As StockBatch(),
            shuffled As StockBatch())

            Dim r1 = StockValuationCalculator.ComputeValuation(batches, todayUtc)
            Dim r2 = StockValuationCalculator.ComputeValuation(shuffled, todayUtc)

            Assert.Equal(r1.CurrentStock, r2.CurrentStock)
            Assert.Equal(r1.TotalStockValue, r2.TotalStockValue)
            Assert.Equal(r1.WeightedAverageUnitCost, r2.WeightedAverageUnitCost)
            Assert.Equal(r1.FifoOldestUnitCost, r2.FifoOldestUnitCost)

            Dim active = batches.Where(Function(b) b.QuantityRemaining > 0 AndAlso (Not b.ExpiryDate.HasValue OrElse b.ExpiryDate.Value >= todayUtc)) _
                                .OrderBy(Function(b) b.ReceiptDate) _
                                .ThenBy(Function(b) b.Id) _
                                .ToList()

            Assert.True(active.Count > 0, $"Case {caseIdx}: expected active batches")
            Assert.Equal(active.Sum(Function(b) b.QuantityRemaining), r1.CurrentStock)
            Assert.Equal(active.Sum(Function(b) CDec(b.QuantityRemaining) * b.UnitCost), r1.TotalStockValue)
            Assert.Equal(active(0).UnitCost, r1.FifoOldestUnitCost)
            Assert.Equal(Math.Round(r1.TotalStockValue / CDec(r1.CurrentStock), 4, MidpointRounding.ToEven), r1.WeightedAverageUnitCost)

            Dim minCost As Decimal = active.Min(Function(b) b.UnitCost)
            Dim maxCost As Decimal = active.Max(Function(b) b.UnitCost)
            Assert.True(r1.WeightedAverageUnitCost >= minCost AndAlso r1.WeightedAverageUnitCost <= maxCost,
                        $"Case {caseIdx}: WeightedAverageUnitCost {r1.WeightedAverageUnitCost} outside [{minCost}, {maxCost}]")
        End Sub

        <Fact>
        Public Sub ComputeValuation_NoActiveBatches_ReturnsAllZeros()
            Dim todayUtc As New DateTime(2026, 12, 17, 0, 0, 0, DateTimeKind.Utc)
            Dim expiredOrEmpty = New StockBatch() {
                New StockBatch() With {.Id = 1, .QuantityRemaining = 0, .UnitCost = 10D, .ReceiptDate = todayUtc.AddDays(-5)},
                New StockBatch() With {.Id = 2, .QuantityRemaining = 5, .UnitCost = 20D, .ReceiptDate = todayUtc.AddDays(-10), .ExpiryDate = todayUtc.AddDays(-1)}
            }
            Dim res = StockValuationCalculator.ComputeValuation(expiredOrEmpty, todayUtc)
            Assert.Equal(0, res.CurrentStock)
            Assert.Equal(0D, res.TotalStockValue)
            Assert.Equal(0D, res.WeightedAverageUnitCost)
            Assert.Equal(0D, res.FifoOldestUnitCost)
        End Sub
    End Class
End Namespace
