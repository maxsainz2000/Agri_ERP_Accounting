Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Finance
Imports Xunit

Namespace SharedTests
    Public Class VatCalculatorTests
        <Fact>
        Public Sub ExtractVatInclusive_Standard12Percent_UsesToEvenAndPreservesIdentity()
            Dim result As VatDecomposition = VatCalculator.ExtractVatInclusive(1344.00D, 0.12D)
            Assert.Equal(1200.00D, result.NetExVat)
            Assert.Equal(144.00D, result.VatAmount)
            Assert.Equal(1344.00D, result.NetExVat + result.VatAmount)
        End Sub

        <Fact>
        Public Sub ExtractVatInclusive_HalfCentMidpoint_RoundsToEven()
            ' 1.125 / 1.12 -> 1.004464... ; test exact .005 midpoint: 1.1256 -> 1.005 -> 1.00 (even)
            Dim resultEvenDown As VatDecomposition = VatCalculator.ExtractVatInclusive(1.1256D, 0.12D)
            Assert.Equal(1.00D, resultEvenDown.NetExVat)
            Assert.Equal(0.1256D, resultEvenDown.VatAmount)

            ' 1.1368 / 1.12 = 1.015 -> rounds to 1.02 (even)
            Dim resultEvenUp As VatDecomposition = VatCalculator.ExtractVatInclusive(1.1368D, 0.12D)
            Assert.Equal(1.02D, resultEvenUp.NetExVat)
            Assert.Equal(0.1168D, resultEvenUp.VatAmount)
        End Sub

        <Fact>
        Public Sub ExtractVatInclusive_NegativeReturnAmount_IsSymmetric()
            Dim result As VatDecomposition = VatCalculator.ExtractVatInclusive(-1276.80D, 0.12D)
            Assert.Equal(-1140.00D, result.NetExVat)
            Assert.Equal(-136.80D, result.VatAmount)
        End Sub

        <Fact>
        Public Sub ExtractVatInclusive_ZeroVatRate_ReturnsZeroVat()
            Dim result As VatDecomposition = VatCalculator.ExtractVatInclusive(623.205D, 0D)
            Assert.Equal(623.20D, result.NetExVat)
            Assert.Equal(0D, result.VatAmount)
        End Sub

        <Fact>
        Public Sub ExtractVatInclusive_NegativeVatRate_ThrowsArgumentOutOfRange()
            Assert.Throws(Of ArgumentOutOfRangeException)(
                Sub()
                    Dim unused = VatCalculator.ExtractVatInclusive(100D, -0.01D)
                End Sub)
        End Sub
    End Class
End Namespace
