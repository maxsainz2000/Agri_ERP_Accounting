Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Domain
Imports VISTA.Shared.Enums

Namespace Calculators
    Public NotInheritable Class RetailPricingCalculator
        Private Sub New()
        End Sub

        Public Shared Function EvaluateMargin(
            retailPrice As Decimal,
            fifoUnitCost As Decimal,
            defaultVatTreatment As VatTreatment,
            vatConfig As VatConfigSnapshot) As RetailMarginCheckResult

            If retailPrice < 0D Then
                Throw New ArgumentException("Retail price cannot be negative.", NameOf(retailPrice))
            End If
            If fifoUnitCost < 0D Then
                Throw New ArgumentException("FIFO unit cost cannot be negative.", NameOf(fifoUnitCost))
            End If
            If vatConfig Is Nothing Then
                Throw New ArgumentNullException(NameOf(vatConfig))
            End If
            If vatConfig.VatRate < 0D Then
                Throw New ArgumentException("VAT rate cannot be negative.", NameOf(vatConfig))
            End If
            If Not System.Enum.IsDefined(GetType(VatTreatment), defaultVatTreatment) Then
                Throw New ArgumentException("Invalid VAT treatment.", NameOf(defaultVatTreatment))
            End If

            Dim exVatPrice As Decimal
            If vatConfig.IsVatRegistered AndAlso defaultVatTreatment = VatTreatment.Vatable Then
                exVatPrice = Math.Round(retailPrice / (1D + vatConfig.VatRate), 4, MidpointRounding.ToEven)
            Else
                exVatPrice = retailPrice
            End If

            Dim isBelow As Boolean = (fifoUnitCost > 0D AndAlso exVatPrice < fifoUnitCost)
            Return New RetailMarginCheckResult() With {
                .IsBelowCost = isBelow,
                .ExVatRetailPrice = exVatPrice,
                .FifoUnitCost = fifoUnitCost,
                .UnitMargin = exVatPrice - fifoUnitCost
            }
        End Function
    End Class
End Namespace
