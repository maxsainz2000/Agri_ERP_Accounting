Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Enums

Namespace Services
    Public NotInheritable Class DailySummaryService
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore

        Public Sub New(catalogStore As IPosCatalogAndSalesStore)
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            _catalogStore = catalogStore
        End Sub

        Public Function GetDailySummaryAsync(
            manilaDate As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of PosSummaryReportDto)

            Dim bounds = PosDateNormalization.GetManilaDayRangeUtc(manilaDate.Date)
            Dim label As String = $"{manilaDate:yyyy-MM-dd} (PHT)"
            Return BuildSummaryAsync(label, bounds.StartUtc, bounds.EndUtcExclusive, ct)
        End Function

        Public Function GetWeeklySummaryAsync(
            manilaDateInWeek As Date,
            Optional ct As CancellationToken = Nothing) As Task(Of PosSummaryReportDto)

            Dim bounds = PosDateNormalization.GetManilaWeekRangeUtc(manilaDateInWeek.Date)
            Dim label As String = $"{bounds.WeekStartManila:yyyy-MM-dd} to {bounds.WeekEndManila:yyyy-MM-dd} (PHT)"
            Return BuildSummaryAsync(label, bounds.StartUtc, bounds.EndUtcExclusive, ct)
        End Function

        Public Function GetMonthlySummaryAsync(
            year As Integer,
            month As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of PosSummaryReportDto)

            Dim bounds = PosDateNormalization.GetManilaMonthRangeUtc(year, month)
            Dim label As String = String.Format(CultureInfo.InvariantCulture, "{0:D4}-{1:D2} (PHT)", year, month)
            Return BuildSummaryAsync(label, bounds.StartUtc, bounds.EndUtcExclusive, ct)
        End Function

        Private Async Function BuildSummaryAsync(
            periodLabel As String,
            startUtc As DateTime,
            endUtcExclusive As DateTime,
            ct As CancellationToken) As Task(Of PosSummaryReportDto)

            Dim raw = Await _catalogStore.GetPeriodSalesAndReturnsAsync(startUtc, endUtcExclusive, ct).ConfigureAwait(False)
            Dim recentRefs = Await _catalogStore.GetPeriodReferencesAsync(startUtc, endUtcExclusive, 100, ct).ConfigureAwait(False)
            Dim byMethod As New Dictionary(Of PaymentMethod, (TxCount As Integer, TotalAmt As Decimal))()
            For Each m As PaymentMethod In {PaymentMethod.Cash, PaymentMethod.GCash, PaymentMethod.BankTransfer, PaymentMethod.Credit}
                byMethod(m) = (0, 0D)
            Next

            For Each b As PaymentBreakdownDto In raw.PaymentBuckets
                If byMethod.ContainsKey(b.PaymentMethod) Then
                    Dim cur = byMethod(b.PaymentMethod)
                    byMethod(b.PaymentMethod) = (cur.TxCount + b.TransactionCount, cur.TotalAmt + b.TotalAmount)
                End If
            Next

            Dim totalSales As Decimal = byMethod.Values.Sum(Function(v) v.TotalAmt)
            Dim txCount As Integer = byMethod.Values.Sum(Function(v) v.TxCount)
            Dim netSales As Decimal = totalSales - raw.ReturnValue
            Dim avgTicket As Decimal = If(txCount = 0, 0D, Math.Round(totalSales / CDec(txCount), 2, MidpointRounding.ToEven))

            Dim breakdown As New List(Of PaymentBreakdownDto)(4)
            For Each kv In byMethod
                Dim share As Decimal = If(totalSales = 0D, 0D, Math.Round((kv.Value.TotalAmt * 100D) / totalSales, 2, MidpointRounding.ToEven))
                breakdown.Add(New PaymentBreakdownDto() With {
                    .PaymentMethod = kv.Key,
                    .TransactionCount = kv.Value.TxCount,
                    .TotalAmount = kv.Value.TotalAmt,
                    .PercentageShare = share
                })
            Next

            Dim sortedBreakdown As List(Of PaymentBreakdownDto) = breakdown.
                OrderByDescending(Function(b) b.TotalAmount).
                ThenBy(Function(b) CInt(b.PaymentMethod)).
                ToList()

            Return New PosSummaryReportDto() With {
                .PeriodLabel = periodLabel,
                .TotalSales = totalSales,
                .ReturnValue = raw.ReturnValue,
                .NetSales = netSales,
                .TransactionCount = txCount,
                .AverageTicket = avgTicket,
                .ReturnCount = raw.ReturnCount,
                .PaymentBreakdown = sortedBreakdown,
                .TopProducts = raw.TopProducts,
                .RecentReferences = recentRefs
            }
        End Function
    End Class
End Namespace
