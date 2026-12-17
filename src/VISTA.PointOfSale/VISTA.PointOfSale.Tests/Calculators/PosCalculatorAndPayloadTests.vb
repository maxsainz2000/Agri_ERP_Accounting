Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text.Json
Imports VISTA.PointOfSale.Calculators
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Printing
Imports VISTA.Shared.Enums
Imports Xunit

Namespace Calculators
    Public Class PosCalculatorAndPayloadTests
        Private Shared Function MakeVatConfig(isVat As Boolean, Optional vatRate As Decimal = 0.12D) As VatConfiguration
            Return New VatConfiguration() With {
                .Id = 1,
                .IsVatRegistered = isVat,
                .VatRate = vatRate,
                .NonVatPercentageTaxRate = 0.03D,
                .BusinessTIN = If(isVat, "123-456-789-000", Nothing),
                .BusinessName = "Villon Farm Supply",
                .BusinessAddress = "Bukidnon"
            }
        End Function

        <Fact>
        Public Sub ComputeCheckoutLines_ValidatesArguments()
            Dim cfg = MakeVatConfig(True)
            Dim validLine As New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 100D, .Treatment = VatTreatment.Vatable}

            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines(Nothing, 0D, cfg))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines(Array.Empty(Of CheckoutCalculationInput)(), 0D, cfg))
            Assert.Throws(Of ArgumentNullException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({validLine}, 0D, Nothing))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({validLine}, -1D, cfg))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({validLine}, 1.234D, cfg))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({validLine}, 101D, cfg))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({CType(Nothing, CheckoutCalculationInput)}, 0D, cfg))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 0, .UnitPrice = 10D}}, 0D, cfg))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeCheckoutLines({New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = -5D}}, 0D, cfg))
        End Sub

        <Fact>
        Public Sub ComputeCheckoutLines_ZeroDiscountAndZeroSubtotal_ShortCircuit()
            Dim cfg = MakeVatConfig(True)
            Dim zeroPrice = New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 2, .UnitPrice = 0D, .Treatment = VatTreatment.Vatable}
            Dim resZeroSub = PosVatAndDiscountCalculator.ComputeCheckoutLines({zeroPrice}, 0D, cfg)
            Assert.Equal(0D, resZeroSub.SubTotal)
            Assert.Equal(0D, resZeroSub.GrandTotal)
            Assert.Equal(0D, resZeroSub.Lines(0).AllocatedDiscount)

            Dim singleLine = New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 112D, .Treatment = VatTreatment.Vatable}
            Dim resSingle = PosVatAndDiscountCalculator.ComputeCheckoutLines({singleLine}, 12D, cfg)
            Assert.Equal(12D, resSingle.Lines(0).AllocatedDiscount)
            Assert.Equal(100D, resSingle.GrandTotal)
        End Sub

        <Fact>
        Public Sub ComputeCheckoutLines_MixedVatProrationAndNonVatEffectiveTreatment()
            Dim lines = {
                New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 1344D, .Treatment = VatTreatment.Vatable},
                New CheckoutCalculationInput() With {.ProductId = 2, .Quantity = 1, .UnitPrice = 656D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 3, .Quantity = 1, .UnitPrice = 100D, .Treatment = VatTreatment.ZeroRated}
            }

            Dim vatRes = PosVatAndDiscountCalculator.ComputeCheckoutLines(lines, 100D, MakeVatConfig(True))
            Assert.Equal(2100D, vatRes.SubTotal)
            Assert.Equal(100D, vatRes.DiscountAmount)
            Assert.Equal(2000D, vatRes.GrandTotal)
            Assert.Equal(100D, vatRes.Lines.Sum(Function(l) l.AllocatedDiscount))
            Assert.Equal(VatTreatment.Vatable, vatRes.Lines(0).EffectiveTreatment)
            Assert.Equal(VatTreatment.Exempt, vatRes.Lines(1).EffectiveTreatment)
            Assert.Equal(VatTreatment.ZeroRated, vatRes.Lines(2).EffectiveTreatment)
            Assert.Equal(1142.86D, vatRes.VatableSales)
            Assert.Equal(624.76D, vatRes.VatExemptSales)
            Assert.Equal(95.24D, vatRes.ZeroRatedSales)
            Assert.Equal(137.14D, vatRes.VatAmount)
            Assert.Equal(vatRes.VatableSales, vatRes.Lines.Sum(Function(l) l.VatableAmount))
            Assert.Equal(vatRes.VatExemptSales, vatRes.Lines.Sum(Function(l) l.VatExemptAmount))
            Assert.Equal(vatRes.ZeroRatedSales, vatRes.Lines.Sum(Function(l) l.ZeroRatedAmount))
            Assert.Equal(vatRes.VatAmount, vatRes.Lines.Sum(Function(l) l.OutputVat))

            ' MidpointRounding.ToEven discount proration: 0.01 * 100/200 = 0.005 -> 0.00 (even); 0.03 * 100/200 = 0.015 -> 0.02 (even)
            Dim evenDown = PosVatAndDiscountCalculator.ComputeCheckoutLines({
                New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 100.00D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 2, .Quantity = 1, .UnitPrice = 100.00D, .Treatment = VatTreatment.Exempt}
            }, 0.01D, MakeVatConfig(True))
            Assert.Equal(0.00D, evenDown.Lines(0).AllocatedDiscount)
            Assert.Equal(0.01D, evenDown.Lines(1).AllocatedDiscount)

            Dim evenUp = PosVatAndDiscountCalculator.ComputeCheckoutLines({
                New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 100.00D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 2, .Quantity = 1, .UnitPrice = 100.00D, .Treatment = VatTreatment.Exempt}
            }, 0.03D, MakeVatConfig(True))
            Assert.Equal(0.02D, evenUp.Lines(0).AllocatedDiscount)
            Assert.Equal(0.01D, evenUp.Lines(1).AllocatedDiscount)

            Dim nonVatRes = PosVatAndDiscountCalculator.ComputeCheckoutLines(lines, 0D, MakeVatConfig(False))
            Assert.All(nonVatRes.Lines, Sub(l)
                                            Assert.Equal(VatTreatment.Exempt, l.EffectiveTreatment)
                                            Assert.Equal(0D, l.OutputVat)
                                            Assert.Equal(l.NetAmount, l.VatExemptAmount)
                                        End Sub)
            Assert.Equal(2100D, nonVatRes.VatExemptSales)
            Assert.Equal(0D, nonVatRes.VatAmount)
        End Sub

        <Fact>
        Public Sub ComputeCheckoutLines_ClampingRedistribution_ConservesFullDiscount()
            ' Last line is tiny (0.01) while earlier lines have headroom, forcing backward residual redistribution.
            Dim lines = {
                New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 50D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 2, .Quantity = 1, .UnitPrice = 50D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 3, .Quantity = 1, .UnitPrice = 0.01D, .Treatment = VatTreatment.Exempt}
            }
            Dim res = PosVatAndDiscountCalculator.ComputeCheckoutLines(lines, 100.01D, MakeVatConfig(False))
            Assert.Equal(100.01D, res.Lines.Sum(Function(l) l.AllocatedDiscount))
            Assert.Equal(0D, res.GrandTotal)

            ' Partial discount where line 1 absorbs residual and loop exits early at index 0 (residual <= 0D)
            Dim lines2 = {
                New CheckoutCalculationInput() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 10D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 2, .Quantity = 1, .UnitPrice = 90D, .Treatment = VatTreatment.Exempt},
                New CheckoutCalculationInput() With {.ProductId = 3, .Quantity = 1, .UnitPrice = 0.01D, .Treatment = VatTreatment.Exempt}
            }
            Dim res2 = PosVatAndDiscountCalculator.ComputeCheckoutLines(lines2, 95D, MakeVatConfig(False))
            Assert.Equal(95D, res2.Lines.Sum(Function(l) l.AllocatedDiscount))
        End Sub

        <Fact>
        Public Sub ComputeReturnAmounts_MultiStepPartialAndFinalCapping()
            Dim vatableLine As New SalesTransactionLine() With {
                .ProductId = 1, .Quantity = 3, .UnitPrice = 100D, .DiscountAmount = 10D, .LineTotal = 290D,
                .Treatment = VatTreatment.Vatable, .VatableAmount = 258.93D, .OutputVat = 31.07D
            }
            Dim prior0 As New PriorReturnAndReversalTotals()

            Assert.Throws(Of ArgumentNullException)(Function() PosVatAndDiscountCalculator.ComputeReturnAmounts(Nothing, True, 0.12D, 1, prior0))
            Assert.Throws(Of ArgumentNullException)(Function() PosVatAndDiscountCalculator.ComputeReturnAmounts(vatableLine, True, 0.12D, 1, Nothing))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeReturnAmounts(vatableLine, True, 0.12D, 0, prior0))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.ComputeReturnAmounts(vatableLine, True, 0.12D, 4, prior0))

            Dim step1 = PosVatAndDiscountCalculator.ComputeReturnAmounts(vatableLine, True, 0.12D, 1, prior0)
            Assert.Equal(96.67D, step1.RefundNet)
            Assert.Equal(step1.RefundNet, step1.VatableReversal + step1.OutputVatReversal)

            Dim prior1 As New PriorReturnAndReversalTotals() With {
                .PriorReturnedQty = 1, .PriorRefundedNet = step1.RefundNet, .PriorRevGross = step1.GrossReversal,
                .PriorRevDiscount = step1.DiscountReversal, .PriorRevVatable = step1.VatableReversal, .PriorRevOutputVat = step1.OutputVatReversal
            }
            Dim step2 = PosVatAndDiscountCalculator.ComputeReturnAmounts(vatableLine, True, 0.12D, 2, prior1)
            Assert.Equal(290D, step1.RefundNet + step2.RefundNet)
            Assert.Equal(258.93D, step1.VatableReversal + step2.VatableReversal)
            Assert.Equal(31.07D, step1.OutputVatReversal + step2.OutputVatReversal)

            ' Exempt and ZeroRated partial returns
            Dim zeroLine As New SalesTransactionLine() With {.ProductId = 2, .Quantity = 2, .UnitPrice = 50D, .LineTotal = 100D, .Treatment = VatTreatment.ZeroRated, .ZeroRatedAmount = 100D}
            Dim zeroPartial = PosVatAndDiscountCalculator.ComputeReturnAmounts(zeroLine, True, 0.12D, 1, prior0)
            Assert.Equal(50D, zeroPartial.ZeroRatedReversal)

            Dim exemptLine As New SalesTransactionLine() With {.ProductId = 3, .Quantity = 2, .UnitPrice = 50D, .LineTotal = 100D, .Treatment = VatTreatment.Exempt, .VatExemptAmount = 100D}
            Dim exemptPartial = PosVatAndDiscountCalculator.ComputeReturnAmounts(exemptLine, False, 0.12D, 1, prior0)
            Assert.Equal(50D, exemptPartial.ExemptReversal)

            ' Partial Vatable return where remaining OutputVat is tighter than extracted VAT (outputVatRev > remOutputVat)
            Dim priorTightVat As New PriorReturnAndReversalTotals() With {
                .PriorReturnedQty = 1, .PriorRefundedNet = 96.67D, .PriorRevGross = 100D,
                .PriorRevDiscount = 3.33D, .PriorRevVatable = 80D, .PriorRevOutputVat = 29D
            }
            Dim tightVatRes = PosVatAndDiscountCalculator.ComputeReturnAmounts(vatableLine, True, 0.12D, 1, priorTightVat)
            Assert.Equal(2.07D, tightVatRes.OutputVatReversal)
            Assert.Equal(tightVatRes.RefundNet, tightVatRes.VatableReversal + tightVatRes.OutputVatReversal)
        End Sub

        <Fact>
        Public Sub BuildRestockPlan_SkipsPriorAndRejectsOverflow()
            Dim cogsRows = {
                New SaleCogsRecord() With {.Id = 5, .BatchId = 99, .QuantityDeducted = 0, .UnitCost = 75D},
                New SaleCogsRecord() With {.Id = 10, .BatchId = 100, .QuantityDeducted = 2, .UnitCost = 80D},
                New SaleCogsRecord() With {.Id = 20, .BatchId = 200, .QuantityDeducted = 3, .UnitCost = 90D},
                New SaleCogsRecord() With {.Id = 30, .BatchId = 300, .QuantityDeducted = 4, .UnitCost = 95D}
            }

            Assert.Throws(Of ArgumentNullException)(Function() PosVatAndDiscountCalculator.BuildRestockPlan(Nothing, 0, 1))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.BuildRestockPlan(cogsRows, -1, 1))
            Assert.Throws(Of ArgumentException)(Function() PosVatAndDiscountCalculator.BuildRestockPlan(cogsRows, 0, 0))
            Assert.Throws(Of InvalidOperationException)(Function() PosVatAndDiscountCalculator.BuildRestockPlan(cogsRows, 7, 3))

            Dim plan = PosVatAndDiscountCalculator.BuildRestockPlan(cogsRows, 1, 3)
            Assert.Equal(2, plan.Count)
            Assert.Equal(100, plan(0).BatchId)
            Assert.Equal(1, plan(0).QuantityToRestore)
            Assert.Equal(80D, plan(0).CogsToRestore)
            Assert.Equal(200, plan(1).BatchId)
            Assert.Equal(2, plan(1).QuantityToRestore)
            Assert.Equal(180D, plan(1).CogsToRestore)
        End Sub

        <Fact>
        Public Sub CanonicalPayloadAndHash_NormalizesMicrosecondTinScaleAndOrder()
            Dim issueUtc As New DateTime(2026, 11, 29, 8, 30, 15, DateTimeKind.Utc)
            issueUtc = issueUtc.AddTicks(1234567)

            Dim receipt As New OfficialReceipt() With {
                .Id = 1, .TransactionId = 42, .ReceiptNumber = "OR-2026-0001",
                .BusinessName = "Villon Farm Supply", .BusinessTIN = Nothing,
                .IssueDate = issueUtc, .TotalAmount = 1900D, .VatAmount = 136.8D, .IsVatRegistered = True
            }
            Dim lines = {
                New SalesTransactionLine() With {.ProductId = 11, .Quantity = 1, .UnitPrice = 656D, .LineTotal = 623.2D},
                New SalesTransactionLine() With {.ProductId = 1, .Quantity = 1, .UnitPrice = 1344D, .LineTotal = 1276.8D}
            }

            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(Nothing, lines))
            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, Nothing))
            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(Nothing, "0"))
            Assert.Throws(Of ArgumentNullException)(Function() CanonicalReceiptPayloadBuilder.ComputeIntegrityHash("{}", Nothing))

            Dim payload As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, lines)
            Using doc = JsonDocument.Parse(payload)
                Assert.Equal("OR-2026-0001", doc.RootElement.GetProperty("ReceiptNumber").GetString())
                Assert.Equal("2026-11-29T08:30:15.123456Z", doc.RootElement.GetProperty("IssueDate").GetString())
                Assert.Equal(42, doc.RootElement.GetProperty("TransactionId").GetInt32())
                Assert.Equal(String.Empty, doc.RootElement.GetProperty("BusinessTIN").GetString())
                Assert.Equal("1900.0000", doc.RootElement.GetProperty("TotalAmount").GetString())
                Assert.Equal("136.8000", doc.RootElement.GetProperty("VatAmount").GetString())
                Dim items = doc.RootElement.GetProperty("Items")
                Assert.Equal(1, items(0).GetProperty("ProductId").GetInt32())
                Assert.Equal(1, items(0).GetProperty("Qty").GetInt32())
                Assert.Equal("1344.0000", items(0).GetProperty("UnitPrice").GetString())
                Assert.Equal("1276.8000", items(0).GetProperty("LineTotal").GetString())
                Assert.Equal(11, items(1).GetProperty("ProductId").GetInt32())
                Assert.Equal(1, items(1).GetProperty("Qty").GetInt32())
                Assert.Equal("656.0000", items(1).GetProperty("UnitPrice").GetString())
                Assert.Equal("623.2000", items(1).GetProperty("LineTotal").GetString())
            End Using

            receipt.BusinessTIN = "   "
            Dim payloadBlankTin As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, lines)
            Using docBlank = JsonDocument.Parse(payloadBlankTin)
                Assert.Equal(String.Empty, docBlank.RootElement.GetProperty("BusinessTIN").GetString())
            End Using

            receipt.BusinessTIN = " 123-456-789-000 "
            receipt.ReceiptNumber = Nothing
            Dim payloadWithTin As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, lines)
            Using doc2 = JsonDocument.Parse(payloadWithTin)
                Assert.Equal(String.Empty, doc2.RootElement.GetProperty("ReceiptNumber").GetString())
                Assert.Equal("123-456-789-000", doc2.RootElement.GetProperty("BusinessTIN").GetString())
            End Using

            Dim hash1 As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(payload, New String("0"c, 64))
            Dim hash2 As String = CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(payload, New String("0"c, 64))
            Assert.Equal(64, hash1.Length)
            Assert.Equal(hash1, hash2)

            ' Cross-app golden SHA-256 vector (shared with VISTA.Accounting)
            receipt.ReceiptNumber = "OR-2026-0001"
            receipt.BusinessTIN = " 123-456-789-000 "
            Dim goldenPayload As String = CanonicalReceiptPayloadBuilder.BuildCanonicalPayload(receipt, lines)
            Const expectedGoldenPayload As String = "{""ReceiptNumber"":""OR-2026-0001"",""IssueDate"":""2026-11-29T08:30:15.123456Z"",""TransactionId"":42,""BusinessTIN"":""123-456-789-000"",""TotalAmount"":""1900.0000"",""VatAmount"":""136.8000"",""Items"":[{""ProductId"":1,""Qty"":1,""UnitPrice"":""1344.0000"",""LineTotal"":""1276.8000""},{""ProductId"":11,""Qty"":1,""UnitPrice"":""656.0000"",""LineTotal"":""623.2000""}]}"
            Assert.Equal(expectedGoldenPayload, goldenPayload)
            Assert.Equal(
                "232eb73881754d131844566824aec53a25c8edd895d01f0894414a518410a148",
                CanonicalReceiptPayloadBuilder.ComputeIntegrityHash(goldenPayload, New String("0"c, 64)))
        End Sub

        <Fact>
        Public Sub BirReceiptComposer_HandlesVatNonVatAndVoidedHeaders()
            Dim issueUtc As New DateTime(2026, 11, 29, 4, 0, 0, DateTimeKind.Utc)
            Dim tx As New SalesTransaction() With {
                .Id = 1, .TransactionNumber = "TX-POS-01-2026-0001", .TerminalId = "POS-01",
                .PaymentMethod = PaymentMethod.Cash, .SubTotal = 1000D, .TotalAmount = 1000D,
                .AmountTendered = 1000D, .ChangeAmount = 0D, .VatableSales = 892.86D,
                .VatRateSnapshot = 0.12D, .IsVatRegisteredSnapshot = True, .IsVoided = True, .VoidReason = "Key error",
                .Lines = {New SalesTransactionLine() With {.ProductId = 1, .ProductName = "Fertilizer", .Quantity = 1, .UnitPrice = 1000D, .LineTotal = 1000D}}
            }

            Dim vatReceiptMissingTin As New OfficialReceipt() With {.Id = 1, .TransactionId = 1, .ReceiptNumber = "OR-2026-0001", .BusinessName = "Villon", .IsVatRegistered = True, .IssueDate = issueUtc}
            Assert.Throws(Of InvalidOperationException)(Function() BirCompliantReceiptBodyComposer.Compose(vatReceiptMissingTin, tx))

            Dim vatReceipt As New OfficialReceipt() With {.Id = 1, .TransactionId = 1, .ReceiptNumber = "OR-2026-0001", .BusinessName = "Villon", .BusinessTIN = "123-456-789-000", .IsVatRegistered = True, .IssueDate = issueUtc, .TotalAmount = 1000D, .VatAmount = 107.14D, .CreatedBy = "cashier"}
            Dim vatModel = BirCompliantReceiptBodyComposer.Compose(vatReceipt, tx)
            Assert.Contains("*** VOIDED ***", vatModel.HeaderLines)
            Assert.Contains(vatModel.TotalsBlock, Function(l) l.Contains("₱1,000.00", StringComparison.Ordinal))
            Assert.Contains(vatModel.VatDisclosureBlock, Function(l) l.Contains("Output VAT (12%):", StringComparison.Ordinal) AndAlso l.Contains("₱107.14", StringComparison.Ordinal))

            Dim nonVatReceipt As New OfficialReceipt() With {.Id = 2, .TransactionId = 1, .ReceiptNumber = "OR-2026-0002", .BusinessName = "Villon", .BusinessTIN = Nothing, .IsVatRegistered = False, .IssueDate = issueUtc, .TotalAmount = 1000D, .VatAmount = 0D, .CreatedBy = "cashier"}
            Dim nonVatModel = BirCompliantReceiptBodyComposer.Compose(nonVatReceipt, tx)
            Assert.DoesNotContain(nonVatModel.HeaderLines, Function(l) l.StartsWith("TIN:", StringComparison.Ordinal))
            Assert.Contains("NON-VAT REGISTERED", nonVatModel.VatDisclosureBlock)
            Assert.Contains(nonVatModel.VatDisclosureBlock, Function(l) l.Contains("Total Exempt Sales:", StringComparison.Ordinal) AndAlso l.Contains("₱0.00", StringComparison.Ordinal))
            Assert.DoesNotContain(nonVatModel.VatDisclosureBlock, Function(l) l.Contains("Percentage Tax", StringComparison.Ordinal))
        End Sub

        <Fact>
        Public Sub PosDateNormalization_EnforcesUtcAndManilaBounds()
            Assert.Throws(Of ArgumentException)(Function() PosDateNormalization.EnsureUtc(DateTime.Now))
            Dim day = PosDateNormalization.GetManilaDayRangeUtc(New Date(2026, 12, 1))
            Assert.Equal(New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Utc), day.StartUtc)
            Assert.Equal(New DateTime(2026, 12, 1, 16, 0, 0, DateTimeKind.Utc), day.EndUtcExclusive)

            Dim week = PosDateNormalization.GetManilaWeekRangeUtc(New Date(2026, 12, 2)) ' Wednesday
            Assert.Equal(New Date(2026, 11, 30), week.WeekStartManila)
            Assert.Equal(New Date(2026, 12, 6), week.WeekEndManila)
            Assert.Equal(New DateTime(2026, 11, 29, 16, 0, 0, DateTimeKind.Utc), week.StartUtc)
            Assert.Equal(New DateTime(2026, 12, 6, 16, 0, 0, DateTimeKind.Utc), week.EndUtcExclusive)

            Dim month = PosDateNormalization.GetManilaMonthRangeUtc(2026, 12)
            Assert.Equal(New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Utc), month.StartUtc)
            Assert.Equal(New DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc), month.EndUtcExclusive)

            Dim ago30 = PosDateNormalization.GetManila30DaysAgoStartUtc(New Date(2026, 12, 1))
            Assert.Equal(New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc), ago30)
        End Sub

        <Fact>
        Public Sub BuildRestockPlan_CapsAndAbsorbsGlCostRemainderToExactCentavo()
            Dim cogsRows As SaleCogsRecord() = {
                New SaleCogsRecord() With {.Id = 1, .BatchId = 10, .QuantityDeducted = 3, .UnitCost = 89.2857D, .Cogs = 267.8571D, .GlCostDeducted = 267.86D},
                New SaleCogsRecord() With {.Id = 2, .BatchId = 11, .QuantityDeducted = 2, .UnitCost = 100.00D, .Cogs = 200.00D, .GlCostDeducted = 200.00D}
            }

            ' Partial 1 of 3 from batch 10 -> 89.29
            Dim step1 = PosVatAndDiscountCalculator.BuildRestockPlan(cogsRows, 0, 1, 0D)
            Assert.Single(step1)
            Assert.Equal(89.29D, step1(0).GlCostToRestore)

            ' Remaining 2 from batch 10 + 2 from batch 11 (total 4, cumulative 5 = totalDeducted) -> 178.57 + 200.00 = 378.57
            Dim step2 = PosVatAndDiscountCalculator.BuildRestockPlan(cogsRows, 1, 4, 89.29D)
            Assert.Equal(2, step2.Count)
            Assert.Equal(178.57D, step2(0).GlCostToRestore)
            Assert.Equal(200.00D, step2(1).GlCostToRestore)
            Assert.Equal(467.86D, step1(0).GlCostToRestore + step2.Sum(Function(s) s.GlCostToRestore))
        End Sub
    End Class
End Namespace
