Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Domain

Namespace Calculators
    ''' <summary>
    ''' Pure cycle-count audit priority scorer ranking active SKUs by audit staleness,
    ''' 30-day sales velocity, recent shrinkage, and on-hand stock value.
    ''' </summary>
    Public NotInheritable Class AuditPriorityCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeQueue(
            items As IEnumerable(Of AuditPriorityInputItem),
            manilaToday As Date) As IReadOnlyList(Of AuditPriorityItemDto)

            If items Is Nothing Then Throw New ArgumentNullException(NameOf(items))

            Dim results As New List(Of AuditPriorityItemDto)()
            Dim todayDate As Date = manilaToday.Date

            For Each item As AuditPriorityInputItem In items
                If item Is Nothing Then Continue For

                Dim score As Integer = 0
                Dim reasons As New List(Of String)()
                Dim daysSinceAudit As Integer? = Nothing

                If Not item.LastAuditedAtUtc.HasValue Then
                    score += 50
                    reasons.Add("Never Audited (+50)")
                Else
                    Dim lastAuditManila As Date = InventoryDateNormalization.ToManilaDate(item.LastAuditedAtUtc.Value)
                    Dim diffDays As Integer = Math.Max(0, (todayDate - lastAuditManila).Days)
                    daysSinceAudit = diffDays
                    If diffDays > 30 Then
                        score += 35
                        reasons.Add($"Overdue >30d: {diffDays}d (+35)")
                    End If
                End If

                Select Case item.VelocityTier
                    Case VelocityTier.Fast
                        score += 30
                        reasons.Add("Fast Velocity (+30)")
                    Case VelocityTier.Moderate
                        score += 15
                        reasons.Add("Moderate Velocity (+15)")
                End Select

                If item.HasRecentShrinkage30d Then
                    score += 25
                    reasons.Add("Recent Shrinkage 30d (+25)")
                End If

                Dim stockVal As Decimal = Math.Round(Math.Max(0D, item.StockValue), 2, MidpointRounding.ToEven)
                If stockVal >= 10000D Then
                    score += 15
                    reasons.Add("High Value >= ₱10,000 (+15)")
                End If

                Dim reasonText As String = If(reasons.Count > 0, String.Join(", ", reasons), "Routine Cycle Check")
                results.Add(New AuditPriorityItemDto() With {
                    .ProductId = item.ProductId,
                    .Sku = If(item.Sku, String.Empty),
                    .ProductName = If(item.ProductName, String.Empty),
                    .LastAuditedAtUtc = item.LastAuditedAtUtc,
                    .DaysSinceLastAudit = daysSinceAudit,
                    .VelocityTier = item.VelocityTier,
                    .StockValue = stockVal,
                    .PriorityScore = score,
                    .PriorityReason = reasonText
                })
            Next

            Return results _
                .OrderByDescending(Function(r) r.PriorityScore) _
                .ThenByDescending(Function(r) r.StockValue) _
                .ThenBy(Function(r) r.ProductName, StringComparer.OrdinalIgnoreCase) _
                .ToArray()
        End Function
    End Class
End Namespace
