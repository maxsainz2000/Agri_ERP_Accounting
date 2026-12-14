Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Text.RegularExpressions
Imports System.Threading
Imports VISTA.PointOfSale.Domain
Imports VISTA.PointOfSale.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class VatSettingsService
        Private Shared ReadOnly TinRegex As New Regex("^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$", RegexOptions.Compiled Or RegexOptions.CultureInvariant)

        Private ReadOnly _txRunner As IPosTransactionRunner
        Private ReadOnly _catalogStore As IPosCatalogAndSalesStore
        Private ReadOnly _receiptStore As IPosReceiptAndVatStore

        Public Sub New(
            txRunner As IPosTransactionRunner,
            catalogStore As IPosCatalogAndSalesStore,
            receiptStore As IPosReceiptAndVatStore)

            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            If receiptStore Is Nothing Then Throw New ArgumentNullException(NameOf(receiptStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
            _receiptStore = receiptStore
        End Sub

        Public Function GetCurrentAsync(Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration)
            Return _receiptStore.GetVatConfigurationAsync(Nothing, RowLockMode.None, ct)
        End Function

        Public Shared Function IsValidBirTinFormat(tin As String) As Boolean
            If String.IsNullOrWhiteSpace(tin) Then Return False
            Return TinRegex.IsMatch(tin.Trim())
        End Function

        Public Async Function UpdateAsync(
            request As UpdateVatSettingsRequest,
            Optional ct As CancellationToken = Nothing) As Task(Of VatConfiguration)

            SessionWriteGuard.AssertCanWriteWithPermission(
                PermissionCodes.POS_VAT_CONFIG,
                UserRole.Manager,
                UserRole.SuperAdmin)

            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            If request.VatRate <= 0D OrElse request.VatRate >= 1D Then
                Throw New ArgumentException("VatRate must be strictly between 0 and 1 (e.g., 0.12).", NameOf(request))
            End If
            If request.NonVatPercentageTaxRate <= 0D OrElse request.NonVatPercentageTaxRate >= 1D Then
                Throw New ArgumentException("NonVatPercentageTaxRate must be strictly between 0 and 1 (e.g., 0.03).", NameOf(request))
            End If

            Dim bizName As String = If(request.BusinessName, String.Empty).Trim()
            If String.IsNullOrEmpty(bizName) OrElse bizName.Length > 255 Then
                Throw New ArgumentException("BusinessName must be between 1 and 255 characters.", NameOf(request))
            End If

            Dim bizAddr As String = If(request.BusinessAddress, String.Empty).Trim()
            If String.IsNullOrEmpty(bizAddr) OrElse bizAddr.Length > 512 Then
                Throw New ArgumentException("BusinessAddress must be between 1 and 512 characters.", NameOf(request))
            End If

            Dim trimmedTin As String = If(String.IsNullOrWhiteSpace(request.BusinessTIN), Nothing, request.BusinessTIN.Trim())
            If request.IsVatRegistered Then
                If String.IsNullOrEmpty(trimmedTin) OrElse Not TinRegex.IsMatch(trimmedTin) Then
                    Throw New ArgumentException("A valid BIR BusinessTIN (e.g., 123-456-789-000 or 123-456-789-00000) is required when VAT-registered.", NameOf(request))
                End If
            ElseIf trimmedTin IsNot Nothing AndAlso Not TinRegex.IsMatch(trimmedTin) Then
                Throw New ArgumentException("BusinessTIN must match BIR format (XXX-XXX-XXX, XXX-XXX-XXX-000, or XXX-XXX-XXX-00000) when provided.", NameOf(request))
            End If

            Dim normalizedRequest As New UpdateVatSettingsRequest() With {
                .ExpectedRowVersion = request.ExpectedRowVersion,
                .IsVatRegistered = request.IsVatRegistered,
                .BusinessTIN = trimmedTin,
                .VatRate = request.VatRate,
                .NonVatPercentageTaxRate = request.NonVatPercentageTaxRate,
                .BusinessName = bizName,
                .BusinessAddress = bizAddr
            }
            Dim currentUser As String = SessionContext.CurrentUsername

            Return Await _txRunner.RunInTransactionAsync(
                Async Function(tx As IPosTransaction, attemptCt As CancellationToken) As Task(Of VatConfiguration)
                    Dim utcNow As DateTime = PosDateNormalization.TruncateToMicroseconds(ManilaBusinessClock.UtcNow())

                    If Not Await _catalogStore.IsManilaPeriodOpenAsync(tx, utcNow, attemptCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Current accounting period is closed or missing. VAT settings cannot be updated.")
                    End If

                    Dim currentCfg As VatConfiguration = Await _receiptStore.GetVatConfigurationAsync(tx, RowLockMode.ForUpdate, attemptCt).ConfigureAwait(False)
                    If currentCfg.RowVersion <> normalizedRequest.ExpectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pos_VatConfiguration", "1")
                    End If

                    Dim affected As Integer = Await _receiptStore.UpdateVatConfigurationAsync(
                        tx, normalizedRequest.ExpectedRowVersion, normalizedRequest, utcNow, currentUser, utcNow, attemptCt).ConfigureAwait(False)
                    If affected <> 1 Then
                        Throw New ConcurrencyConflictException("Pos_VatConfiguration", "1")
                    End If

                    Await _catalogStore.InsertActivityLogAsync(
                        tx,
                        New ActivityLogEntry() With {
                            .SourceApp = "VISTA.PointOfSale",
                            .UserId = SessionContext.CurrentUserId,
                            .Username = currentUser,
                            .UserRole = CInt(SessionContext.CurrentRole),
                            .ActionType = ActivityActionTypes.VAT_CONFIG_UPDATED,
                            .EntityType = "Pos_VatConfiguration",
                            .EntityId = "1",
                            .Summary = $"Updated POS tax settings (VAT-Registered={normalizedRequest.IsVatRegistered}, VAT={normalizedRequest.VatRate:P2}, Non-VAT={normalizedRequest.NonVatPercentageTaxRate:P2}).",
                            .OccurredAtUtc = utcNow,
                            .IsSuccess = True
                        },
                        attemptCt).ConfigureAwait(False)

                    Return Await _receiptStore.GetVatConfigurationAsync(tx, RowLockMode.None, attemptCt).ConfigureAwait(False)
                End Function,
                ct).ConfigureAwait(False)
        End Function
    End Class
End Namespace
