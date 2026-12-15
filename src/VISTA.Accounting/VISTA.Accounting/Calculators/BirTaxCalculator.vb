Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Accounting.Domain
Imports VISTA.Shared.Enums

Namespace Calculators
    ''' <summary>
    ''' Pure BIR Form 2550M / 2550Q / 2551Q tax return calculator.
    ''' </summary>
    Public NotInheritable Class BirTaxCalculator
        Private Sub New()
        End Sub

        Public Shared Function ComputeVatReturn(
            formType As BirFormType,
            expectedIsVatRegistered As Boolean,
            vatConfig As VatConfigurationSnapshot,
            sales As IReadOnlyList(Of VatSourceSaleLine),
            purchases As IReadOnlyList(Of VatSourcePurchaseLine)) As VatReturn

            If Not System.Enum.IsDefined(GetType(BirFormType), formType) Then
                Throw New ArgumentOutOfRangeException(NameOf(formType), "Undefined BirFormType value.")
            End If
            If vatConfig Is Nothing Then Throw New ArgumentNullException(NameOf(vatConfig))
            If sales Is Nothing Then Throw New ArgumentNullException(NameOf(sales))
            If purchases Is Nothing Then Throw New ArgumentNullException(NameOf(purchases))

            If formType = BirFormType.Form2551Q Then
                Return ComputePercentageTaxReturn(vatConfig, expectedIsVatRegistered, sales)
            End If

            If Not expectedIsVatRegistered Then
                Throw New InvalidOperationException($"BIR Form {formType} requires a VAT-registered configuration.")
            End If

            Dim lines As New List(Of VatReturnLine)(sales.Count + purchases.Count)

            Dim totalVatableSales As Decimal = 0D
            Dim totalVatExemptSales As Decimal = 0D
            Dim totalZeroRatedSales As Decimal = 0D
            Dim totalOutputVat As Decimal = 0D

            Dim monthBuckets(2) As VatReturnMonthSubtotal
            If formType = BirFormType.Form2550Q Then
                For i As Integer = 0 To 2
                    monthBuckets(i) = New VatReturnMonthSubtotal() With {.MonthNumber = i + 1}
                Next
            End If

            For Each sale As VatSourceSaleLine In sales
                Dim vatable As Decimal = Math.Round(sale.VatableAmount, 2, MidpointRounding.ToEven)
                Dim exempt As Decimal = Math.Round(sale.VatExemptAmount, 2, MidpointRounding.ToEven)
                Dim zeroRated As Decimal = Math.Round(sale.ZeroRatedAmount, 2, MidpointRounding.ToEven)
                Dim outputVat As Decimal = Math.Round(sale.OutputVat, 2, MidpointRounding.ToEven)

                totalVatableSales += vatable
                totalVatExemptSales += exempt
                totalZeroRatedSales += zeroRated
                totalOutputVat += outputVat

                lines.Add(New VatReturnLine() With {
                    .SourceModule = "POS",
                    .SourceTable = "Acc_RevenueRecords",
                    .SourceRowId = sale.SourceRowId,
                    .TransactionDate = AccountingDateNormalization.EnsureUtc(sale.TransactionDate),
                    .VatableAmount = vatable,
                    .VatExemptAmount = exempt,
                    .ZeroRatedAmount = zeroRated,
                    .OutputVat = outputVat,
                    .InputVat = 0D,
                    .Treatment = sale.Treatment
                })

                If formType = BirFormType.Form2550Q Then
                    Dim mIdx As Integer = AccountingDateNormalization.GetManilaMonthNumberInQuarter(sale.TransactionDate) - 1
                    monthBuckets(mIdx).VatableSales += vatable
                    monthBuckets(mIdx).VatExemptSales += exempt
                    monthBuckets(mIdx).ZeroRatedSales += zeroRated
                    monthBuckets(mIdx).OutputVat += outputVat
                End If
            Next

            Dim totalVatablePurchases As Decimal = 0D
            Dim totalInputVat As Decimal = 0D

            For Each pur As VatSourcePurchaseLine In purchases
                Dim vatable As Decimal = 0D
                Dim exempt As Decimal = 0D
                Dim zeroRated As Decimal = 0D
                Dim inputVat As Decimal = 0D

                Select Case pur.VatClassification
                    Case VatTreatment.Vatable
                        vatable = Math.Round(pur.VatableSales, 2, MidpointRounding.ToEven)
                        inputVat = Math.Round(pur.VatAmount, 2, MidpointRounding.ToEven)
                        totalVatablePurchases += vatable
                        totalInputVat += inputVat
                    Case VatTreatment.Exempt
                        exempt = Math.Round(pur.QuantityReceived * pur.UnitCost, 2, MidpointRounding.ToEven)
                    Case VatTreatment.ZeroRated
                        zeroRated = Math.Round(pur.QuantityReceived * pur.UnitCost, 2, MidpointRounding.ToEven)
                End Select

                lines.Add(New VatReturnLine() With {
                    .SourceModule = "Procurement",
                    .SourceTable = If(String.IsNullOrWhiteSpace(pur.SourceTable), "Pur_GoodsReceiptLines", pur.SourceTable),
                    .SourceRowId = pur.SourceRowId,
                    .TransactionDate = AccountingDateNormalization.EnsureUtc(pur.TransactionDate),
                    .VatableAmount = vatable,
                    .VatExemptAmount = exempt,
                    .ZeroRatedAmount = zeroRated,
                    .OutputVat = 0D,
                    .InputVat = inputVat,
                    .Treatment = pur.VatClassification
                })
            Next

            Dim vatPayable As Decimal = Math.Round(totalOutputVat - totalInputVat, 2, MidpointRounding.ToEven)
            Dim subtotals As IReadOnlyList(Of VatReturnMonthSubtotal) = If(
                formType = BirFormType.Form2550Q,
                DirectCast(monthBuckets, IReadOnlyList(Of VatReturnMonthSubtotal)),
                Array.Empty(Of VatReturnMonthSubtotal)())

            Return New VatReturn() With {
                .PeriodType = If(formType = BirFormType.Form2550M, VatReturnPeriodType.Monthly, VatReturnPeriodType.Quarterly),
                .FormType = formType,
                .TotalVatableSales = totalVatableSales,
                .TotalVatExemptSales = totalVatExemptSales,
                .TotalZeroRatedSales = totalZeroRatedSales,
                .TotalOutputVat = totalOutputVat,
                .TotalVatablePurchases = totalVatablePurchases,
                .TotalInputVat = totalInputVat,
                .VatPayable = vatPayable,
                .IsVatRegisteredSnapshot = expectedIsVatRegistered,
                .TotalLineCount = lines.Count,
                .MonthlySubtotals = subtotals,
                .Lines = lines
            }
        End Function

        Private Shared Function ComputePercentageTaxReturn(
            vatConfig As VatConfigurationSnapshot,
            expectedIsVatRegistered As Boolean,
            sales As IReadOnlyList(Of VatSourceSaleLine)) As VatReturn

            If expectedIsVatRegistered Then
                Throw New InvalidOperationException("BIR Form 2551Q (Non-VAT Percentage Tax) cannot be generated while VAT-registered.")
            End If

            Dim monthBuckets(2) As VatReturnMonthSubtotal
            For i As Integer = 0 To 2
                monthBuckets(i) = New VatReturnMonthSubtotal() With {.MonthNumber = i + 1}
            Next

            Dim lines As New List(Of VatReturnLine)(sales.Count)
            Dim totalExemptSales As Decimal = 0D

            For Each sale As VatSourceSaleLine In sales
                If sale.OutputVat <> 0D OrElse sale.Treatment = VatTreatment.Vatable Then
                    Throw New InvalidOperationException("BIR Form 2551Q cannot include VATable sales or non-zero Output VAT.")
                End If

                Dim exemptAmount As Decimal = Math.Round(sale.NetAmount, 2, MidpointRounding.ToEven)
                totalExemptSales += exemptAmount

                lines.Add(New VatReturnLine() With {
                    .SourceModule = "POS",
                    .SourceTable = "Acc_RevenueRecords",
                    .SourceRowId = sale.SourceRowId,
                    .TransactionDate = AccountingDateNormalization.EnsureUtc(sale.TransactionDate),
                    .VatableAmount = 0D,
                    .VatExemptAmount = exemptAmount,
                    .ZeroRatedAmount = 0D,
                    .OutputVat = 0D,
                    .InputVat = 0D,
                    .Treatment = VatTreatment.Exempt
                })

                Dim mIdx As Integer = AccountingDateNormalization.GetManilaMonthNumberInQuarter(sale.TransactionDate) - 1
                monthBuckets(mIdx).VatExemptSales += exemptAmount
            Next

            Dim percentageTax As Decimal = Math.Round(totalExemptSales * vatConfig.NonVatPercentageTaxRate, 2, MidpointRounding.ToEven)

            Return New VatReturn() With {
                .PeriodType = VatReturnPeriodType.Quarterly,
                .FormType = BirFormType.Form2551Q,
                .TotalVatableSales = 0D,
                .TotalVatExemptSales = totalExemptSales,
                .TotalZeroRatedSales = 0D,
                .TotalOutputVat = 0D,
                .TotalVatablePurchases = 0D,
                .TotalInputVat = 0D,
                .VatPayable = percentageTax,
                .IsVatRegisteredSnapshot = False,
                .TotalLineCount = lines.Count,
                .MonthlySubtotals = monthBuckets,
                .Lines = lines
            }
        End Function
    End Class
End Namespace
