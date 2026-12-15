Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Finance
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class CreditManagementService
        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _creditStore As IPosCreditStore
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _shiftStore As IPosShiftStore

        Public Sub New(
            txRunner As IPosTransactionRunner,
            creditStore As IPosCreditStore,
            catalogStore As IPosCatalogAndSalesStore,
            Optional shiftStore As IPosShiftStore = Nothing)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If creditStore Is Nothing Then Throw New ArgumentNullException(NameOf(creditStore))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            _txRunner = txRunner
            _creditStore = creditStore
            _catalogStore = catalogStore
            _shiftStore = shiftStore
        End Sub

        Public Function GetAccountsAsync(
            Optional searchTerm As String = Nothing,
            Optional includeDeleted As Boolean = False,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditAccount))

            Return _creditStore.GetAccountsAsync(searchTerm, includeDeleted, ct)
        End Function

        Public Function GetAccountByIdAsync(
            id As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of CreditAccount)

            Return _creditStore.GetAccountByIdAsync(id, Nothing, RowLockMode.None, ct)
        End Function

        Public Function GetCreditSummaryStats(
            accounts As IReadOnlyList(Of CreditAccount),
            Optional overdueAccountIds As IReadOnlyCollection(Of Integer) = Nothing) As CreditAccountSummaryStats

            If accounts Is Nothing Then Throw New ArgumentNullException(NameOf(accounts))

            Dim overdueCutoffUtc As DateTime = PosDateNormalization.GetManila30DaysAgoStartUtc()
            Dim totalOutstanding As Decimal = 0D
            Dim blockedCount As Integer = 0
            Dim overdueCount As Integer = 0

            For Each acc As CreditAccount In accounts
                If acc.IsDeleted Then Continue For
                totalOutstanding += acc.CurrentBalance
                If acc.IsBlocked Then blockedCount += 1
                Dim isOverdue As Boolean = If(
                    overdueAccountIds IsNot Nothing,
                    acc.CurrentBalance > 0D AndAlso overdueAccountIds.Contains(acc.Id),
                    acc.CurrentBalance > 0D AndAlso (Not acc.LastTransactionDate.HasValue OrElse acc.LastTransactionDate.Value < overdueCutoffUtc))
                If isOverdue Then
                    overdueCount += 1
                End If
            Next

            Return New CreditAccountSummaryStats() With {
                .TotalOutstanding = totalOutstanding,
                .BlockedCount = blockedCount,
                .OverdueCount = overdueCount
            }
        End Function

        Public Function GetCreditReturnsByAccountAsync(
            creditAccountId As Integer,
            Optional limit As Integer = 100,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditReturnHistoryItem))

            Return _creditStore.GetCreditReturnsByAccountAsync(creditAccountId, limit, ct)
        End Function

        Public Function GetPaymentHistoryAsync(
            creditAccountId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditPayment))

            Return _creditStore.GetPaymentHistoryAsync(creditAccountId, ct)
        End Function

        Public Function GetCreditTransactionsAsync(
            creditAccountId As Integer,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of CreditTransactionHistoryItem))

            Return _creditStore.GetCreditTransactionsAsync(creditAccountId, ct)
        End Function

        Public Async Function GetArAgingSummaryAsync(
            Optional asOfManilaDate As Date? = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of ArAgingSummaryDto)

            Dim effectiveDate As Date = If(asOfManilaDate.HasValue, asOfManilaDate.Value.Date, ManilaBusinessClock.TodayManila())
            Dim rows As IReadOnlyList(Of ArAgingRowDto) = Await _creditStore.GetArAgingCandidatesAsync(ct).ConfigureAwait(False)

            Dim totalOutstanding As Decimal = 0D
            Dim b0To30 As Decimal = 0D
            Dim b31To60 As Decimal = 0D
            Dim b61To90 As Decimal = 0D
            Dim b90Plus As Decimal = 0D

            For Each row As ArAgingRowDto In rows
                Dim anchorManilaDate As Date = If(
                    row.AnchorTransactionDateUtc.HasValue,
                    PosDateNormalization.ToManilaDateTime(row.AnchorTransactionDateUtc.Value).Date,
                    effectiveDate)
                Dim ageDays As Integer = Math.Max(0, (effectiveDate - anchorManilaDate).Days)
                row.AgeDays = ageDays
                If ageDays <= 30 Then
                    row.AgingBucket = "0-30"
                    b0To30 += row.CurrentBalance
                ElseIf ageDays <= 60 Then
                    row.AgingBucket = "31-60"
                    b31To60 += row.CurrentBalance
                ElseIf ageDays <= 90 Then
                    row.AgingBucket = "61-90"
                    b61To90 += row.CurrentBalance
                Else
                    row.AgingBucket = "90+"
                    b90Plus += row.CurrentBalance
                End If
                totalOutstanding += row.CurrentBalance
            Next

            Return New ArAgingSummaryDto() With {
                .AsOfDateUtc = PosDateNormalization.GetManilaDayRangeUtc(effectiveDate).StartUtc,
                .TotalOutstanding = Math.Round(totalOutstanding, 2, MidpointRounding.ToEven),
                .Bucket0To30 = Math.Round(b0To30, 2, MidpointRounding.ToEven),
                .Bucket31To60 = Math.Round(b31To60, 2, MidpointRounding.ToEven),
                .Bucket61To90 = Math.Round(b61To90, 2, MidpointRounding.ToEven),
                .Bucket90Plus = Math.Round(b90Plus, 2, MidpointRounding.ToEven),
                .Rows = rows
            }
        End Function

        Public Async Function CreateAccountAsync(
            request As SaveCreditAccountRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CREDIT_MANAGE,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            Dim validated = ValidateSaveRequest(request)
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of Integer)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim acc As New CreditAccount() With {
                        .CustomerName = validated.Name,
                        .Phone = validated.Phone,
                        .Address = validated.Address,
                        .Notes = validated.Notes,
                        .CurrentBalance = 0.0000D,
                        .TotalCreditExtended = 0.0000D,
                        .TotalPaymentsReceived = 0.0000D,
                        .IsBlocked = False,
                        .IsDeleted = False,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    Return Await _creditStore.InsertAccountAsync(tx, acc, attemptCt).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function UpdateAccountAsync(
            id As Integer,
            expectedRowVersion As ULong,
            request As SaveCreditAccountRequest,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CREDIT_MANAGE,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Credit account ID must be greater than zero.", NameOf(id))
            Dim validated = ValidateSaveRequest(request)
            Dim currentUser As String = SessionContext.CurrentUsername

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim existing As CreditAccount = Await _creditStore.GetAccountByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Credit account #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pos_CreditAccounts", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Credit account #{id} has been archived.")
                    End If

                    Dim affected As Integer = Await _creditStore.UpdateAccountDetailsAsync(
                        tx, id, expectedRowVersion, validated.Name, validated.Phone, validated.Address, validated.Notes, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_CreditAccounts", id.ToString())
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function SoftDeleteAccountAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CREDIT_MANAGE,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If id <= 0 Then Throw New ArgumentException("Credit account ID must be greater than zero.", NameOf(id))
            Dim currentUser As String = SessionContext.CurrentUsername

            Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())
                    Dim existing As CreditAccount = Await _creditStore.GetAccountByIdAsync(id, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Credit account #{id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pos_CreditAccounts", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Credit account #{id} is already archived.")
                    End If
                    If existing.CurrentBalance > 0.0000D Then
                        Throw New InvalidOperationException($"Cannot archive credit account with outstanding balance ({existing.CurrentBalance:N2}).")
                    End If

                    Dim affected As Integer = Await _creditStore.SoftDeleteAccountAsync(
                        tx, id, expectedRowVersion, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_CreditAccounts", id.ToString())
                    End If
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Public Async Function RecordPaymentAsync(
            request As RecordCreditPaymentRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of Integer)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_CREDIT_MANAGE,
                UserRole.Cashier,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))
            If request.CreditAccountId <= 0 Then
                Throw New ArgumentException("CreditAccountId must be greater than zero.", NameOf(request))
            End If
            If request.PaymentMethod = PaymentMethod.Credit OrElse Not System.Enum.IsDefined(GetType(PaymentMethod), request.PaymentMethod) Then
                Throw New ArgumentException("Credit payments must use Cash, GCash, or BankTransfer.", NameOf(request))
            End If
            If request.Amount <= 0D Then
                Throw New ArgumentException("Payment amount must be greater than zero.", NameOf(request))
            End If
            If Math.Round(request.Amount, 2, MidpointRounding.ToEven) <> request.Amount Then
                Throw New ArgumentException("Payment amount cannot exceed 2 decimal places.", NameOf(request))
            End If

            Dim notes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of Integer)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    ' 1. Acc_FinancialPeriods (LOCK IN SHARE MODE)
                    Dim periodId As Integer? = Await _catalogStore.GetOpenManilaPeriodIdAsync(tx, utcNow, attemptCt).ConfigureAwait(False)
                    If Not periodId.HasValue Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing. Utang collections cannot be posted.")
                    End If

                    ' 2. Optional Pos_CashierShifts (LOCK IN SHARE MODE, Status = Open)
                    If request.ShiftId.HasValue Then
                        If _shiftStore Is Nothing Then
                            Throw New InvalidOperationException("Shift store is not configured for shift-scoped utang collection.")
                        End If
                        Dim activeShift As CashierShift = Await _shiftStore.GetShiftByIdAsync(
                            request.ShiftId.Value, tx, RowLockMode.Share, attemptCt).ConfigureAwait(False)
                        If activeShift Is Nothing OrElse activeShift.Status <> CashierShiftStatus.Open Then
                            Throw New InvalidOperationException($"Cashier shift #{request.ShiftId.Value} is missing or closed.")
                        End If
                    End If

                    ' 3. Pos_CreditAccounts (FOR UPDATE)
                    Dim existing As CreditAccount = Await _creditStore.GetAccountByIdAsync(request.CreditAccountId, tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Credit account #{request.CreditAccountId} was not found.")
                    End If
                    If existing.RowVersion <> request.ExpectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pos_CreditAccounts", request.CreditAccountId.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException($"Credit account #{request.CreditAccountId} has been archived.")
                    End If
                    If request.Amount > existing.CurrentBalance Then
                        Throw New InvalidOperationException($"Payment amount ({request.Amount:N2}) exceeds current balance ({existing.CurrentBalance:N2}).")
                    End If

                    Dim affected As Integer = Await _creditStore.ApplyCreditReductionAsync(
                        tx, request.CreditAccountId, request.ExpectedRowVersion, request.Amount, True, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_CreditAccounts", request.CreditAccountId.ToString())
                    End If

                    Dim payment As New CreditPayment() With {
                        .CreditAccountId = request.CreditAccountId,
                        .ShiftId = request.ShiftId,
                        .PaymentAmount = request.Amount,
                        .PaymentDate = utcNow,
                        .PaymentMethod = request.PaymentMethod,
                        .Notes = notes,
                        .ReceivedBy = currentUser,
                        .CreatedBy = currentUser,
                        .CreatedAt = utcNow
                    }
                    Dim paymentId As Integer = Await _creditStore.InsertCreditPaymentAsync(tx, payment, attemptCt).ConfigureAwait(False)

                    ' 5. Post GL Entry LAST (Dr Cash/E-Wallet/Bank / Cr 1120 AR)
                    Dim debitCode As String
                    Select Case request.PaymentMethod
                        Case PaymentMethod.Cash
                            debitCode = GlAccountCodes.CashOnHand
                        Case PaymentMethod.GCash
                            debitCode = GlAccountCodes.EWalletClearing
                        Case PaymentMethod.BankTransfer
                            debitCode = GlAccountCodes.CashInBank
                        Case Else
                            Throw New ArgumentOutOfRangeException(NameOf(request), "Unsupported payment method for utang collection.")
                    End Select

                    Dim glDraft As JournalPostingDraft = New JournalPostingBuilder().
                        AddDebit(debitCode, request.Amount, $"Utang collection ({existing.CustomerName})").
                        AddCredit(GlAccountCodes.AccountsReceivable, request.Amount, $"AR settlement ({existing.CustomerName})").
                        Build(
                            JournalEntryType.Operational,
                            "VISTA.PointOfSale",
                            $"CRED-PAY-{paymentId}",
                            periodId.Value,
                            utcNow,
                            $"Utang collection from {existing.CustomerName} ({request.PaymentMethod})",
                            currentUser)
                    Await _catalogStore.InsertJournalEntryAsync(tx, glDraft, attemptCt).ConfigureAwait(False)
                    Return paymentId
                End Function,
                ct).ConfigureAwait(False)
        End Function

        Private Shared Function ValidateSaveRequest(request As SaveCreditAccountRequest) As (Name As String, Phone As String, Address As String, Notes As String)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim name As String = If(request.CustomerName, String.Empty).Trim()
            If String.IsNullOrEmpty(name) OrElse name.Length > 255 Then
                Throw New ArgumentException("CustomerName must be between 1 and 255 characters.", NameOf(request))
            End If

            Dim phone As String = If(String.IsNullOrWhiteSpace(request.Phone), Nothing, request.Phone.Trim())
            If phone IsNot Nothing AndAlso phone.Length > 64 Then
                Throw New ArgumentException("Phone cannot exceed 64 characters.", NameOf(request))
            End If

            Dim address As String = If(String.IsNullOrWhiteSpace(request.Address), Nothing, request.Address.Trim())
            If address IsNot Nothing AndAlso address.Length > 512 Then
                Throw New ArgumentException("Address cannot exceed 512 characters.", NameOf(request))
            End If

            Dim notes As String = If(String.IsNullOrWhiteSpace(request.Notes), Nothing, request.Notes.Trim())
            Return (name, phone, address, notes)
        End Function
    End Class
End Namespace
