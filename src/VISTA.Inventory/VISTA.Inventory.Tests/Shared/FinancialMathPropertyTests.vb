Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Finance
Imports Xunit

Namespace SharedTests
    Public Class FinancialMathPropertyTests
        Private Const Seed As Integer = 20261217

        Public Shared Iterator Function VatInclusiveCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed)
            Dim rates = New Decimal() {0D, 0.05D, 0.12D, 0.15D}
            For i As Integer = 0 To 209
                Dim rate As Decimal = rates(i Mod rates.Length)
                Dim cents As Integer = rng.Next(0, 10000000)
                Dim gross As Decimal = CDec(cents) / 100D
                If i Mod 3 = 1 Then gross = -gross
                Yield New Object() {i, gross, rate}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(VatInclusiveCases))>
        Public Sub ExtractVatInclusive_CentQuantizedGross_PreservesConservationSymmetryAndBounds(
            caseIdx As Integer,
            gross As Decimal,
            vatRate As Decimal)

            Dim res = VatCalculator.ExtractVatInclusive(gross, vatRate)
            Dim negRes = VatCalculator.ExtractVatInclusive(-gross, vatRate)

            Assert.Equal(gross, res.NetExVat + res.VatAmount)
            Assert.Equal(-res.NetExVat, negRes.NetExVat)
            Assert.Equal(-res.VatAmount, negRes.VatAmount)
            Assert.Equal(Math.Round(res.NetExVat, 2, MidpointRounding.ToEven), res.NetExVat)

            If vatRate = 0D Then
                Assert.Equal(0D, res.VatAmount)
            Else
                Dim exactNet As Decimal = gross / (1D + vatRate)
                Assert.True(Math.Abs(res.NetExVat - exactNet) <= 0.005D, $"Case {caseIdx}: rounding error exceeded 0.005")
                If gross >= 0D Then
                    Assert.True(res.VatAmount >= 0D, $"Case {caseIdx}: VatAmount < 0 for non-negative gross")
                End If
            End If
        End Sub

        <Fact>
        Public Sub ExtractVatInclusive_MonotonicityAndExactMidpoints_Hold()
            Dim rng As New Random(Seed + 10)
            For i As Integer = 0 To 99
                Dim c1 As Integer = rng.Next(0, 500000)
                Dim c2 As Integer = c1 + rng.Next(0, 500000)
                Dim g1 As Decimal = CDec(c1) / 100D
                Dim g2 As Decimal = CDec(c2) / 100D
                Dim r1 = VatCalculator.ExtractVatInclusive(g1, 0.12D)
                Dim r2 = VatCalculator.ExtractVatInclusive(g2, 0.12D)
                Assert.True(r1.NetExVat <= r2.NetExVat)
                Assert.True(r1.VatAmount <= r2.VatAmount)
            Next

            ' Cent-quantized gross values whose gross / 1.12 hits exact .xx5 midpoints:
            ' 0.14 / 1.12 = 0.125 -> 0.12 (even); 0.42 / 1.12 = 0.375 -> 0.38 (even);
            ' 0.70 / 1.12 = 0.625 -> 0.62 (even); 0.98 / 1.12 = 0.875 -> 0.88 (even);
            ' 1.26 / 1.12 = 1.125 -> 1.12 (even)
            Dim midpointCases = New (Gross As Decimal, ExpectedNet As Decimal)() {
                (0.14D, 0.12D),
                (0.42D, 0.38D),
                (0.70D, 0.62D),
                (0.98D, 0.88D),
                (1.26D, 1.12D)
            }
            For Each mc In midpointCases
                Dim res = VatCalculator.ExtractVatInclusive(mc.Gross, 0.12D)
                Assert.Equal(mc.ExpectedNet, res.NetExVat)
                Assert.Equal(mc.Gross, res.NetExVat + res.VatAmount)
            Next

            ' 3-dp gross at 0% VAT rounds to 2-dp ToEven with zero VAT
            Dim zeroRateCases = New Decimal() {10.005D, 10.015D, 123.455D, -99.985D}
            For Each g In zeroRateCases
                Dim res = VatCalculator.ExtractVatInclusive(g, 0D)
                Assert.Equal(Math.Round(g, 2, MidpointRounding.ToEven), res.NetExVat)
                Assert.Equal(0D, res.VatAmount)
                Assert.Equal(Math.Round(g, 2, MidpointRounding.ToEven), res.NetExVat + res.VatAmount)
            Next
        End Sub

        Public Shared Iterator Function BalancedJournalCases() As IEnumerable(Of Object())
            Dim rng As New Random(Seed + 20)
            Dim codes = GlAccountCodes.AllSystemCodes.ToArray()
            For caseIdx As Integer = 0 To 154
                Dim totalCents As Integer = rng.Next(100, 1000000)
                Dim debitCount As Integer = rng.Next(1, 7)
                Dim creditCount As Integer = rng.Next(1, 7)

                Dim debitCents = PartitionCents(rng, totalCents, debitCount)
                Dim creditCents = PartitionCents(rng, totalCents, creditCount)

                Dim debits As New List(Of (Code As String, RawAmount As Decimal))()
                For Each c In debitCents
                    Dim code As String = codes(rng.Next(0, codes.Length))
                    Dim baseAmt As Decimal = CDec(c) / 100D
                    ' Add safe sub-cent noise in [-0.0049, +0.0049] preserving post-rounded cent value
                    Dim noise As Decimal = CDec(rng.Next(-49, 50)) / 10000D
                    debits.Add((code, baseAmt + noise))
                Next

                Dim credits As New List(Of (Code As String, RawAmount As Decimal))()
                For Each c In creditCents
                    Dim code As String = codes(rng.Next(0, codes.Length))
                    Dim baseAmt As Decimal = CDec(c) / 100D
                    Dim noise As Decimal = CDec(rng.Next(-49, 50)) / 10000D
                    credits.Add((code, baseAmt + noise))
                Next

                Dim perturbDelta As Decimal = If(caseIdx Mod 2 = 0, 0.01D, -0.01D)
                Yield New Object() {caseIdx, debits.ToArray(), credits.ToArray(), perturbDelta}
            Next
        End Function

        <Theory>
        <MemberData(NameOf(BalancedJournalCases))>
        Public Sub JournalPostingBuilder_SeededBalancedEntries_ConserveDrCrAndRejectPerturbation(
            caseIdx As Integer,
            debits As (Code As String, RawAmount As Decimal)(),
            credits As (Code As String, RawAmount As Decimal)(),
            perturbDelta As Decimal)

            Dim utcNow As New DateTime(2026, 12, 17, 4, 0, 0, DateTimeKind.Utc)
            Dim builder As New JournalPostingBuilder()
            For Each d In debits
                builder.AddDebit(d.Code, d.RawAmount)
            Next
            For Each c In credits
                builder.AddCredit(c.Code, c.RawAmount)
            Next

            Dim draft = builder.Build(
                JournalEntryType.Operational,
                "VISTA.Accounting",
                $"PROP-{caseIdx}",
                1,
                utcNow,
                "Property test balanced journal",
                "tester")

            Dim expectedTotal As Decimal = debits.Sum(Function(d) Math.Round(d.RawAmount, 2, MidpointRounding.ToEven))
            Assert.Equal(expectedTotal, draft.TotalDebit)
            Assert.Equal(debits.Length + credits.Length, draft.Lines.Count)
            Assert.True(draft.TotalDebit > 0D)
            Assert.Equal(draft.TotalDebit, draft.TotalCredit)
            Assert.Equal(draft.TotalDebit, draft.Lines.Sum(Function(l) l.Debit))
            Assert.Equal(draft.TotalCredit, draft.Lines.Sum(Function(l) l.Credit))
            For Each line In draft.Lines
                Dim isDebitOnly As Boolean = (line.Debit > 0D AndAlso line.Credit = 0D)
                Dim isCreditOnly As Boolean = (line.Credit > 0D AndAlso line.Debit = 0D)
                Assert.True(isDebitOnly Xor isCreditOnly, $"Case {caseIdx}: line is not strictly one-sided")
                Assert.Equal(Math.Round(line.Debit, 2, MidpointRounding.ToEven), line.Debit)
                Assert.Equal(Math.Round(line.Credit, 2, MidpointRounding.ToEven), line.Credit)
            Next

            ' Negative perturbation constrained so perturbed line stays >= 0.01D
            Dim perturbed As New JournalPostingBuilder()
            Dim firstRoundedDebit As Decimal = Math.Round(debits(0).RawAmount, 2, MidpointRounding.ToEven)
            Dim safeDelta As Decimal = If(firstRoundedDebit + perturbDelta >= 0.01D, perturbDelta, 0.01D)
            perturbed.AddDebit(debits(0).Code, firstRoundedDebit + safeDelta)
            For i As Integer = 1 To debits.Length - 1
                perturbed.AddDebit(debits(i).Code, debits(i).RawAmount)
            Next
            For Each c In credits
                perturbed.AddCredit(c.Code, c.RawAmount)
            Next

            Assert.Throws(Of InvalidOperationException)(
                Function() perturbed.Build(JournalEntryType.Operational, "VISTA.Accounting", $"UNBAL-{caseIdx}", 1, utcNow, "Unbalanced", "tester"))
        End Sub

        <Fact>
        Public Sub JournalPostingBuilder_NonPositivePostRoundedAmount_ThrowsArgumentOutOfRange()
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() New JournalPostingBuilder().AddDebit(GlAccountCodes.CashOnHand, 0.004D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() New JournalPostingBuilder().AddCredit(GlAccountCodes.CashOnHand, 0.004D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() New JournalPostingBuilder().AddDebit(GlAccountCodes.CashOnHand, 0D))
            Assert.Throws(Of ArgumentOutOfRangeException)(Function() New JournalPostingBuilder().AddCredit(GlAccountCodes.CashOnHand, -1.00D))
        End Sub

        Private Shared Function PartitionCents(rng As Random, totalCents As Integer, parts As Integer) As Integer()
            Dim res(parts - 1) As Integer
            Dim remaining As Integer = totalCents
            For i As Integer = 0 To parts - 2
                Dim maxTake As Integer = remaining - (parts - 1 - i)
                Dim take As Integer = If(maxTake <= 1, 1, rng.Next(1, maxTake + 1))
                res(i) = take
                remaining -= take
            Next
            res(parts - 1) = remaining
            Return res
        End Function
    End Class
End Namespace
