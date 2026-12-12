Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class AccountsPayableService
        Private ReadOnly _txRunner As IPurchasingTransactionRunner
        Private ReadOnly _intakeStore As IPurchaseOrderIntakeStore

        Public Sub New(txRunner As IPurchasingTransactionRunner, intakeStore As IPurchaseOrderIntakeStore)
            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If intakeStore Is Nothing Then Throw New ArgumentNullException(NameOf(intakeStore))
            _txRunner = txRunner
            _intakeStore = intakeStore
        End Sub

        Public Function GetEntriesAsync(
            filterMode As AccountsPayableFilter,
            Optional vendorId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayableEntry))

            ProcurementAccessGuard.AssertCanView()
            Dim manilaTodayStartUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(ManilaBusinessClock.TodayManila()).StartUtc
            Return _intakeStore.GetAccountsPayableAsync(filterMode, manilaTodayStartUtc, vendorId, ct)
        End Function

        Public Function GetPaymentHistoryAsync(
            apEntryId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of AccountsPayablePayment))

            ProcurementAccessGuard.AssertCanView()
            If apEntryId <= 0 Then
                Throw New ArgumentOutOfRangeException(NameOf(apEntryId), "Accounts payable entry ID must be positive.")
            End If
            Return _intakeStore.GetAccountsPayablePaymentsAsync(apEntryId, ct)
        End Function

        Public Async Function GetAgingSummaryAsync(
            Optional asOfManilaDate As Date? = Nothing,
            Optional vendorId As Integer? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of ApAgingSummaryDto)

            ProcurementAccessGuard.AssertCanView()
            Dim effectiveDate As Date = If(asOfManilaDate.HasValue, asOfManilaDate.Value.Date, ManilaBusinessClock.TodayManila())
            Dim asOfUtcExclusive As DateTime = ManilaBusinessClock.GetDayBoundsUtc(effectiveDate).EndUtcExclusive
            Dim rawRows As IReadOnlyList(Of ApAgingRowDto) = Await _intakeStore.GetApAgingSnapshotAsync(asOfUtcExclusive, vendorId, ct).ConfigureAwait(False)

            Dim totalOutstanding As Decimal = 0D
            Dim b0To30 As Decimal = 0D
            Dim b31To60 As Decimal = 0D
            Dim b61To90 As Decimal = 0D
            Dim b90Plus As Decimal = 0D

            For Each row As ApAgingRowDto In rawRows
                Dim invManilaDate As Date = ManilaBusinessClock.ToManila(row.InvoiceDate).Date
                Dim ageDays As Integer = Math.Max(0, (effectiveDate - invManilaDate).Days)
                row.AgeDays = ageDays
                If ageDays <= 30 Then
                    row.AgingBucket = "0-30"
                    b0To30 += row.BalanceAsOfDate
                ElseIf ageDays <= 60 Then
                    row.AgingBucket = "31-60"
                    b31To60 += row.BalanceAsOfDate
                ElseIf ageDays <= 90 Then
                    row.AgingBucket = "61-90"
                    b61To90 += row.BalanceAsOfDate
                Else
                    row.AgingBucket = "90+"
                    b90Plus += row.BalanceAsOfDate
                End If
                totalOutstanding += row.BalanceAsOfDate
            Next

            Return New ApAgingSummaryDto() With {
                .AsOfDateUtc = ManilaBusinessClock.GetDayBoundsUtc(effectiveDate).StartUtc,
                .TotalOutstanding = Math.Round(totalOutstanding, 2, MidpointRounding.ToEven),
                .Bucket0To30 = Math.Round(b0To30, 2, MidpointRounding.ToEven),
                .Bucket31To60 = Math.Round(b31To60, 2, MidpointRounding.ToEven),
                .Bucket61To90 = Math.Round(b61To90, 2, MidpointRounding.ToEven),
                .Bucket90Plus = Math.Round(b90Plus, 2, MidpointRounding.ToEven),
                .Rows = rawRows
            }
        End Function

        Public Function RecordPaymentAsync(
            apEntryId As Integer,
            amount As Decimal,
            notes As String,
            expectedRowVersion As ULong,
            Optional paymentMethod As PaymentMethod = PaymentMethod.Cash,
            Optional referenceNumber As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of AccountsPayableEntry)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_AP_PAY, UserRole.Manager, UserRole.SuperAdmin)

            If amount < 0.01D Then
                Throw New ArgumentOutOfRangeException(NameOf(amount), "Payment amount must be at least 0.01.")
            End If
            If Math.Round(amount, 2, MidpointRounding.ToEven) <> amount Then
                Throw New ArgumentException("Payment amount cannot have more than 2 decimal places.", NameOf(amount))
            End If
            If paymentMethod <> PaymentMethod.Cash AndAlso paymentMethod <> PaymentMethod.BankTransfer Then
                Throw New ArgumentOutOfRangeException(NameOf(paymentMethod), "AP payments must use Cash or BankTransfer.")
            End If
            Dim trimmedRef As String = If(String.IsNullOrWhiteSpace(referenceNumber), Nothing, referenceNumber.Trim())
            If trimmedRef IsNot Nothing AndAlso trimmedRef.Length > 80 Then
                Throw New ArgumentException("Reference number cannot exceed 80 characters.", NameOf(referenceNumber))
            End If

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of AccountsPayableEntry)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim manilaNow As DateTime = ManilaBusinessClock.ToManila(utcNow)

                    ' 1. Acc_FinancialPeriods (LOCK IN SHARE MODE)
                    Dim periodId As Integer? = Await _intakeStore.GetOpenManilaPeriodIdAsync(tx, utcNow, txCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException($"Financial period for {manilaNow:yyyy-MM} (Asia/Manila) is missing or closed.")
                    End If

                    ' 2. Pur_AccountsPayable (FOR UPDATE)
                    Dim existing As AccountsPayableEntry = Await _intakeStore.GetAccountsPayableByIdForUpdateAsync(tx, apEntryId, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Accounts payable entry {apEntryId} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_AccountsPayable", apEntryId.ToString())
                    End If
                    If existing.IsPaid OrElse existing.Balance <= 0D Then
                        Throw New InvalidOperationException("This accounts payable entry is already fully paid.")
                    End If
                    If amount > existing.Balance Then
                        Throw New InvalidOperationException($"Payment amount ({amount:N2}) exceeds remaining balance ({existing.Balance:N2}).")
                    End If

                    Dim newAmountPaid As Decimal = Math.Round(existing.AmountPaid + amount, 2, MidpointRounding.ToEven)
                    Dim newBalance As Decimal = Math.Round(existing.Balance - amount, 2, MidpointRounding.ToEven)
                    Dim isPaid As Boolean = (newBalance = 0D)
                    Dim mergedNotes As String = If(String.IsNullOrWhiteSpace(notes), existing.Notes, notes.Trim())
                    Dim user As String = SessionContext.CurrentUsername

                    Dim rows As Integer = Await _intakeStore.UpdateAccountsPayableSettlementAsync(
                        tx,
                        apEntryId,
                        newAmountPaid,
                        newBalance,
                        isPaid,
                        mergedNotes,
                        expectedRowVersion,
                        user,
                        utcNow,
                        txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_AccountsPayable", apEntryId.ToString())
                    End If

                    ' 3. Insert Pur_AccountsPayablePayments
                    Dim paymentRecord As New AccountsPayablePayment() With {
                        .AccountsPayableId = apEntryId,
                        .PaymentMethod = paymentMethod,
                        .AmountPaid = amount,
                        .ReferenceNumber = trimmedRef,
                        .PaymentDateUtc = utcNow,
                        .CreatedBy = user,
                        .CreatedAt = utcNow
                    }
                    Dim paymentId As Integer = Await _intakeStore.InsertAccountsPayablePaymentAsync(tx, paymentRecord, txCt).ConfigureAwait(False)

                    ' 4. Post GL Entry LAST (Dr 2010 AP / Cr 1010 Cash or Cr 1020 Bank)
                    Dim creditCode As String = If(paymentMethod = PaymentMethod.BankTransfer, GlAccountCodes.CashInBank, GlAccountCodes.CashOnHand)
                    Dim glDraft As JournalPostingDraft = New JournalPostingBuilder().
                        AddDebit(GlAccountCodes.AccountsPayable, amount, $"AP payment ({existing.InvoiceNumber})").
                        AddCredit(creditCode, amount, If(trimmedRef, $"AP {paymentMethod} settlement")).
                        Build(
                            JournalEntryType.Operational,
                            "VISTA.Procurement",
                            $"AP-PAY-{paymentId}",
                            periodId.Value,
                            utcNow,
                            $"AP payment for {existing.VendorName} ({existing.InvoiceNumber})",
                            user)
                    Await _intakeStore.InsertJournalEntryAsync(tx, glDraft, txCt).ConfigureAwait(False)

                    existing.AmountPaid = newAmountPaid
                    existing.Balance = newBalance
                    existing.IsPaid = isPaid
                    existing.Notes = mergedNotes
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function
    End Class
End Namespace
