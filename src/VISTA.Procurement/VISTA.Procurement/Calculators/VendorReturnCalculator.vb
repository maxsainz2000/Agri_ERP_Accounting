Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance

Namespace Calculators
    ''' <summary>
    ''' Pure financial and GL-cost reversal calculator for Return-to-Vendor (RTV) lines.
    ''' </summary>
    Public NotInheritable Class VendorReturnCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeLine(
            quantityReturned As Integer,
            grossUnitCost As Decimal,
            exVatUnitCost As Decimal,
            vatClassification As VatTreatment,
            isVatRegistered As Boolean,
            vatRate As Decimal,
            batchQuantityRemaining As Integer,
            batchRemainingGlCost As Decimal) As VendorReturnLineCalcResult

            If quantityReturned <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(quantityReturned), "Quantity returned must be positive.")
            End If
            If batchQuantityRemaining <= 0 OrElse quantityReturned > batchQuantityRemaining Then
                Throw New ArgumentOutOfRangeException(NameOf(quantityReturned), "Quantity returned exceeds batch remaining quantity.")
            End If
            If grossUnitCost < 0D Then Throw New ArgumentOutOfRangeException(NameOf(grossUnitCost))
            If exVatUnitCost < 0D Then Throw New ArgumentOutOfRangeException(NameOf(exVatUnitCost))
            If vatRate < 0D Then Throw New ArgumentOutOfRangeException(NameOf(vatRate))
            If batchRemainingGlCost < 0D Then Throw New ArgumentOutOfRangeException(NameOf(batchRemainingGlCost))

            Dim grossLineTotal As Decimal = Math.Round(CDec(quantityReturned) * grossUnitCost, 2, MidpointRounding.ToEven)
            Dim vatableSalesReversal As Decimal = 0D
            Dim vatAmountReversal As Decimal = 0D

            If isVatRegistered AndAlso vatClassification = VatTreatment.Vatable Then
                Dim extracted As VatDecomposition = VatCalculator.ExtractVatInclusive(grossLineTotal, vatRate)
                vatableSalesReversal = extracted.NetExVat
                vatAmountReversal = extracted.VatAmount
            End If

            Dim roundedBatchGl As Decimal = Math.Round(batchRemainingGlCost, 2, MidpointRounding.ToEven)
            Dim glInventoryReversal As Decimal
            If quantityReturned = batchQuantityRemaining Then
                glInventoryReversal = roundedBatchGl
            Else
                Dim proportionalGl As Decimal = Math.Round(CDec(quantityReturned) * exVatUnitCost, 2, MidpointRounding.ToEven)
                glInventoryReversal = Math.Min(roundedBatchGl, proportionalGl)
            End If

            Dim roundingVariance As Decimal = Math.Round((grossLineTotal - vatAmountReversal) - glInventoryReversal, 2, MidpointRounding.ToEven)

            Return New VendorReturnLineCalcResult() With {
                .GrossLineTotal = grossLineTotal,
                .VatableSalesReversal = vatableSalesReversal,
                .VatAmountReversal = vatAmountReversal,
                .GlInventoryCostReversal = glInventoryReversal,
                .RoundingVariance = roundingVariance
            }
        End Function
    End Class
End Namespace
