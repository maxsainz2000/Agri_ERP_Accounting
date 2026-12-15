Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Accounting.Domain

Namespace Calculators
    ''' <summary>
    ''' Pure pre-close readiness evaluator converting raw period counts and GL/sub-ledger
    ''' reconciliation status into hard close blockers and non-blocking advisory warnings.
    ''' </summary>
    Public NotInheritable Class PeriodCloseReadinessCalculator
        Private Sub New()
        End Sub

        Public Shared Function Evaluate(input As PeriodCloseReadinessInput) As PeriodCloseReadinessDto
            If input Is Nothing Then Throw New ArgumentNullException(NameOf(input))

            Dim blockers As New List(Of String)()
            Dim warnings As New List(Of String)()

            If input.OpenCashierShiftCount > 0 Then
                blockers.Add($"{input.OpenCashierShiftCount} open POS cashier shift(s) must be closed before closing the period.")
            End If

            If input.UnresolvedPaymentIntentCount > 0 Then
                blockers.Add($"{input.UnresolvedPaymentIntentCount} unresolved digital payment intent(s) (PaidUnreconciled / Refunding) must be resolved first.")
            End If

            If input.Reconciliation Is Nothing OrElse Not input.Reconciliation.IsReconciled Then
                If input.Reconciliation Is Nothing Then
                    blockers.Add("GL vs. sub-ledger reconciliation could not be verified.")
                Else
                    Dim outOfBalance As String() = input.Reconciliation.Items _
                        .Where(Function(i) Not i.IsReconciled) _
                        .Select(Function(i) $"{i.CheckName} (variance ₱{i.Variance:N2})") _
                        .ToArray()
                    Dim detail As String = If(outOfBalance.Length > 0, String.Join(", ", outOfBalance), "Non-zero variance detected")
                    blockers.Add($"GL vs. sub-ledger reconciliation has variances: {detail}.")
                End If
            End If

            If input.UnverifiedReceivedPoCount > 0 Then
                warnings.Add($"{input.UnverifiedReceivedPoCount} received purchase order(s) are still awaiting verification.")
            End If

            If input.PendingPaymentIntentCount > 0 Then
                warnings.Add($"{input.PendingPaymentIntentCount} pending POS digital payment intent(s) are still open.")
            End If

            If input.UncoveredBirPeriodCount > 0 Then
                warnings.Add($"{input.UncoveredBirPeriodCount} BIR return month(s) in this period do not yet have a filed return.")
            End If

            Return New PeriodCloseReadinessDto() With {
                .PeriodLabel = If(input.PeriodLabel, String.Empty),
                .CanClose = (blockers.Count = 0),
                .Blockers = blockers,
                .Warnings = warnings,
                .OpenCashierShiftCount = Math.Max(0, input.OpenCashierShiftCount),
                .UnresolvedPaymentIntentCount = Math.Max(0, input.UnresolvedPaymentIntentCount),
                .PendingPaymentIntentCount = Math.Max(0, input.PendingPaymentIntentCount),
                .UnverifiedReceivedPoCount = Math.Max(0, input.UnverifiedReceivedPoCount),
                .UncoveredBirPeriodCount = Math.Max(0, input.UncoveredBirPeriodCount),
                .Reconciliation = input.Reconciliation
            }
        End Function
    End Class
End Namespace
