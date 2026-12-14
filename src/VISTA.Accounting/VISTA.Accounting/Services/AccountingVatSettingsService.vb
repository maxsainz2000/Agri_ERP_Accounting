Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports System.Text.RegularExpressions
Imports System.Threading
Imports VISTA.Accounting.Domain
Imports VISTA.Accounting.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class AccountingVatSettingsService
        Private Shared ReadOnly TinRegex As New Regex("^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$", RegexOptions.Compiled Or RegexOptions.CultureInvariant)

        Private ReadOnly _txRunner As IAccountingTransactionRunner
        Private ReadOnly _ledgerStore As ILedgerAndPeriodStore
        Private ReadOnly _vatStore As IVatReportingStore

        Public Sub New(
            txRunner As IAccountingTransactionRunner,
            ledgerStore As ILedgerAndPeriodStore,
            vatStore As IVatReportingStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If ledgerStore Is Nothing Then Throw New ArgumentNullException(NameOf(ledgerStore))
            If vatStore Is Nothing Then Throw New ArgumentNullException(NameOf(vatStore))
            _txRunner = txRunner
            _ledgerStore = ledgerStore
            _vatStore = vatStore
        End Sub

        Public Async Function GetCurrentAsync(Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot)
            AccountingRoleGuard.AssertCanRead()
            Dim cfg As VatConfigurationSnapshot = Await _vatStore.GetVatConfigurationAsync(Nothing, RowLockMode.None, ct).ConfigureAwait(False)
            If cfg Is Nothing Then
                Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing.")
            End If
            Return cfg
        End Function

        Public Shared Function IsValidBirTinFormat(tin As String) As Boolean
            If String.IsNullOrWhiteSpace(tin) Then Return False
            Return TinRegex.IsMatch(tin.Trim())
        End Function

        Public Async Function UpdateAsync(
            request As UpdateAccountingVatSettingsRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of VatConfigurationSnapshot)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_VAT_CONFIG,
                UserRole.Accountant,
                UserRole.Manager,
                UserRole.SuperAdmin)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim businessName As String = If(request.BusinessName, String.Empty).Trim()
            If businessName.Length = 0 OrElse businessName.Length > 255 Then
                Throw New ArgumentException("Business name must be between 1 and 255 characters.", NameOf(request))
            End If

            Dim businessAddress As String = If(request.BusinessAddress, String.Empty).Trim()
            If businessAddress.Length = 0 OrElse businessAddress.Length > 512 Then
                Throw New ArgumentException("Business address must be between 1 and 512 characters.", NameOf(request))
            End If

            If request.VatRate <= 0D OrElse request.VatRate >= 1D Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "VAT rate must be strictly between 0 and 1 (e.g., 0.1200).")
            End If
            If request.NonVatPercentageTaxRate <= 0D OrElse request.NonVatPercentageTaxRate >= 1D Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Non-VAT percentage tax rate must be strictly between 0 and 1 (e.g., 0.0300).")
            End If

            Dim tinTrimmed As String = If(request.BusinessTIN, String.Empty).Trim()
            If request.IsVatRegistered Then
                If Not IsValidBirTinFormat(tinTrimmed) Then
                    Throw New ArgumentException("VAT-registered stores require a valid BIR TIN (e.g., 123-456-789-000 or 123-456-789-00000).", NameOf(request))
                End If
            ElseIf tinTrimmed.Length > 0 AndAlso Not IsValidBirTinFormat(tinTrimmed) Then
                Throw New ArgumentException("Business TIN format is invalid (expected XXX-XXX-XXX or XXX-XXX-XXX-000).", NameOf(request))
            End If

            Dim normalizedTin As String = If(tinTrimmed.Length = 0, Nothing, tinTrimmed)
            Dim rawUtc As DateTime = ManilaBusinessClock.UtcNow()
            Dim utcNow As DateTime = New DateTime(rawUtc.Ticks - (rawUtc.Ticks Mod 10L), DateTimeKind.Utc)

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IAccountingTransaction, token As CancellationToken) As Task(Of VatConfigurationSnapshot)
                    Dim periodOpen As Boolean = Await _ledgerStore.IsManilaPeriodOpenAsync(tx, utcNow, token).ConfigureAwait(False)
                    If Not periodOpen Then
                        Throw New InvalidOperationException("The active Manila financial period is closed. Tax configuration cannot be modified.")
                    End If

                    Dim affected As Integer = Await _vatStore.UpdateVatConfigurationAsync(
                        tx,
                        request.IsVatRegistered,
                        request.VatRate,
                        request.NonVatPercentageTaxRate,
                        utcNow,
                        normalizedTin,
                        businessName,
                        businessAddress,
                        SessionContext.CurrentUsername,
                        utcNow,
                        request.ExpectedRowVersion,
                        token).ConfigureAwait(False)

                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException(
                            "Pos_VatConfiguration",
                            "1",
                            "Tax configuration was updated concurrently by another terminal. Reload and try again.")
                    End If

                    Dim summaryText As String =
                        $"Updated store tax settings: Mode={If(request.IsVatRegistered, "VAT", "Non-VAT")}, " &
                        $"VatRate={request.VatRate.ToString("0.####", CultureInfo.InvariantCulture)}, " &
                        $"PctRate={request.NonVatPercentageTaxRate.ToString("0.####", CultureInfo.InvariantCulture)}."

                    Await _vatStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.Accounting",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = SessionContext.CurrentUsername,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.VAT_CONFIG_UPDATED,
                            .EntityType = "Pos_VatConfiguration",
                            .EntityId = "1",
                            .Summary = summaryText,
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        token).ConfigureAwait(False)

                    Dim refreshed As VatConfigurationSnapshot = Await _vatStore.GetVatConfigurationAsync(tx, RowLockMode.None, token).ConfigureAwait(False)
                    If refreshed Is Nothing Then
                        Throw New InvalidOperationException("Pos_VatConfiguration (Id = 1) is missing after update.")
                    End If
                    Return refreshed
                End Function,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
