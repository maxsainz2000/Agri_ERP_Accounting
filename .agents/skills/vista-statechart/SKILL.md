---
name: vista-statechart
description: Emit a concise Mermaid stateDiagram-v2 (inline in chat or as an artifact, never as stray repo markdown) with invalid-transition guards and InnoDB lock-order/RowVersion annotations before or after modifying stateful VISTA lifecycles.
---

# VISTA Statechart Workflow

Use this skill whenever designing, modifying, or reviewing a stateful lifecycle in VISTA.

## Output Rules

1. **No stray repo markdown:** Emit the Mermaid `stateDiagram-v2` inline in chat or in an Antigravity artifact—never create unsolicited `.md` files in the repository.
2. **Distinguish persisted vs. derived state:** Label persisted MariaDB `ENUM`/column values accurately and separate them from UI/operational derived states.
3. **Annotate concurrency & guards:** List rejected/invalid transitions (e.g., `RowVersion` conflict, closed `Acc_FinancialPeriods`, app-enforced `HasFiledVatReturnCoveringAsync` `LOCK IN SHARE MODE` / `InvalidOperationException`, `SQLSTATE '45000'` immutability triggers) and the InnoDB `FOR UPDATE` / `SHARE` lock order.

---

## Authoritative Lifecycle References

| Lifecycle | Persisted Enum / Columns vs. Derived States | Authoritative Spec & Source |
| :--- | :--- | :--- |
| **Purchase Order** | Persisted `PurchaseOrderStatus`: `Draft (1)`, `Submitted (2)`, `Received (3)`, `Verified (4)`, `Closed (5)`, `Cancelled (6)` (+ RTV debit memo linkage) | [`vista_procurement.md`](../../../docs/designs/vista_procurement.md), [`PurchaseOrderStatus.vb`](../../../src/VISTA.Procurement/VISTA.Procurement/Domain/PurchaseOrderStatus.vb) |
| **Xendit Payment Intents** | Persisted `PaymentIntentStatus` (`Pos_PaymentIntents.Status`): `Pending`, `Paid`, `Completed`, `Failed`, `Expired`, `Cancelled`, `PaidUnreconciled`, `RefundingUnreconciled`, `RefundingVoid`, `Refunded` | [`vista_pos.md`](../../../docs/designs/vista_pos.md), [`PosEnums.vb`](../../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb) |
| **Cashier Shifts** | Persisted `CashierShiftStatus` (`Pos_CashierShifts.Status`): `Open (1)`, `Closed (2)`; operational events: `X-Reading` (non-closing snapshot), `Z-Reading` (blind cash count & closeout) | [`vista_pos.md`](../../../docs/designs/vista_pos.md), [`PosEnums.vb`](../../../src/VISTA.PointOfSale/VISTA.PointOfSale/Domain/PosEnums.vb) |
| **POS Returns & Voids** | Persisted columns (`Pos_SalesTransactions.IsVoided`, `Pos_SalesReturns` / returned qty); derived states: `Completed`, `PartiallyReturned`, `FullyReturned`, `Voided` (filed-period blocking via `HasFiledVatReturnCoveringAsync` `LOCK IN SHARE MODE`) | [`vista_pos.md`](../../../docs/designs/vista_pos.md), [`VoidTransactionService.vb`](../../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/VoidTransactionService.vb) |
| **Customer *Utang* Credit** | Persisted `Pos_CreditAccounts` columns (`CurrentBalance`, `IsBlocked`, `LastTransactionDate`, `IsDeleted`) with zero-balance gate (`IsBlocked = 0` and `CurrentBalance = 0.0000`); derived UI statuses: `Blocked (Overdue)`, `Blocked`, `Overdue`, `Open`, `Cleared` | [`vista_pos.md`](../../../docs/designs/vista_pos.md), [`CreditManagementService.vb`](../../../src/VISTA.PointOfSale/VISTA.PointOfSale/Services/CreditManagementService.vb) |
