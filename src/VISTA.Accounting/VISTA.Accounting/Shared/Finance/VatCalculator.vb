Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Finance
    ''' <summary>
    ''' Net ex-VAT amount and VAT component extracted from a VAT-inclusive gross amount.
    ''' </summary>
    Public Structure VatDecomposition
        Public ReadOnly Property NetExVat As Decimal
        Public ReadOnly Property VatAmount As Decimal

        Public Sub New(netExVat As Decimal, vatAmount As Decimal)
            Me.NetExVat = netExVat
            Me.VatAmount = vatAmount
        End Sub
    End Structure

    ''' <summary>
    ''' Pure Decimal VAT arithmetic using standard banker's rounding (MidpointRounding.ToEven).
    ''' </summary>
    Public NotInheritable Class VatCalculator
        Private Sub New()
        End Sub

        Public Shared Function ExtractVatInclusive(grossAmount As Decimal, vatRate As Decimal) As VatDecomposition
            If vatRate < 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(vatRate), "VAT rate cannot be negative.")
            End If

            If vatRate = 0D Then
                Dim roundedGross As Decimal = Math.Round(grossAmount, 2, MidpointRounding.ToEven)
                Return New VatDecomposition(roundedGross, 0D)
            End If

            Dim netExVat As Decimal = Math.Round(grossAmount / (1D + vatRate), 2, MidpointRounding.ToEven)
            Dim vatAmount As Decimal = grossAmount - netExVat
            Return New VatDecomposition(netExVat, vatAmount)
        End Function
    End Class
End Namespace
