Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Procurement.Domain
Imports VISTA.Shared.Enums

Namespace Calculators
    ''' <summary>
    ''' Pure Decimal costing and 20% ex-VAT retail auto-markup calculator for goods intake.
    ''' </summary>
    Public NotInheritable Class PurchasePriceCalculator
        Public Const AutoMarkupMultiplier As Decimal = 1.20D

        Private Sub New()
        End Sub

        Public Shared Function ComputeBatchUnitCost(
            grossUnitCost As Decimal,
            lineVatClassification As VatTreatment,
            vatConfig As VatConfigSnapshot) As Decimal

            If vatConfig Is Nothing Then
                Throw New ArgumentNullException(NameOf(vatConfig))
            End If
            If grossUnitCost < 0.01D Then
                Throw New ArgumentOutOfRangeException(NameOf(grossUnitCost), "Gross unit cost must be at least 0.01.")
            End If
            If vatConfig.VatRate < 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(vatConfig), "VAT rate cannot be negative.")
            End If

            If vatConfig.IsVatRegistered AndAlso lineVatClassification = VatTreatment.Vatable Then
                Return Math.Round(grossUnitCost / (1D + vatConfig.VatRate), 4, MidpointRounding.ToEven)
            End If

            Return Math.Round(grossUnitCost, 4, MidpointRounding.ToEven)
        End Function

        Public Shared Function EvaluateRetailAutoMarkup(
            currentRetailPrice As Decimal,
            batchUnitCost As Decimal,
            productDefaultVatTreatment As VatTreatment,
            vatConfig As VatConfigSnapshot) As IntakePricingDecision

            If vatConfig Is Nothing Then
                Throw New ArgumentNullException(NameOf(vatConfig))
            End If
            If currentRetailPrice < 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(currentRetailPrice), "Current retail price cannot be negative.")
            End If
            If batchUnitCost < 0.01D Then
                Throw New ArgumentOutOfRangeException(NameOf(batchUnitCost), "Batch unit cost must be at least 0.01.")
            End If
            If vatConfig.VatRate < 0D Then
                Throw New ArgumentOutOfRangeException(NameOf(vatConfig), "VAT rate cannot be negative.")
            End If

            Dim roundedBatchCost As Decimal = Math.Round(batchUnitCost, 4, MidpointRounding.ToEven)
            Dim shouldUpdate As Boolean
            Dim newRetailPrice As Decimal

            If vatConfig.IsVatRegistered AndAlso productDefaultVatTreatment = VatTreatment.Vatable Then
                Dim exVatRetail As Decimal = Math.Round(currentRetailPrice / (1D + vatConfig.VatRate), 4, MidpointRounding.ToEven)
                If exVatRetail < roundedBatchCost Then
                    shouldUpdate = True
                    newRetailPrice = Math.Max(
                        0.01D,
                        Math.Round(roundedBatchCost * AutoMarkupMultiplier * (1D + vatConfig.VatRate), 2, MidpointRounding.ToEven))
                Else
                    shouldUpdate = False
                    newRetailPrice = currentRetailPrice
                End If
            Else
                If currentRetailPrice < roundedBatchCost Then
                    shouldUpdate = True
                    newRetailPrice = Math.Max(
                        0.01D,
                        Math.Round(roundedBatchCost * AutoMarkupMultiplier, 2, MidpointRounding.ToEven))
                Else
                    shouldUpdate = False
                    newRetailPrice = currentRetailPrice
                End If
            End If

            Return New IntakePricingDecision() With {
                .BatchUnitCost = roundedBatchCost,
                .OldRetailPrice = currentRetailPrice,
                .NewRetailPrice = newRetailPrice,
                .ShouldUpdateRetailPrice = shouldUpdate
            }
        End Function
    End Class
End Namespace
