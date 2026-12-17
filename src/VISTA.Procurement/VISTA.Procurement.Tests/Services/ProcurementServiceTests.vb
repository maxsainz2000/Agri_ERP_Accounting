Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Procurement.Services
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security
Imports Xunit

Namespace ServicesTests
    <Collection("SessionContext")>
    Public Class ProcurementServiceTests
        Implements IDisposable

        Public Sub New()
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            SessionContext.ClearSession()
            ManilaBusinessClock.ResetClock()
        End Sub

        Private Shared Sub SignInAsManager()
            SessionContext.InitializeSession(1, "manager", UserRole.Manager, PermissionCodes.AllCodes)
        End Sub

        Private Shared Sub SignInAsClerk()
            SessionContext.InitializeSession(4, "p_clerk", UserRole.ProcurementClerk, {
                PermissionCodes.PUR_VIEW,
                PermissionCodes.PUR_PO_DRAFT,
                PermissionCodes.PUR_GOODS_RECEIVE,
                PermissionCodes.PUR_REORDER_GENERATE
            })
        End Sub

        Private Shared Sub SignInAsOwner()
            SessionContext.InitializeSession(2, "owner", UserRole.Owner, {PermissionCodes.PUR_VIEW})
        End Sub

        <Theory>
        <InlineData(UserRole.InventoryClerk)>
        <InlineData(UserRole.Cashier)>
        <InlineData(UserRole.Accountant)>
        Public Async Function Roles5To7_AreBlockedFromAllProcurementWriteServices(disallowedRole As UserRole) As Task
            Dim harness As New FakeProcurementHarness()
            Dim vendorSvc As New VendorService(harness.TxRunner, harness.CatalogStore)
            Dim poSvc As New PurchaseOrderService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim grSvc As New GoodsReceivingService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim apSvc As New AccountsPayableService(harness.TxRunner, harness.IntakeStore)
            Dim reorderSvc As New ReorderService(harness.TxRunner, harness.ReorderStore, harness.CatalogStore, harness.IntakeStore)

            SessionContext.InitializeSession(99, "other", disallowedRole, PermissionCodes.AllCodes)

            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() vendorSvc.CreateAsync(New SaveVendorRequest()))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() poSvc.CreateDraftAsync(New SavePurchaseOrderRequest()))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() grSvc.ReceiveGoodsAsync(1, 1UL, {New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = 1, .QuantityReceived = 1, .UnitCost = 10D}}))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() apSvc.RecordPaymentAsync(1, 10D, Nothing, 1UL))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() reorderSvc.GenerateSuggestionsAsync())
        End Function

        <Fact>
        Public Async Function ReadMethods_RequireAuthenticationAndPurViewPermission() As Task
            Dim harness As New FakeProcurementHarness()
            Dim vendorSvc As New VendorService(harness.TxRunner, harness.CatalogStore)
            Dim vpSvc As New VendorProductService(harness.TxRunner, harness.CatalogStore)
            Dim poSvc As New PurchaseOrderService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim grSvc As New GoodsReceivingService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim apSvc As New AccountsPayableService(harness.TxRunner, harness.IntakeStore)
            Dim reorderSvc As New ReorderService(harness.TxRunner, harness.ReorderStore, harness.CatalogStore, harness.IntakeStore)
            Dim notifSvc As New ProcurementNotificationQueryService(apSvc, grSvc, reorderSvc)

            SessionContext.ClearSession()
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() vendorSvc.GetAllAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() poSvc.GetAllAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() apSvc.GetEntriesAsync(AccountsPayableFilter.All))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() notifSvc.GetNotificationsAsync())

            SessionContext.InitializeSession(99, "no_pur_view", UserRole.Cashier, {PermissionCodes.POS_VIEW})
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() vendorSvc.GetByIdAsync(1))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() vpSvc.GetByVendorAsync(1))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() grSvc.GetPriceChangeAlertsAsync())
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() reorderSvc.GetSuggestionsAsync())

            SignInAsOwner()
            Assert.NotNull(Await vendorSvc.GetAllAsync())
            Assert.NotNull(Await vpSvc.GetActiveProductsLookupAsync())
            Assert.NotNull(Await poSvc.GetDashboardSummaryAsync())
            Assert.NotNull(Await grSvc.GetVatConfigurationAsync())
            Assert.NotNull(Await apSvc.GetAgingSummaryAsync())
            Assert.NotNull(Await reorderSvc.GetConfigurationRowsAsync())
            Assert.NotNull(Await notifSvc.GetNotificationsAsync())
        End Function

        <Fact>
        Public Sub ProcurementDateNormalization_NormalizesPickerAndUtcDates()
            Dim pickerDate As New DateTime(2026, 11, 27, 14, 30, 0, DateTimeKind.Unspecified)
            Dim manilaStartUtc As DateTime = ProcurementDateNormalization.NormalizeCalendarDateToManilaMidnightUtc(pickerDate)
            Assert.Equal(DateTimeKind.Utc, manilaStartUtc.Kind)
            Assert.Equal(New DateTime(2026, 11, 26, 16, 0, 0, DateTimeKind.Utc), manilaStartUtc)
            Assert.Equal("2026-11-27", ProcurementDateNormalization.FormatManilaDate(manilaStartUtc))
            Assert.Equal(String.Empty, ProcurementDateNormalization.FormatNullableManilaDate(Nothing))
            Assert.Null(ProcurementDateNormalization.NormalizeNullableCalendarDateToManilaMidnightUtc(Nothing))
            Assert.Equal(manilaStartUtc, ProcurementDateNormalization.NormalizeCalendarDateToManilaMidnightUtc(manilaStartUtc))
        End Sub

        <Fact>
        Public Async Function VendorService_CrudValidationDeleteGuardsAndRestore_Work() As Task
            Dim harness As New FakeProcurementHarness()
            Dim svc As New VendorService(harness.TxRunner, harness.CatalogStore)

            SignInAsOwner()
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CreateAsync(New SaveVendorRequest()))

            SignInAsClerk()
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.CreateAsync(New SaveVendorRequest()))

            SignInAsManager()
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateAsync(New SaveVendorRequest() With {.Name = "", .ContactPerson = "A", .Phone = "1", .Address = "Addr"}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateAsync(New SaveVendorRequest() With {.Name = "V", .ContactPerson = "A", .Phone = "1", .Email = "bad-email", .Address = "Addr"}))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.CreateAsync(New SaveVendorRequest() With {.Name = "V", .ContactPerson = "A", .Phone = "1", .Address = "Addr", .DefaultLeadTimeDays = 400}))

            Dim created As Vendor = Await svc.CreateAsync(New SaveVendorRequest() With {
                .Name = "AgriChem",
                .ContactPerson = "Juan",
                .Phone = "0917",
                .Email = "sales@agrichem.ph",
                .Address = "CDO",
                .DefaultLeadTimeDays = 5
            })
            Assert.Equal(1, created.Id)
            Assert.Single(Await svc.GetAllAsync(False))
            Assert.NotNull(Await svc.GetByIdAsync(created.Id))

            Dim updated As Vendor = Await svc.UpdateAsync(created.Id, New SaveVendorRequest() With {
                .Name = "AgriChem Updated",
                .ContactPerson = "Juan",
                .Phone = "0917",
                .Address = "CDO",
                .DefaultLeadTimeDays = 6
            }, created.RowVersion)
            Assert.Equal(2UL, updated.RowVersion)
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UpdateAsync(created.Id, New SaveVendorRequest() With {.Name = "X", .ContactPerson = "A", .Phone = "1", .Address = "Addr"}, 1UL))

            harness.CatalogStore.HasOpenPoResult = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.DeleteAsync(created.Id, updated.RowVersion))
            harness.CatalogStore.HasOpenPoResult = False
            harness.CatalogStore.HasUnpaidApResult = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.DeleteAsync(created.Id, updated.RowVersion))
            harness.CatalogStore.HasUnpaidApResult = False

            Await svc.DeleteAsync(created.Id, updated.RowVersion)
            Assert.True(harness.CatalogStore.Vendors(created.Id).IsDeleted)
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.DeleteAsync(created.Id, 2UL))

            Dim restored As Vendor = Await svc.RestoreVendorAsync(created.Id, 3UL)
            Assert.False(restored.IsDeleted)
        End Function

        <Fact>
        Public Async Function VendorProductService_CrudAndGuards_Work() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem")
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1100D, False)
            Dim svc As New VendorProductService(harness.TxRunner, harness.CatalogStore)

            SignInAsClerk()
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.AddCatalogEntryAsync(1, 1, 100D))

            SignInAsManager()
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.AddCatalogEntryAsync(1, 1, 0D))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.AddCatalogEntryAsync(999, 1, 100D))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.AddCatalogEntryAsync(1, 999, 100D))

            Dim entry As VendorProduct = Await svc.AddCatalogEntryAsync(1, 1, 1050D, "50kg")
            Assert.Single(Await svc.GetByVendorAsync(1))
            Assert.Single(Await svc.GetActiveProductsLookupAsync())

            Dim updated As VendorProduct = Await svc.UpdateCatalogEntryAsync(entry.Id, 1100D, "Updated", entry.RowVersion)
            Assert.Equal(2UL, updated.RowVersion)
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UpdateCatalogEntryAsync(entry.Id, 1100D, "X", 1UL))

            Await svc.RemoveCatalogEntryAsync(entry.Id, updated.RowVersion)
            Assert.True(harness.CatalogStore.CatalogEntries(entry.Id).IsDeleted)

            Dim restored As VendorProduct = Await svc.RestoreCatalogEntryAsync(entry.Id, 3UL)
            Assert.False(restored.IsDeleted)
        End Function

        <Fact>
        Public Async Function PurchaseOrderService_LifecycleValidationAndDashboard_Work() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem")
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1100D, False)
            Dim svc As New PurchaseOrderService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)

            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 11, 27, 4, 0, 0, DateTimeKind.Utc))
            SignInAsClerk()

            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateDraftAsync(New SavePurchaseOrderRequest() With {.VendorId = 1}))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                .VendorId = 1,
                .Lines = {
                    New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 2, .UnitCost = 100D},
                    New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 3, .UnitCost = 100D}
                }
            }))

            Dim draft As PurchaseOrder = Await svc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                .VendorId = 1,
                .ExpectedDeliveryDate = Nothing,
                .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050D}}
            })
            Assert.Equal("PO-2026-0001", draft.OrderNumber)
            Assert.Equal(10500.00D, draft.TotalAmount)

            ' SubmitAsync rejects null ExpectedDeliveryDate
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SubmitAsync(draft.Id, draft.RowVersion))

            ' UpdateDraftAsync with past date then SubmitAsync rejects past Manila date
            Dim pastDraft As PurchaseOrder = Await svc.UpdateDraftAsync(New SavePurchaseOrderRequest() With {
                .PurchaseOrderId = draft.Id,
                .VendorId = 1,
                .ExpectedDeliveryDate = New DateTime(2026, 11, 20),
                .ExpectedRowVersion = draft.RowVersion,
                .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050D}}
            })
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.SubmitAsync(pastDraft.Id, pastDraft.RowVersion))

            ' Update with valid date & submit
            Dim validDraft As PurchaseOrder = Await svc.UpdateDraftAsync(New SavePurchaseOrderRequest() With {
                .PurchaseOrderId = draft.Id,
                .VendorId = 1,
                .ExpectedDeliveryDate = New DateTime(2026, 11, 30),
                .ExpectedRowVersion = pastDraft.RowVersion,
                .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 10, .UnitCost = 1050D}}
            })
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.UpdateDraftAsync(New SavePurchaseOrderRequest() With {
                .PurchaseOrderId = draft.Id,
                .VendorId = 1,
                .ExpectedRowVersion = 1UL,
                .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 1, .UnitCost = 100D}}
            }))

            Dim submitted As PurchaseOrder = Await svc.SubmitAsync(validDraft.Id, validDraft.RowVersion)
            Assert.Equal(PurchaseOrderStatus.Submitted, submitted.Status)
            Assert.Contains(harness.IntakeStore.ActivityLogs, Function(a) a.ActionType = VISTA.Shared.Security.ActivityActionTypes.PO_SUBMITTED AndAlso a.EntityId = submitted.Id.ToString())

            ' Clerk cannot verify/close/delete
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.DeleteDraftAsync(submitted.Id, submitted.RowVersion))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.VerifyAsync(submitted.Id, submitted.RowVersion))

            SignInAsManager()
            submitted.Status = PurchaseOrderStatus.Received
            Dim verified As PurchaseOrder = Await svc.VerifyAsync(submitted.Id, submitted.RowVersion)
            Assert.Equal(PurchaseOrderStatus.Verified, verified.Status)
            Dim closed As PurchaseOrder = Await svc.CloseAsync(verified.Id, verified.RowVersion)
            Assert.Equal(PurchaseOrderStatus.Closed, closed.Status)

            Dim draft2 As PurchaseOrder = Await svc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                .VendorId = 1,
                .Lines = {New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 2, .UnitCost = 100D}}
            })
            Await svc.DeleteDraftAsync(draft2.Id, draft2.RowVersion)
            Assert.True(harness.IntakeStore.PurchaseOrders(draft2.Id).IsDeleted)
            Assert.Single(Await svc.GetAllAsync())
            Assert.NotNull(Await svc.GetByIdAsync(closed.Id))
            Assert.NotNull(Await svc.GetDashboardSummaryAsync())
        End Function

        <Fact>
        Public Async Function GoodsReceivingService_EnforcesGuardsAndComputesVatMarkupAndAlerts() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem Supplies")
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1100D, False)
            harness.SeedProduct(11, "SEED-001", "Hybrid Rice RC222", VatTreatment.Exempt, 1950D, True)
            harness.IntakeStore.VatConfig = New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.1200D}
            harness.IntakeStore.PeriodIsOpen = True
            harness.IntakeStore.HasFiledVat = False

            Dim po As PurchaseOrder = harness.SeedSubmittedPo(1, {
                (1, "Complete Fertilizer", 10, 1050D, VatTreatment.Vatable, False),
                (11, "Hybrid Rice RC222", 10, 1000D, VatTreatment.Exempt, True)
            })

            Dim svc As New GoodsReceivingService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            SignInAsClerk()
            Assert.True((Await svc.GetVatConfigurationAsync()).IsVatRegistered)

            ' Pre-tx rejections: all-zero, negative qty, unit cost < 0.01
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 0, .UnitCost = 100D, .DiscrepancyNotes = "none"},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 0, .UnitCost = 100D, .DiscrepancyNotes = "none"}
            }))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = -1, .UnitCost = 100D}
            }))
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 1, .UnitCost = 0D}
            }))

            ' 1-to-1 line mismatch (wrong count & unknown PurchaseOrderLineId)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1050D}
            }))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1050D},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = 9999, .QuantityReceived = 10, .UnitCost = 1000D}
            }))

            ' Closed period & filed VAT rejections
            harness.IntakeStore.PeriodIsOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1120D, .VatClassification = VatTreatment.Vatable},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 8, .UnitCost = 1000D, .ExpiryDate = New DateTime(2027, 6, 30), .DiscrepancyNotes = "2 rejected", .VatClassification = VatTreatment.Exempt}
            }))
            harness.IntakeStore.PeriodIsOpen = True
            harness.IntakeStore.HasFiledVat = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1120D, .VatClassification = VatTreatment.Vatable},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 8, .UnitCost = 1000D, .ExpiryDate = New DateTime(2027, 6, 30), .DiscrepancyNotes = "2 rejected", .VatClassification = VatTreatment.Exempt}
            }))
            harness.IntakeStore.HasFiledVat = False

            ' Missing DiscrepancyNotes & missing ExpiryDate
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1120D, .VatClassification = VatTreatment.Vatable},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 8, .UnitCost = 1000D, .ExpiryDate = New DateTime(2027, 6, 30), .VatClassification = VatTreatment.Exempt}
            }))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1120D, .VatClassification = VatTreatment.Vatable},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 8, .UnitCost = 1000D, .DiscrepancyNotes = "2 rejected", .VatClassification = VatTreatment.Exempt}
            }))

            ' Happy path
            Dim receipt As GoodsReceipt = Await svc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 10, .UnitCost = 1120D, .VatClassification = VatTreatment.Vatable},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 8, .UnitCost = 1000D, .ExpiryDate = New DateTime(2027, 6, 30), .DiscrepancyNotes = "2 rejected", .VatClassification = VatTreatment.Exempt}
            })

            Assert.Equal("GR-2026-0001", receipt.ReceiptNumber)
            Assert.Equal("p_clerk", receipt.ReceivedBy)
            Assert.Equal(10000.00D, receipt.Lines(0).VatableSales)
            Assert.Equal(1200.00D, receipt.Lines(0).VatAmount)
            Assert.Equal(0D, receipt.Lines(1).VatAmount)
            Assert.Equal(1344.00D, harness.IntakeStore.UpdatedPrices(1))
            Assert.Single(harness.IntakeStore.PriceHistory)
            Assert.Single(harness.IntakeStore.Alerts)
            Assert.Equal(6.6667D, harness.IntakeStore.Alerts(0).ChangePercent)
            Assert.Equal("Increase", harness.IntakeStore.Alerts(0).ChangeDirection)
            Assert.Single(harness.IntakeStore.Payables)
            Assert.Equal(19200.00D, harness.IntakeStore.Payables.Values.First().TotalAmount)
            Assert.Equal(PurchaseOrderStatus.Received, po.Status)
            Assert.Contains(harness.IntakeStore.ActivityLogs, Function(a) a.ActionType = VISTA.Shared.Security.ActivityActionTypes.PO_RECEIVED AndAlso a.EntityId = receipt.Id.ToString())
            Dim grJe = Assert.Single(harness.IntakeStore.JournalEntries)
            Assert.Equal(receipt.ReceiptNumber, grJe.SourceReference)
            Assert.Contains(grJe.Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Debit = 18000.00D)
            Assert.Contains(grJe.Lines, Function(l) l.AccountCode = GlAccountCodes.InputVat AndAlso l.Debit = 1200.00D)
            Assert.Contains(grJe.Lines, Function(l) l.AccountCode = GlAccountCodes.AccountsPayable AndAlso l.Credit = 19200.00D)

            ' Alert acknowledge RBAC + execution
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.AcknowledgePriceAlertAsync(harness.IntakeStore.Alerts(0).Id))
            SignInAsManager()
            Assert.Single(Await svc.GetPriceChangeAlertsAsync(True))
            Await svc.AcknowledgePriceAlertAsync(harness.IntakeStore.Alerts(0).Id)
            Assert.Empty(Await svc.GetPriceChangeAlertsAsync(True))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.AcknowledgePriceAlertAsync(harness.IntakeStore.Alerts(0).Id))
        End Function

        <Fact>
        Public Async Function AccountsPayableService_FiltersAndSettlement_Work() As Task
            Dim harness As New FakeProcurementHarness()
            harness.IntakeStore.Payables(1) = New AccountsPayableEntry() With {
                .Id = 1, .PurchaseOrderId = 1, .VendorId = 1, .InvoiceNumber = "GR-2026-0001",
                .InvoiceDate = DateTime.UtcNow.AddDays(-35), .DueDate = DateTime.UtcNow.AddDays(-5),
                .TotalAmount = 19200D, .AmountPaid = 0D, .Balance = 19200D, .IsPaid = False,
                .Notes = "Initial note", .RowVersion = 1UL
            }
            Dim svc As New AccountsPayableService(harness.TxRunner, harness.IntakeStore)

            SignInAsClerk()
            Assert.Single(Await svc.GetEntriesAsync(AccountsPayableFilter.Overdue))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.RecordPaymentAsync(1, 100D, Nothing, 1UL))

            SignInAsManager()
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() svc.RecordPaymentAsync(1, 0D, Nothing, 1UL))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() svc.RecordPaymentAsync(1, 10.123D, Nothing, 1UL))
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.RecordPaymentAsync(1, 1000D, Nothing, 99UL))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordPaymentAsync(1, 20000D, Nothing, 1UL))

            Dim partialPay As AccountsPayableEntry = Await svc.RecordPaymentAsync(1, 10000D, "   ", 1UL)
            Assert.Equal("Initial note", partialPay.Notes)
            Assert.False(partialPay.IsPaid)
            Assert.Equal(9200D, partialPay.Balance)
            Assert.Single(harness.IntakeStore.JournalEntries)
            Assert.Contains(harness.IntakeStore.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.AccountsPayable AndAlso l.Debit = 10000D)
            Assert.Contains(harness.IntakeStore.JournalEntries(0).Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Credit = 10000D)

            Dim finalPay As AccountsPayableEntry = Await svc.RecordPaymentAsync(1, 9200D, "Settled", partialPay.RowVersion, PaymentMethod.BankTransfer)
            Assert.True(finalPay.IsPaid)
            Assert.Equal(0D, finalPay.Balance)
            Assert.Equal(2, harness.IntakeStore.JournalEntries.Count)
            Assert.Contains(harness.IntakeStore.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.AccountsPayable AndAlso l.Debit = 9200D)
            Assert.Contains(harness.IntakeStore.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.CashInBank AndAlso l.Credit = 9200D)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.RecordPaymentAsync(1, 100D, Nothing, finalPay.RowVersion))
        End Function

        <Fact>
        Public Async Function ReorderService_GenerateAcceptDismissAndConfig_Work() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem Supplies", 5)
            harness.SeedVendor(2, "Cheaper Supplier", 8)
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1250D, False)
            harness.SeedProduct(2, "FERT-002", "Urea", VatTreatment.Vatable, 1450D, False)
            harness.SeedProduct(3, "FERT-003", "Inactive Config", VatTreatment.Vatable, 1100D, False)

            harness.ReorderStore.StockLevels.AddRange({
                New CurrentStockDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer", .MinimumThreshold = 10, .CurrentQuantity = 18L},
                New CurrentStockDto() With {.ProductId = 2, .ProductName = "Urea", .MinimumThreshold = 10, .CurrentQuantity = 8L},
                New CurrentStockDto() With {.ProductId = 3, .ProductName = "Inactive Config", .MinimumThreshold = 10, .CurrentQuantity = 0L}
            })
            harness.ReorderStore.Configs(1) = New ReorderConfig() With {
                .Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer", .PreferredVendorId = 1,
                .MinimumThreshold = 20, .DefaultOrderQuantity = 50, .LeadTimeDays = 5, .IsSeasonalItem = True,
                .SeasonalMultiplier = 1.50D, .IsActive = True, .RowVersion = 1UL
            }
            harness.ReorderStore.Configs(3) = New ReorderConfig() With {
                .Id = 3, .ProductId = 3, .ProductName = "Inactive Config", .MinimumThreshold = 10, .IsActive = False, .RowVersion = 1UL
            }
            harness.ReorderStore.VendorOptions(1) = {
                New CatalogVendorOptionDto() With {.ProductId = 1, .VendorId = 2, .VendorName = "Cheaper Supplier", .DefaultLeadTimeDays = 8, .LastUnitCost = 900D},
                New CatalogVendorOptionDto() With {.ProductId = 1, .VendorId = 1, .VendorName = "AgriChem Supplies", .DefaultLeadTimeDays = 5, .LastUnitCost = 1050D}
            }
            harness.ReorderStore.LatestSuggestions(2) = New ReorderSuggestion() With {.Id = 99, .ProductId = 2, .CurrentStock = 8, .Status = "Dismissed"}
            harness.ReorderStore.VendorOptions(2) = {
                New CatalogVendorOptionDto() With {.ProductId = 2, .VendorId = 1, .VendorName = "AgriChem Supplies", .DefaultLeadTimeDays = 5, .LastUnitCost = 1100D}
            }
            harness.CatalogStore.CatalogEntries(1) = New VendorProduct() With {.Id = 1, .VendorId = 1, .ProductId = 1, .ProductName = "Complete Fertilizer", .LastUnitCost = 1050D, .RowVersion = 1UL}

            Dim svc As New ReorderService(harness.TxRunner, harness.ReorderStore, harness.CatalogStore, harness.IntakeStore)
            SignInAsClerk()
            Dim generated = Await svc.GenerateSuggestionsAsync()
            Assert.True(harness.ReorderStore.LockReleasedAfterCommit)
            Assert.Single(generated)
            Assert.Equal(1, generated(0).PreferredVendorId)
            Assert.Equal(50, generated(0).SuggestedQuantity)
            Assert.True(generated(0).IsSeasonalAdjusted)

            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.AcceptSuggestionAsync(generated(0).Id))
            Await Assert.ThrowsAsync(Of UnauthorizedWriteException)(Function() svc.DismissSuggestionAsync(generated(0).Id))

            SignInAsManager()
            Dim po As PurchaseOrder = Await svc.AcceptSuggestionAsync(generated(0).Id)
            Assert.Equal(PurchaseOrderStatus.Draft, po.Status)
            Assert.NotNull(po.ExpectedDeliveryDate)
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.AcceptSuggestionAsync(generated(0).Id))
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() svc.DismissSuggestionAsync(generated(0).Id))

            Dim cfg As ReorderConfig = Await svc.SaveConfigAsync(New SaveReorderConfigRequest() With {
                .ProductId = 2, .PreferredVendorId = 1, .MinimumThreshold = 15, .DefaultOrderQuantity = 30,
                .LeadTimeDays = 5, .IsSeasonalItem = False, .SeasonalMultiplier = 1.00D, .IsActive = True
            }, Nothing)
            Assert.Equal(1UL, cfg.RowVersion)
            Assert.NotEmpty(Await svc.GetSuggestionsAsync())
            Assert.NotEmpty(Await svc.GetConfigurationRowsAsync())

            ' Concurrent first-time insert 1062 -> ConcurrencyConflictException
            harness.ReorderStore.ThrowConflictOnNextConfigInsert = True
            Await Assert.ThrowsAsync(Of ConcurrencyConflictException)(Function() svc.SaveConfigAsync(New SaveReorderConfigRequest() With {
                .ProductId = 2, .PreferredVendorId = 1, .MinimumThreshold = 15, .DefaultOrderQuantity = 30,
                .LeadTimeDays = 5, .IsSeasonalItem = False, .SeasonalMultiplier = 1.00D, .IsActive = True
            }, Nothing))
        End Function

        <Fact>
        Public Async Function CancelSubmittedAsync_CancelsSubmittedOrderAndRejectsReceiptsOrDraft() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem Supplies", 7)
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1250D, False)
            SignInAsManager()
            Dim poSvc As New PurchaseOrderService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim draft = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                .VendorId = 1,
                .ExpectedDeliveryDate = ManilaBusinessClock.TodayManila().AddDays(5),
                .Lines = New List(Of CreatePOLineDto) From {
                    New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 5, .UnitCost = 100D}
                }
            })

            Await Assert.ThrowsAsync(Of InvalidOperationException)(
                Function() poSvc.CancelSubmittedAsync(draft.Id, draft.RowVersion, "Duplicate order"))

            Dim submitted = Await poSvc.SubmitAsync(draft.Id, draft.RowVersion)
            harness.IntakeStore.HasReceiptsForPo = True
            Await Assert.ThrowsAsync(Of InvalidOperationException)(
                Function() poSvc.CancelSubmittedAsync(submitted.Id, submitted.RowVersion, "Duplicate order"))

            harness.IntakeStore.HasReceiptsForPo = False
            Dim cancelled = Await poSvc.CancelSubmittedAsync(submitted.Id, submitted.RowVersion, "Supplier out of stock")
            Assert.Equal(PurchaseOrderStatus.Cancelled, cancelled.Status)
            Assert.Equal("Supplier out of stock", cancelled.CancellationReason)
            Assert.Contains(harness.IntakeStore.ActivityLogs, Function(l) l.ActionType = "PO_CANCELLED")
        End Function

        <Fact>
        Public Async Function VendorService_ValidatesBirTinAndPaymentTermsDays() As Task
            Dim harness As New FakeProcurementHarness()
            SignInAsManager()
            Dim vendorSvc As New VendorService(harness.TxRunner, harness.CatalogStore)

            Await Assert.ThrowsAsync(Of ArgumentException)(
                Function() vendorSvc.CreateAsync(New SaveVendorRequest() With {
                    .Name = "Bad TIN Supply",
                    .ContactPerson = "Juan Dela Cruz",
                    .Phone = "09171234567",
                    .Address = "Valencia City, Bukidnon",
                    .TaxIdNumber = "123-456",
                    .PaymentTermsDays = 30
                }))

            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(
                Function() vendorSvc.CreateAsync(New SaveVendorRequest() With {
                    .Name = "Bad Terms Supply",
                    .ContactPerson = "Juan Dela Cruz",
                    .Phone = "09171234567",
                    .Address = "Valencia City, Bukidnon",
                    .TaxIdNumber = "123-456-789-000",
                    .PaymentTermsDays = 400
                }))

            Dim created = Await vendorSvc.CreateAsync(New SaveVendorRequest() With {
                .Name = "Valid Agri Supply",
                .ContactPerson = "Juan Dela Cruz",
                .Phone = "09171234567",
                .Address = "Valencia City, Bukidnon",
                .TaxIdNumber = "123-456-789-000",
                .PaymentTermsDays = 45
            })
            Assert.Equal("123-456-789-000", created.TaxIdNumber)
            Assert.Equal(45, created.PaymentTermsDays)
        End Function

        <Fact>
        Public Async Function GoodsReceivingService_UsesVendorPaymentTermsAndStoresSupplierRefs() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem Supplies", 7)
            harness.CatalogStore.Vendors(1).PaymentTermsDays = 15
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1250D, False)
            SignInAsManager()
            Dim poSvc As New PurchaseOrderService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim recSvc As New GoodsReceivingService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)

            Dim draft = Await poSvc.CreateDraftAsync(New SavePurchaseOrderRequest() With {
                .VendorId = 1,
                .ExpectedDeliveryDate = ManilaBusinessClock.TodayManila().AddDays(5),
                .Lines = New List(Of CreatePOLineDto) From {
                    New CreatePOLineDto() With {.ProductId = 1, .QuantityOrdered = 5, .UnitCost = 112D}
                }
            })
            Dim submitted = Await poSvc.SubmitAsync(draft.Id, draft.RowVersion)

            Dim receipt = Await recSvc.ReceiveGoodsAsync(
                submitted.Id,
                submitted.RowVersion,
                New List(Of ReceiveGoodsLineDto) From {
                    New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = submitted.Lines(0).Id, .QuantityReceived = 5, .UnitCost = 112D}
                },
                Nothing,
                CancellationToken.None,
                "SI-9988",
                "DR-4455")

            Assert.Equal("SI-9988", receipt.SupplierInvoiceNumber)
            Assert.Equal("DR-4455", receipt.SupplierDeliveryReceiptNumber)
            Dim ap = Assert.Single(harness.IntakeStore.Payables.Values)
            Assert.Equal(ap.InvoiceDate.AddDays(15), ap.DueDate)
        End Function

        <Fact>
        Public Async Function ReorderService_ConvertToDraftPoAndDismissRestockRequest_WorkClosedLoop() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem Supplies", 7)
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1250D, False)
            harness.SeedProduct(2, "SEED-001", "Rice Seed", VatTreatment.Exempt, 900D, False)
            SignInAsManager()
            Dim svc As New ReorderService(harness.TxRunner, harness.ReorderStore, harness.CatalogStore, harness.IntakeStore)

            Dim cfg = Await svc.SaveConfigAsync(New SaveReorderConfigRequest() With {
                .ProductId = 1, .PreferredVendorId = 1, .MinimumThreshold = 18, .SafetyStock = 4, .DefaultOrderQuantity = 25,
                .LeadTimeDays = 4, .IsSeasonalItem = False, .SeasonalMultiplier = 1.00D, .IsActive = True
            }, Nothing)
            Assert.Equal(18, harness.ReorderStore.LastSyncedMinThreshold)
            Assert.Equal(4, cfg.SafetyStock)

            harness.ReorderStore.RestockRequests.Add(New RestockRequest() With {
                .Id = 71, .ProductId = 1, .ProductName = "Complete Fertilizer", .RequestedQuantity = 12,
                .Urgency = "High", .Status = "Open", .RowVersion = 1UL
            })
            harness.ReorderStore.RestockRequests.Add(New RestockRequest() With {
                .Id = 72, .ProductId = 2, .ProductName = "Rice Seed", .RequestedQuantity = 8,
                .Urgency = "Normal", .Status = "Open", .RowVersion = 1UL
            })

            Dim createdPo = Await svc.ConvertToDraftPoAsync(New ConvertReorderToPoRequest() With {
                .VendorId = 1,
                .Lines = New List(Of ConvertReorderToPoLineDto) From {
                    New ConvertReorderToPoLineDto() With {.ProductId = 1, .QuantityOrdered = 15, .UnitCost = 1000D, .RestockRequestId = 71}
                }
            })
            Assert.Equal(PurchaseOrderStatus.Draft, createdPo.Status)
            Assert.Equal("ConvertedToPO", harness.ReorderStore.RestockRequests(0).Status)
            Assert.Equal(createdPo.Id, harness.ReorderStore.RestockRequests(0).ConvertedToPOId)
            Assert.Contains(harness.IntakeStore.ActivityLogs, Function(l) l.ActionType = "RESTOCK_REQUEST_RESOLVED")

            Await svc.DismissRestockRequestAsync(72, 1UL, "Already stocked")
            Assert.Equal("Dismissed", harness.ReorderStore.RestockRequests(1).Status)

            harness.ReorderStore.StockLevels.Add(New CurrentStockDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer", .CurrentQuantity = 5L, .MinimumThreshold = 18})
            Dim emptyBreakdowns = Await svc.GetCalculationBreakdownsAsync(Array.Empty(Of Integer)())
            Assert.Empty(emptyBreakdowns)
            Dim breakdowns = Await svc.GetCalculationBreakdownsAsync(New Integer() {1, 2})
            Assert.True(breakdowns.ContainsKey(1))
        End Function

        <Fact>
        Public Async Function ReorderService_HandlesLockTimeoutZeroCostExclusionAndZeroDayConfigLeadTime() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem Supplies", 7)
            harness.SeedProduct(1, "FERT-001", "Complete Fertilizer", VatTreatment.Vatable, 1250D, False)
            harness.SeedProduct(2, "FERT-002", "Zero-Cost SKU", VatTreatment.Vatable, 1450D, False)
            harness.SeedProduct(3, "FERT-003", "Unconfigured SKU", VatTreatment.Vatable, 1100D, False)

            harness.ReorderStore.StockLevels.AddRange({
                New CurrentStockDto() With {.ProductId = 1, .ProductName = "Complete Fertilizer", .MinimumThreshold = 10, .CurrentQuantity = 2L},
                New CurrentStockDto() With {.ProductId = 2, .ProductName = "Zero-Cost SKU", .MinimumThreshold = 10, .CurrentQuantity = 2L},
                New CurrentStockDto() With {.ProductId = 3, .ProductName = "Unconfigured SKU", .MinimumThreshold = 10, .CurrentQuantity = 2L}
            })
            ' Explicit LeadTimeDays = 0 on active config must be preserved (not replaced with vendor default 7)
            harness.ReorderStore.Configs(1) = New ReorderConfig() With {
                .Id = 1, .ProductId = 1, .ProductName = "Complete Fertilizer", .PreferredVendorId = 1,
                .MinimumThreshold = 10, .DefaultOrderQuantity = 20, .LeadTimeDays = 0, .IsActive = True, .RowVersion = 1UL
            }
            harness.ReorderStore.VendorOptions(1) = {
                New CatalogVendorOptionDto() With {.ProductId = 1, .VendorId = 1, .VendorName = "AgriChem Supplies", .DefaultLeadTimeDays = 7, .LastUnitCost = 1000D}
            }
            harness.ReorderStore.VendorOptions(2) = {
                New CatalogVendorOptionDto() With {.ProductId = 2, .VendorId = 1, .VendorName = "AgriChem Supplies", .DefaultLeadTimeDays = 7, .LastUnitCost = 0D}
            }
            harness.ReorderStore.VendorOptions(3) = {
                New CatalogVendorOptionDto() With {.ProductId = 3, .VendorId = 1, .VendorName = "AgriChem Supplies", .DefaultLeadTimeDays = 7, .LastUnitCost = 900D}
            }

            Dim svc As New ReorderService(harness.TxRunner, harness.ReorderStore, harness.CatalogStore, harness.IntakeStore)
            SignInAsClerk()

            harness.ReorderStore.ThrowTimeoutOnNextLock = True
            Await Assert.ThrowsAsync(Of TimeoutException)(Function() svc.GenerateSuggestionsAsync())

            Dim generated = Await svc.GenerateSuggestionsAsync()
            Assert.DoesNotContain(generated, Function(s) s.ProductId = 2)
            Dim s1 = generated.Single(Function(s) s.ProductId = 1)
            Assert.Equal(0, s1.EstimatedLeadTimeDays)
            Dim s3 = generated.Single(Function(s) s.ProductId = 3)
            Assert.Equal(7, s3.EstimatedLeadTimeDays)
        End Function

        <Fact>
        Public Async Function GoodsReceivingAndAp_PostBalancedGlAndEnforcePeriodLockAndAging() As Task
            Dim harness As New FakeProcurementHarness()
            harness.SeedVendor(1, "AgriChem")
            harness.SeedProduct(1, "FERT-1", "Complete 14-14-14", VatTreatment.Vatable, 1200D, False)
            harness.SeedProduct(2, "SEED-1", "Hybrid Rice", VatTreatment.Exempt, 900D, False)
            harness.IntakeStore.VatConfig = New VatConfigSnapshot() With {.IsVatRegistered = True, .VatRate = 0.12D}

            Dim po As PurchaseOrder = harness.SeedSubmittedPo(1, {
                (1, "Complete 14-14-14", 3, 100.00D, VatTreatment.Vatable, False),
                (2, "Hybrid Rice", 2, 250.00D, VatTreatment.Exempt, False)
            })

            Dim grSvc As New GoodsReceivingService(harness.TxRunner, harness.IntakeStore, harness.CatalogStore)
            Dim apSvc As New AccountsPayableService(harness.TxRunner, harness.IntakeStore)
            SignInAsManager()

            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 12, 10, 4, 0, 0, DateTimeKind.Utc))
            Dim receipt = Await grSvc.ReceiveGoodsAsync(po.Id, po.RowVersion, {
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(0).Id, .QuantityReceived = 3, .UnitCost = 100.00D, .VatClassification = VatTreatment.Vatable},
                New ReceiveGoodsLineDto() With {.PurchaseOrderLineId = po.Lines(1).Id, .QuantityReceived = 2, .UnitCost = 250.00D, .VatClassification = VatTreatment.Exempt}
            })

            ' 3 * 100 = 300.00 -> Net 267.86, VAT 32.14; 2 * 250 = 500.00 Exempt -> Total GL Inv = 767.86, Input VAT = 32.14, AP = 800.00
            Assert.Equal(2, harness.IntakeStore.InsertedBatches.Count)
            Assert.Equal(267.86D, harness.IntakeStore.InsertedBatches.Single(Function(b) b.ProductId = 1).InitialGlCost)
            Assert.Equal(500.00D, harness.IntakeStore.InsertedBatches.Single(Function(b) b.ProductId = 2).InitialGlCost)
            Dim grJe = Assert.Single(harness.IntakeStore.JournalEntries)
            Assert.Equal(receipt.ReceiptNumber, grJe.SourceReference)
            Assert.Equal(800.00D, grJe.TotalDebit)
            Assert.Equal(800.00D, grJe.TotalCredit)
            Assert.Contains(grJe.Lines, Function(l) l.AccountCode = GlAccountCodes.Inventory AndAlso l.Debit = 767.86D)
            Assert.Contains(grJe.Lines, Function(l) l.AccountCode = GlAccountCodes.InputVat AndAlso l.Debit = 32.14D)
            Assert.Contains(grJe.Lines, Function(l) l.AccountCode = GlAccountCodes.AccountsPayable AndAlso l.Credit = 800.00D)

            ' AP Payment validations + Closed Period rejection + Cash & BankTransfer GL postings
            Dim ap = harness.IntakeStore.Payables.Values.Single()
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() apSvc.RecordPaymentAsync(ap.Id, 100D, Nothing, ap.RowVersion, PaymentMethod.Credit))
            Await Assert.ThrowsAsync(Of ArgumentException)(Function() apSvc.RecordPaymentAsync(ap.Id, 100D, Nothing, ap.RowVersion, PaymentMethod.BankTransfer, New String("R"c, 81)))

            harness.IntakeStore.PeriodIsOpen = False
            Await Assert.ThrowsAsync(Of InvalidOperationException)(Function() apSvc.RecordPaymentAsync(ap.Id, 100D, Nothing, ap.RowVersion, PaymentMethod.Cash))
            harness.IntakeStore.PeriodIsOpen = True

            Dim ap1 = Await apSvc.RecordPaymentAsync(ap.Id, 300D, "Cash part", ap.RowVersion, PaymentMethod.Cash, "RCPT-1")
            Dim ap2 = Await apSvc.RecordPaymentAsync(ap1.Id, 500D, "Bank part", ap1.RowVersion, PaymentMethod.BankTransfer, "WIRE-2")
            Assert.True(ap2.IsPaid)
            Assert.Equal(2, (Await apSvc.GetPaymentHistoryAsync(ap.Id)).Count)
            Await Assert.ThrowsAsync(Of ArgumentOutOfRangeException)(Function() apSvc.GetPaymentHistoryAsync(0))

            Assert.Equal(3, harness.IntakeStore.JournalEntries.Count)
            Assert.Contains(harness.IntakeStore.JournalEntries(1).Lines, Function(l) l.AccountCode = GlAccountCodes.CashOnHand AndAlso l.Credit = 300D)
            Assert.Contains(harness.IntakeStore.JournalEntries(2).Lines, Function(l) l.AccountCode = GlAccountCodes.CashInBank AndAlso l.Credit = 500D)

            ' AP Aging Buckets (0-30, 31-60, 61-90, 90+)
            Dim asOf As New Date(2026, 12, 10)
            Dim asOfUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(asOf).StartUtc.AddHours(2)
            harness.IntakeStore.AgingRows.AddRange({
                New ApAgingRowDto() With {.AccountsPayableId = 1, .VendorId = 1, .InvoiceDate = asOfUtc.AddDays(-10), .BalanceAsOfDate = 100D},
                New ApAgingRowDto() With {.AccountsPayableId = 2, .VendorId = 1, .InvoiceDate = asOfUtc.AddDays(-45), .BalanceAsOfDate = 200D},
                New ApAgingRowDto() With {.AccountsPayableId = 3, .VendorId = 1, .InvoiceDate = asOfUtc.AddDays(-75), .BalanceAsOfDate = 300D},
                New ApAgingRowDto() With {.AccountsPayableId = 4, .VendorId = 1, .InvoiceDate = asOfUtc.AddDays(-120), .BalanceAsOfDate = 400D}
            })
            Dim aging = Await apSvc.GetAgingSummaryAsync(asOf, 1)
            Assert.Equal(1000D, aging.TotalOutstanding)
            Assert.Equal(100D, aging.Bucket0To30)
            Assert.Equal(200D, aging.Bucket31To60)
            Assert.Equal(300D, aging.Bucket61To90)
            Assert.Equal(400D, aging.Bucket90Plus)
        End Function

        Private NotInheritable Class FakeTx
            Implements IPurchasingTransaction

            Public Function DisposeAsync() As ValueTask Implements IAsyncDisposable.DisposeAsync
                Return ValueTask.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeTxRunner
            Implements IPurchasingTransactionRunner

            Public Property CommittedCount As Integer

            Public Async Function RunInTransactionAsync(Of T)(work As Func(Of IPurchasingTransaction, CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Dim res As T = Await work(New FakeTx(), ct)
                CommittedCount += 1
                Return res
            End Function

            Public Async Function RunInTransactionAsync(work As Func(Of IPurchasingTransaction, CancellationToken, Task), Optional ct As CancellationToken = Nothing) As Task Implements IPurchasingTransactionRunner.RunInTransactionAsync
                Await work(New FakeTx(), ct)
                CommittedCount += 1
            End Function
        End Class

        Private NotInheritable Class FakeProcurementHarness
            Public ReadOnly TxRunner As New FakeTxRunner()
            Public ReadOnly CatalogStore As New FakeCatalogStore()
            Public ReadOnly IntakeStore As New FakeIntakeStore()
            Public ReadOnly ReorderStore As New FakeReorderStore(TxRunner)

            Public Sub SeedVendor(id As Integer, name As String, Optional leadDays As Integer = 5)
                CatalogStore.Vendors(id) = New Vendor() With {.Id = id, .Name = name, .ContactPerson = "Contact", .Phone = "0917", .Address = "Addr", .DefaultLeadTimeDays = leadDays, .RowVersion = 1UL}
            End Sub

            Public Sub SeedProduct(id As Integer, sku As String, name As String, vat As VatTreatment, retailPrice As Decimal, hasExpiry As Boolean)
                CatalogStore.Products(id) = New ProductLookupDto() With {.Id = id, .Sku = sku, .Name = name, .DefaultVatTreatment = vat, .RetailPrice = retailPrice, .HasExpiry = hasExpiry, .MinimumThreshold = 10, .RowVersion = 1UL}
            End Sub

            Public Function SeedSubmittedPo(vendorId As Integer, lines As (ProductId As Integer, Name As String, Qty As Integer, Cost As Decimal, Vat As VatTreatment, HasExpiry As Boolean)()) As PurchaseOrder
                Dim po As New PurchaseOrder() With {
                    .Id = 1, .OrderNumber = "PO-2026-0001", .VendorId = vendorId, .VendorName = CatalogStore.Vendors(vendorId).Name,
                    .Status = PurchaseOrderStatus.Submitted, .OrderDate = DateTime.UtcNow, .ExpectedDeliveryDate = DateTime.UtcNow.AddDays(3), .RowVersion = 1UL
                }
                Dim lineId As Integer = 10
                For Each l In lines
                    po.Lines.Add(New PurchaseOrderLine() With {
                        .Id = lineId, .PurchaseOrderId = 1, .ProductId = l.ProductId, .ProductName = l.Name,
                        .QuantityOrdered = l.Qty, .UnitCost = l.Cost, .LineTotal = l.Qty * l.Cost,
                        .DefaultVatTreatment = l.Vat, .HasExpiry = l.HasExpiry
                    })
                    lineId += 1
                Next
                IntakeStore.PurchaseOrders(1) = po
                Return po
            End Function
        End Class

        Private NotInheritable Class FakeCatalogStore
            Implements IVendorCatalogStore

            Public ReadOnly Vendors As New Dictionary(Of Integer, Vendor)()
            Public ReadOnly Products As New Dictionary(Of Integer, ProductLookupDto)()
            Public ReadOnly CatalogEntries As New Dictionary(Of Integer, VendorProduct)()
            Public Property HasOpenPoResult As Boolean
            Public Property HasUnpaidApResult As Boolean
            Private _nextVendorId As Integer = 1
            Private _nextCatalogId As Integer = 1

            Public Function GetVendorsAsync(includeDeleted As Boolean, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor)) Implements IVendorCatalogStore.GetVendorsAsync
                Return Task.FromResult(Of IReadOnlyList(Of Vendor))(Vendors.Values.Where(Function(v) includeDeleted OrElse Not v.IsDeleted).ToList())
            End Function

            Public Function GetVendorByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of Vendor) Implements IVendorCatalogStore.GetVendorByIdAsync
                Dim v As Vendor = Nothing
                Vendors.TryGetValue(id, v)
                Return Task.FromResult(v)
            End Function

            Public Function HasOpenPurchaseOrdersAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasOpenPurchaseOrdersAsync
                Return Task.FromResult(HasOpenPoResult)
            End Function

            Public Function HasUnpaidPayablesAsync(tx As IPurchasingTransaction, vendorId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IVendorCatalogStore.HasUnpaidPayablesAsync
                Return Task.FromResult(HasUnpaidApResult)
            End Function

            Public Function InsertVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertVendorAsync
                Dim id As Integer = _nextVendorId
                _nextVendorId += 1
                vendor.Id = id
                Vendors(id) = vendor
                Return Task.FromResult(id)
            End Function

            Public Function UpdateVendorAsync(tx As IPurchasingTransaction, vendor As Vendor, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateVendorAsync
                If Not Vendors.ContainsKey(vendor.Id) OrElse Vendors(vendor.Id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                Vendors(vendor.Id).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteVendorAsync
                If Not Vendors.ContainsKey(id) OrElse Vendors(id).IsDeleted OrElse Vendors(id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                Vendors(id).IsDeleted = True
                Vendors(id).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function RestoreVendorAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreVendorAsync
                If Not Vendors.ContainsKey(id) OrElse Not Vendors(id).IsDeleted OrElse Vendors(id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                Vendors(id).IsDeleted = False
                Vendors(id).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function GetCatalogByVendorAsync(vendorId As Integer, includeDeleted As Boolean, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of VendorProduct)) Implements IVendorCatalogStore.GetCatalogByVendorAsync
                Return Task.FromResult(Of IReadOnlyList(Of VendorProduct))(CatalogEntries.Values.Where(Function(c) c.VendorId = vendorId AndAlso (includeDeleted OrElse Not c.IsDeleted)).ToList())
            End Function

            Public Function GetCatalogEntryByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockMode As RowLockMode = RowLockMode.None, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetCatalogEntryByIdAsync
                Dim c As VendorProduct = Nothing
                CatalogEntries.TryGetValue(id, c)
                Return Task.FromResult(c)
            End Function

            Public Function GetActiveCatalogEntryAsync(tx As IPurchasingTransaction, vendorId As Integer, productId As Integer, Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of VendorProduct) Implements IVendorCatalogStore.GetActiveCatalogEntryAsync
                Return Task.FromResult(CatalogEntries.Values.FirstOrDefault(Function(c) c.VendorId = vendorId AndAlso c.ProductId = productId AndAlso Not c.IsDeleted))
            End Function

            Public Function GetActiveProductsLookupAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsLookupAsync
                Return Task.FromResult(Of IReadOnlyList(Of ProductLookupDto))(Products.Values.ToList())
            End Function

            Public Function GetActiveProductsByIdsAsync(tx As IPurchasingTransaction, sortedProductIds As IReadOnlyList(Of Integer), Optional lockMode As RowLockMode = RowLockMode.Share, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ProductLookupDto)) Implements IVendorCatalogStore.GetActiveProductsByIdsAsync
                Dim res As New Dictionary(Of Integer, ProductLookupDto)()
                For Each pid As Integer In sortedProductIds
                    If Products.ContainsKey(pid) Then res(pid) = Products(pid)
                Next
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, ProductLookupDto))(res)
            End Function

            Public Function InsertCatalogEntryAsync(tx As IPurchasingTransaction, entry As VendorProduct, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.InsertCatalogEntryAsync
                Dim id As Integer = _nextCatalogId
                _nextCatalogId += 1
                entry.Id = id
                CatalogEntries(id) = entry
                Return Task.FromResult(id)
            End Function

            Public Function UpdateCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, lastUnitCost As Decimal, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.UpdateCatalogEntryAsync
                If Not CatalogEntries.ContainsKey(id) OrElse CatalogEntries(id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                CatalogEntries(id).LastUnitCost = lastUnitCost
                CatalogEntries(id).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function SoftDeleteCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.SoftDeleteCatalogEntryAsync
                If Not CatalogEntries.ContainsKey(id) OrElse CatalogEntries(id).IsDeleted OrElse CatalogEntries(id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                CatalogEntries(id).IsDeleted = True
                CatalogEntries(id).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function RestoreCatalogEntryAsync(tx As IPurchasingTransaction, id As Integer, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IVendorCatalogStore.RestoreCatalogEntryAsync
                If Not CatalogEntries.ContainsKey(id) OrElse Not CatalogEntries(id).IsDeleted OrElse CatalogEntries(id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                CatalogEntries(id).IsDeleted = False
                CatalogEntries(id).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function UpsertActiveCatalogCostsAsync(tx As IPurchasingTransaction, vendorId As Integer, items As IReadOnlyList(Of CatalogIntakeUpsertItem), user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IVendorCatalogStore.UpsertActiveCatalogCostsAsync
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeIntakeStore
            Implements IPurchaseOrderIntakeStore

            Public ReadOnly PurchaseOrders As New Dictionary(Of Integer, PurchaseOrder)()
            Public ReadOnly Payables As New Dictionary(Of Integer, AccountsPayableEntry)()
            Public ReadOnly Alerts As New List(Of PriceChangeAlert)()
            Public ReadOnly PriceHistory As New List(Of ProductPriceHistoryInsertDto)()
            Public ReadOnly UpdatedPrices As New Dictionary(Of Integer, Decimal)()
            Public ReadOnly InsertedBatches As New List(Of StockBatchInsertDto)()
            Public ReadOnly ApPayments As New List(Of AccountsPayablePayment)()
            Public ReadOnly JournalEntries As New List(Of JournalPostingDraft)()
            Public ReadOnly AgingRows As New List(Of ApAgingRowDto)()
            Public ReadOnly ActivityLogs As New List(Of VISTA.Shared.Security.ActivityLogEntry)()
            Public Property VatConfig As VatConfigSnapshot = New VatConfigSnapshot() With {.IsVatRegistered = False, .VatRate = 0.12D}
            Public Property PeriodIsOpen As Boolean = True
            Public Property OpenPeriodId As Integer = 1
            Public Property HasFiledVat As Boolean = False
            Private _poSeq As Integer = 1
            Private _grSeq As Integer = 1
            Private _nextPoId As Integer = 1

            Public Function AllocateNextSequenceAsync(tx As IPurchasingTransaction, prefix As String, manilaYear As Integer, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of String) Implements IPurchaseOrderIntakeStore.AllocateNextSequenceAsync
                If prefix = "PO" Then
                    Dim val As Integer = _poSeq
                    _poSeq += 1
                    Return Task.FromResult($"PO-{manilaYear}-{val:D4}")
                End If
                Dim grVal As Integer = _grSeq
                _grSeq += 1
                Return Task.FromResult($"GR-{manilaYear}-{grVal:D4}")
            End Function

            Public Function GetPurchaseOrdersAsync(Optional status As PurchaseOrderStatus? = Nothing, Optional searchTerm As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PurchaseOrder)) Implements IPurchaseOrderIntakeStore.GetPurchaseOrdersAsync
                Return Task.FromResult(Of IReadOnlyList(Of PurchaseOrder))(PurchaseOrders.Values.Where(Function(p) Not p.IsDeleted).ToList())
            End Function

            Public Function GetPurchaseOrderByIdAsync(id As Integer, Optional tx As IPurchasingTransaction = Nothing, Optional lockForUpdate As Boolean = False, Optional ct As CancellationToken = Nothing) As Task(Of PurchaseOrder) Implements IPurchaseOrderIntakeStore.GetPurchaseOrderByIdAsync
                Dim po As PurchaseOrder = Nothing
                PurchaseOrders.TryGetValue(id, po)
                Return Task.FromResult(po)
            End Function

            Public Function InsertPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertPurchaseOrderWithLinesAsync
                Dim id As Integer = _nextPoId
                _nextPoId += 1
                po.Id = id
                Dim lineSeq As Integer = 1
                For Each ln As PurchaseOrderLine In po.Lines
                    If ln.Id <= 0 Then
                        ln.Id = (id * 100) + lineSeq
                    End If
                    lineSeq += 1
                Next
                PurchaseOrders(id) = po
                Return Task.FromResult(id)
            End Function

            Public Function UpdateDraftPurchaseOrderWithLinesAsync(tx As IPurchasingTransaction, po As PurchaseOrder, expectedRowVersion As ULong, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateDraftPurchaseOrderWithLinesAsync
                If Not PurchaseOrders.ContainsKey(po.Id) OrElse PurchaseOrders(po.Id).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                po.RowVersion += 1UL
                PurchaseOrders(po.Id) = po
                Return Task.FromResult(1)
            End Function

            Public Function TransitionPurchaseOrderStatusAsync(tx As IPurchasingTransaction, poId As Integer, expectedStatus As PurchaseOrderStatus, newStatus As PurchaseOrderStatus, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.TransitionPurchaseOrderStatusAsync
                If Not PurchaseOrders.ContainsKey(poId) OrElse PurchaseOrders(poId).Status <> expectedStatus OrElse PurchaseOrders(poId).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                PurchaseOrders(poId).Status = newStatus
                PurchaseOrders(poId).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Property HasReceiptsForPo As Boolean

            Public Function SoftDeleteDraftPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, deletedBy As String, deletedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.SoftDeleteDraftPurchaseOrderAsync
                If Not PurchaseOrders.ContainsKey(poId) OrElse PurchaseOrders(poId).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                PurchaseOrders(poId).IsDeleted = True
                PurchaseOrders(poId).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function CancelSubmittedPurchaseOrderAsync(tx As IPurchasingTransaction, poId As Integer, expectedRowVersion As ULong, cancelledBy As String, cancelledAtUtc As DateTime, reason As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.CancelSubmittedPurchaseOrderAsync
                If Not PurchaseOrders.ContainsKey(poId) OrElse PurchaseOrders(poId).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                Dim po = PurchaseOrders(poId)
                po.Status = PurchaseOrderStatus.Cancelled
                po.RowVersion += 1UL
                po.CancelledBy = cancelledBy
                po.CancelledAt = cancelledAtUtc
                po.CancellationReason = reason
                Return Task.FromResult(1)
            End Function

            Public Function HasGoodsReceiptsForPoAsync(tx As IPurchasingTransaction, poId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasGoodsReceiptsForPoAsync
                Return Task.FromResult(HasReceiptsForPo)
            End Function

            Public Function GetVatConfigurationAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of VatConfigSnapshot) Implements IPurchaseOrderIntakeStore.GetVatConfigurationAsync
                Return Task.FromResult(VatConfig)
            End Function

            Public Function IsManilaPeriodOpenAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.IsManilaPeriodOpenAsync
                Return Task.FromResult(PeriodIsOpen)
            End Function

            Public Function GetOpenManilaPeriodIdAsync(tx As IPurchasingTransaction, utcTimestamp As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer?) Implements IPurchaseOrderIntakeStore.GetOpenManilaPeriodIdAsync
                Return Task.FromResult(If(PeriodIsOpen, CType(OpenPeriodId, Integer?), CType(Nothing, Integer?)))
            End Function

            Public Function HasFiledVatReturnAsync(tx As IPurchasingTransaction, manilaYear As Integer, manilaMonth As Integer, manilaQuarter As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Boolean) Implements IPurchaseOrderIntakeStore.HasFiledVatReturnAsync
                Return Task.FromResult(HasFiledVat)
            End Function

            Public Function InsertGoodsReceiptWithLinesAsync(tx As IPurchasingTransaction, receipt As GoodsReceipt, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertGoodsReceiptWithLinesAsync
                receipt.Id = 1
                Return Task.FromResult(1)
            End Function

            Public Function InsertStockBatchesAndMovementsAsync(tx As IPurchasingTransaction, batches As IReadOnlyList(Of StockBatchInsertDto), movements As IReadOnlyList(Of StockMovementInsertDto), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertStockBatchesAndMovementsAsync
                If batches IsNot Nothing Then InsertedBatches.AddRange(batches)
                Return Task.CompletedTask
            End Function

            Public Function UpdateProductRetailPriceAsync(tx As IPurchasingTransaction, productId As Integer, newRetailPrice As Decimal, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateProductRetailPriceAsync
                UpdatedPrices(productId) = newRetailPrice
                Return Task.FromResult(1)
            End Function

            Public Function InsertProductPriceHistoryAsync(tx As IPurchasingTransaction, entry As ProductPriceHistoryInsertDto, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertProductPriceHistoryAsync
                PriceHistory.Add(entry)
                Return Task.CompletedTask
            End Function

            Public Function InsertPriceChangeAlertsAsync(tx As IPurchasingTransaction, alertsList As IReadOnlyList(Of PriceChangeAlert), Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertPriceChangeAlertsAsync
                For Each a As PriceChangeAlert In alertsList
                    a.Id = Alerts.Count + 1
                    Alerts.Add(a)
                Next
                Return Task.CompletedTask
            End Function

            Public Function GetPriceChangeAlertsAsync(Optional unacknowledgedOnly As Boolean = True, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of PriceChangeAlert)) Implements IPurchaseOrderIntakeStore.GetPriceChangeAlertsAsync
                Return Task.FromResult(Of IReadOnlyList(Of PriceChangeAlert))(Alerts.Where(Function(a) Not unacknowledgedOnly OrElse Not a.IsAcknowledged).ToList())
            End Function

            Public Function AcknowledgePriceAlertAsync(tx As IPurchasingTransaction, alertId As Integer, acknowledgedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.AcknowledgePriceAlertAsync
                Dim a = Alerts.FirstOrDefault(Function(x) x.Id = alertId AndAlso Not x.IsAcknowledged)
                If a Is Nothing Then Return Task.FromResult(0)
                a.IsAcknowledged = True
                Return Task.FromResult(1)
            End Function

            Public Function InsertAccountsPayableAsync(tx As IPurchasingTransaction, entry As AccountsPayableEntry, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayableAsync
                entry.Id = Payables.Count + 1
                Payables(entry.Id) = entry
                Return Task.FromResult(entry.Id)
            End Function

            Public Function GetAccountsPayableAsync(filterMode As AccountsPayableFilter, manilaTodayStartUtc As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry)) Implements IPurchaseOrderIntakeStore.GetAccountsPayableAsync
                Return Task.FromResult(Of IReadOnlyList(Of AccountsPayableEntry))(Payables.Values.ToList())
            End Function

            Public Function GetAccountsPayableByIdForUpdateAsync(tx As IPurchasingTransaction, apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry) Implements IPurchaseOrderIntakeStore.GetAccountsPayableByIdForUpdateAsync
                Dim ap As AccountsPayableEntry = Nothing
                Payables.TryGetValue(apId, ap)
                Return Task.FromResult(ap)
            End Function

            Public Function UpdateAccountsPayableSettlementAsync(tx As IPurchasingTransaction, apId As Integer, newAmountPaid As Decimal, newBalance As Decimal, isPaid As Boolean, notes As String, expectedRowVersion As ULong, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.UpdateAccountsPayableSettlementAsync
                If Not Payables.ContainsKey(apId) OrElse Payables(apId).RowVersion <> expectedRowVersion Then Return Task.FromResult(0)
                Payables(apId).AmountPaid = newAmountPaid
                Payables(apId).Balance = newBalance
                Payables(apId).IsPaid = isPaid
                Payables(apId).Notes = notes
                Payables(apId).RowVersion += 1UL
                Return Task.FromResult(1)
            End Function

            Public Function InsertAccountsPayablePaymentAsync(tx As IPurchasingTransaction, payment As AccountsPayablePayment, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertAccountsPayablePaymentAsync
                payment.Id = ApPayments.Count + 1
                ApPayments.Add(payment)
                Return Task.FromResult(payment.Id)
            End Function

            Public Function GetAccountsPayablePaymentsAsync(apId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment)) Implements IPurchaseOrderIntakeStore.GetAccountsPayablePaymentsAsync
                Return Task.FromResult(Of IReadOnlyList(Of AccountsPayablePayment))(ApPayments.Where(Function(p) p.AccountsPayableId = apId).ToList())
            End Function

            Public Function GetApAgingSnapshotAsync(asOfUtcExclusive As DateTime, Optional vendorId As Integer? = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ApAgingRowDto)) Implements IPurchaseOrderIntakeStore.GetApAgingSnapshotAsync
                Return Task.FromResult(Of IReadOnlyList(Of ApAgingRowDto))(AgingRows.Where(Function(r) Not vendorId.HasValue OrElse r.VendorId = vendorId.Value).ToList())
            End Function

            Public Function InsertJournalEntryAsync(tx As IPurchasingTransaction, draft As JournalPostingDraft, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IPurchaseOrderIntakeStore.InsertJournalEntryAsync
                JournalEntries.Add(draft)
                Return Task.FromResult(JournalEntries.Count)
            End Function

            Public Function GetDashboardSummaryAsync(manilaTodayStartUtc As DateTime, sixMonthWindowStartUtc As DateTime, topVendorsLimit As Integer, Optional ct As CancellationToken = Nothing) As Task(Of PurchasingDashboardSummaryDto) Implements IPurchaseOrderIntakeStore.GetDashboardSummaryAsync
                Return Task.FromResult(New PurchasingDashboardSummaryDto())
            End Function

            Public Function InsertActivityLogAsync(tx As IPurchasingTransaction, entry As VISTA.Shared.Security.ActivityLogEntry, Optional ct As CancellationToken = Nothing) As Task Implements IPurchaseOrderIntakeStore.InsertActivityLogAsync
                ActivityLogs.Add(entry)
                Return Task.CompletedTask
            End Function
        End Class

        Private NotInheritable Class FakeReorderStore
            Implements IReorderStore

            Private ReadOnly _txRunner As FakeTxRunner
            Public ReadOnly StockLevels As New List(Of CurrentStockDto)()
            Public ReadOnly Configs As New Dictionary(Of Integer, ReorderConfig)()
            Public ReadOnly VendorOptions As New Dictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))()
            Public ReadOnly LatestSuggestions As New Dictionary(Of Integer, ReorderSuggestion)()
            Public ReadOnly Suggestions As New List(Of ReorderSuggestion)()
            Public Property LockReleasedAfterCommit As Boolean
            Public Property ThrowTimeoutOnNextLock As Boolean
            Public Property ThrowConflictOnNextConfigInsert As Boolean
            Public ReadOnly Property RestockRequests As New List(Of RestockRequest)()
            Public Property LastSyncedMinThreshold As Integer?

            Public Sub New(txRunner As FakeTxRunner)
                _txRunner = txRunner
            End Sub

            Public Async Function ExecuteUnderReorderLockAsync(Of T)(lockName As String, timeoutSeconds As Integer, work As Func(Of CancellationToken, Task(Of T)), Optional ct As CancellationToken = Nothing) As Task(Of T) Implements IReorderStore.ExecuteUnderReorderLockAsync
                If ThrowTimeoutOnNextLock Then
                    ThrowTimeoutOnNextLock = False
                    Throw New TimeoutException("Simulated lock timeout.")
                End If
                Dim beforeCommits As Integer = _txRunner.CommittedCount
                Dim result As T = Await work(ct)
                LockReleasedAfterCommit = (_txRunner.CommittedCount > beforeCommits)
                Return result
            End Function

            Public Function GetCurrentStockLevelsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CurrentStockDto)) Implements IReorderStore.GetCurrentStockLevelsAsync
                Return Task.FromResult(Of IReadOnlyList(Of CurrentStockDto))(StockLevels)
            End Function

            Public Function GetAllReorderConfigsByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderConfig)) Implements IReorderStore.GetAllReorderConfigsByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, ReorderConfig))(Configs)
            End Function

            Public Function GetConfigurationGridRowsAsync(Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderConfig)) Implements IReorderStore.GetConfigurationGridRowsAsync
                Return Task.FromResult(Of IReadOnlyList(Of ReorderConfig))(Configs.Values.ToList())
            End Function

            Public Function GetActiveCatalogVendorOptionsAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto))) Implements IReorderStore.GetActiveCatalogVendorOptionsAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, IReadOnlyList(Of CatalogVendorOptionDto)))(VendorOptions)
            End Function

            Public Function GetLatestSuggestionsByProductAsync(tx As IPurchasingTransaction, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion)) Implements IReorderStore.GetLatestSuggestionsByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, ReorderSuggestion))(LatestSuggestions)
            End Function

            Public Function GetOpenConvertedPoIdsAsync(tx As IPurchasingTransaction, poIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlySet(Of Integer)) Implements IReorderStore.GetOpenConvertedPoIdsAsync
                Return Task.FromResult(Of IReadOnlySet(Of Integer))(New HashSet(Of Integer)())
            End Function

            Public Function GetSuggestionsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsAsync
                Return Task.FromResult(Of IReadOnlyList(Of ReorderSuggestion))(Suggestions)
            End Function

            Public Function GetSuggestionByIdForUpdateAsync(tx As IPurchasingTransaction, suggestionId As Integer, Optional ct As CancellationToken = Nothing) As Task(Of ReorderSuggestion) Implements IReorderStore.GetSuggestionByIdForUpdateAsync
                Return Task.FromResult(Suggestions.FirstOrDefault(Function(s) s.Id = suggestionId))
            End Function

            Public Function InsertSuggestionsAsync(tx As IPurchasingTransaction, newSuggestions As IReadOnlyList(Of ReorderSuggestion), Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.InsertSuggestionsAsync
                For Each s As ReorderSuggestion In newSuggestions
                    s.Id = Suggestions.Count + 1
                    Suggestions.Add(s)
                Next
                Return Task.CompletedTask
            End Function

            Public Function MarkSuggestionAcceptedAsync(tx As IPurchasingTransaction, suggestionId As Integer, convertedPoId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionAcceptedAsync
                Dim s = Suggestions.FirstOrDefault(Function(x) x.Id = suggestionId AndAlso x.Status = "Pending")
                If s Is Nothing Then Return Task.FromResult(0)
                s.Status = "Accepted"
                s.ConvertedToPOId = convertedPoId
                Return Task.FromResult(1)
            End Function

            Public Function MarkSuggestionDismissedAsync(tx As IPurchasingTransaction, suggestionId As Integer, modifiedBy As String, modifiedAtUtc As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionDismissedAsync
                Dim s = Suggestions.FirstOrDefault(Function(x) x.Id = suggestionId AndAlso x.Status = "Pending")
                If s Is Nothing Then Return Task.FromResult(0)
                s.Status = "Dismissed"
                Return Task.FromResult(1)
            End Function

            Public Function UpsertReorderConfigAsync(tx As IPurchasingTransaction, config As ReorderConfig, expectedRowVersion As ULong?, user As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.UpsertReorderConfigAsync
                If ThrowConflictOnNextConfigInsert Then
                    ThrowConflictOnNextConfigInsert = False
                    Throw New ConcurrencyConflictException("Pur_ReorderConfigs", config.ProductId.ToString())
                End If
                config.Id = Configs.Count + 1
                Configs(config.ProductId) = config
                Return Task.FromResult(1)
            End Function

            Public Function SyncProductMinimumThresholdAsync(tx As IPurchasingTransaction, productId As Integer, minimumThreshold As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task Implements IReorderStore.SyncProductMinimumThresholdAsync
                LastSyncedMinThreshold = minimumThreshold
                Return Task.CompletedTask
            End Function

            Public Function GetNetPosSales30DaysAsync(windowStartUtc As DateTime, windowEndUtcExclusive As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetNetPosSales30DaysAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function

            Public Function GetOnOrderQuantitiesByProductAsync(Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyDictionary(Of Integer, Integer)) Implements IReorderStore.GetOnOrderQuantitiesByProductAsync
                Return Task.FromResult(Of IReadOnlyDictionary(Of Integer, Integer))(New Dictionary(Of Integer, Integer)())
            End Function

            Public Function GetExpiringStockByProductAsync(manilaTodayStartUtc As DateTime, Optional tx As IPurchasingTransaction = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))) Implements IReorderStore.GetExpiringStockByProductAsync
                Return Task.FromResult(Of IReadOnlyList(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime)))(Array.Empty(Of (ProductId As Integer, QuantityRemaining As Integer, ExpiryDate As DateTime))())
            End Function

            Public Function GetRestockRequestsAsync(Optional statusFilter As String = Nothing, Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsAsync
                If String.IsNullOrWhiteSpace(statusFilter) Then
                    Return Task.FromResult(Of IReadOnlyList(Of RestockRequest))(RestockRequests)
                End If
                Return Task.FromResult(Of IReadOnlyList(Of RestockRequest))(RestockRequests.Where(Function(r) String.Equals(r.Status, statusFilter, StringComparison.Ordinal)).ToList())
            End Function

            Public Function GetRestockRequestsByIdsForUpdateAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of RestockRequest)) Implements IReorderStore.GetRestockRequestsByIdsForUpdateAsync
                Dim setIds As New HashSet(Of Integer)(requestIds)
                Return Task.FromResult(Of IReadOnlyList(Of RestockRequest))(RestockRequests.Where(Function(r) setIds.Contains(r.Id)).ToList())
            End Function

            Public Function MarkRestockRequestsConvertedAsync(tx As IPurchasingTransaction, requestIds As IReadOnlyList(Of Integer), convertedPoId As Integer, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkRestockRequestsConvertedAsync
                Dim count As Integer = 0
                For Each r In RestockRequests
                    If requestIds.Contains(r.Id) AndAlso String.Equals(r.Status, "Open", StringComparison.Ordinal) Then
                        r.Status = "ConvertedToPO"
                        r.ConvertedToPOId = convertedPoId
                        r.ReviewedBy = reviewedBy
                        r.ReviewedAt = utcNow
                        r.ReviewNotes = reviewNotes
                        count += 1
                    End If
                Next
                Return Task.FromResult(count)
            End Function

            Public Function DismissRestockRequestAsync(tx As IPurchasingTransaction, requestId As Integer, expectedRowVersion As ULong, reviewedBy As String, utcNow As DateTime, reviewNotes As String, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.DismissRestockRequestAsync
                Dim req = RestockRequests.FirstOrDefault(Function(r) r.Id = requestId AndAlso r.RowVersion = expectedRowVersion AndAlso String.Equals(r.Status, "Open", StringComparison.Ordinal))
                If req Is Nothing Then Return Task.FromResult(0)
                req.Status = "Dismissed"
                req.ReviewedBy = reviewedBy
                req.ReviewedAt = utcNow
                req.ReviewNotes = reviewNotes
                Return Task.FromResult(1)
            End Function

            Public Function GetSuggestionsByIdsForUpdateAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of ReorderSuggestion)) Implements IReorderStore.GetSuggestionsByIdsForUpdateAsync
                Dim setIds As New HashSet(Of Integer)(suggestionIds)
                Return Task.FromResult(Of IReadOnlyList(Of ReorderSuggestion))(Suggestions.Where(Function(s) setIds.Contains(s.Id)).ToList())
            End Function

            Public Function MarkSuggestionsAcceptedAsync(tx As IPurchasingTransaction, suggestionIds As IReadOnlyList(Of Integer), convertedPoId As Integer, modifiedBy As String, utcNow As DateTime, Optional ct As CancellationToken = Nothing) As Task(Of Integer) Implements IReorderStore.MarkSuggestionsAcceptedAsync
                Dim count As Integer = 0
                For Each s In Suggestions
                    If suggestionIds.Contains(s.Id) AndAlso String.Equals(s.Status, "Pending", StringComparison.Ordinal) Then
                        s.Status = "Accepted"
                        s.ConvertedToPOId = convertedPoId
                        count += 1
                    End If
                Next
                Return Task.FromResult(count)
            End Function
        End Class
    End Class
End Namespace
