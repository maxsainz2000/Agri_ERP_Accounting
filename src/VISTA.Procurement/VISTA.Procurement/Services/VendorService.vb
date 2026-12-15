Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Net.Mail
Imports System.Text.RegularExpressions
Imports System.Threading
Imports VISTA.Procurement.Domain
Imports VISTA.Procurement.Repositories
Imports VISTA.Shared.Data
Imports VISTA.Shared.Enums
Imports VISTA.Shared.Security

Namespace Services
    Public NotInheritable Class VendorService
        Private ReadOnly _txRunner As IPurchasingTransactionRunner
        Private ReadOnly _catalogStore As IVendorCatalogStore

        Public Sub New(txRunner As IPurchasingTransactionRunner, catalogStore As IVendorCatalogStore)
            If txRunner Is Nothing Then Throw New ArgumentNullException(NameOf(txRunner))
            If catalogStore Is Nothing Then Throw New ArgumentNullException(NameOf(catalogStore))
            _txRunner = txRunner
            _catalogStore = catalogStore
        End Sub

        Public Function GetAllAsync(
            Optional includeDeleted As Boolean = False,
            Optional searchTerm As String = Nothing,
            Optional ct As CancellationToken = Nothing) As Task(Of IReadOnlyList(Of Vendor))

            ProcurementAccessGuard.AssertCanView()
            Return _catalogStore.GetVendorsAsync(includeDeleted, searchTerm, ct)
        End Function

        Public Function GetByIdAsync(id As Integer, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)
            ProcurementAccessGuard.AssertCanView()
            Return _catalogStore.GetVendorByIdAsync(id, Nothing, RowLockMode.None, ct)
        End Function

        Public Function CreateAsync(request As SaveVendorRequest, Optional ct As CancellationToken = Nothing) As Task(Of Vendor)
            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)
            ValidateVendorRequest(request)

            Dim trimmedName As String = request.Name.Trim()
            Dim trimmedContact As String = request.ContactPerson.Trim()
            Dim trimmedPhone As String = request.Phone.Trim()
            Dim trimmedEmail As String = NormalizeOptional(request.Email)
            Dim trimmedAddress As String = request.Address.Trim()
            Dim trimmedTin As String = NormalizeOptional(request.TaxIdNumber)
            Dim trimmedNotes As String = NormalizeOptional(request.Notes)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of Vendor)
                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim entity As New Vendor() With {
                        .Name = trimmedName,
                        .ContactPerson = trimmedContact,
                        .Phone = trimmedPhone,
                        .Email = trimmedEmail,
                        .Address = trimmedAddress,
                        .DefaultLeadTimeDays = request.DefaultLeadTimeDays,
                        .TaxIdNumber = trimmedTin,
                        .PaymentTermsDays = request.PaymentTermsDays,
                        .Notes = trimmedNotes,
                        .IsDeleted = False,
                        .CreatedBy = user,
                        .CreatedAt = utcNow,
                        .RowVersion = 1UL
                    }

                    entity.Id = Await _catalogStore.InsertVendorAsync(tx, entity, txCt).ConfigureAwait(False)
                    Return entity
                End Function,
                ct)
        End Function

        Public Function UpdateAsync(
            id As Integer,
            request As SaveVendorRequest,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Vendor)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)
            ValidateVendorRequest(request)

            Dim trimmedName As String = request.Name.Trim()
            Dim trimmedContact As String = request.ContactPerson.Trim()
            Dim trimmedPhone As String = request.Phone.Trim()
            Dim trimmedEmail As String = NormalizeOptional(request.Email)
            Dim trimmedAddress As String = request.Address.Trim()
            Dim trimmedTin As String = NormalizeOptional(request.TaxIdNumber)
            Dim trimmedNotes As String = NormalizeOptional(request.Notes)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of Vendor)
                    Dim existing As Vendor = Await _catalogStore.GetVendorByIdAsync(id, tx, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Vendor {id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_Vendors", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException("Archived vendors must be restored before editing.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    existing.Name = trimmedName
                    existing.ContactPerson = trimmedContact
                    existing.Phone = trimmedPhone
                    existing.Email = trimmedEmail
                    existing.Address = trimmedAddress
                    existing.DefaultLeadTimeDays = request.DefaultLeadTimeDays
                    existing.TaxIdNumber = trimmedTin
                    existing.PaymentTermsDays = request.PaymentTermsDays
                    existing.Notes = trimmedNotes
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow

                    Dim rows As Integer = Await _catalogStore.UpdateVendorAsync(tx, existing, expectedRowVersion, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_Vendors", id.ToString())
                    End If

                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function

        Public Function DeleteAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task
                    Dim existing As Vendor = Await _catalogStore.GetVendorByIdAsync(id, tx, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Vendor {id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_Vendors", id.ToString())
                    End If
                    If existing.IsDeleted Then
                        Throw New InvalidOperationException("Vendor is already archived.")
                    End If
                    If Await _catalogStore.HasOpenPurchaseOrdersAsync(tx, id, txCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Cannot archive vendor while non-deleted open purchase orders exist.")
                    End If
                    If Await _catalogStore.HasUnpaidPayablesAsync(tx, id, txCt).ConfigureAwait(False) Then
                        Throw New InvalidOperationException("Cannot archive vendor while unpaid accounts payable entries exist.")
                    End If

                    Dim rows As Integer = Await _catalogStore.SoftDeleteVendorAsync(
                        tx,
                        id,
                        expectedRowVersion,
                        SessionContext.CurrentUsername,
                        ManilaBusinessClock.UtcNow(),
                        txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_Vendors", id.ToString())
                    End If
                End Function,
                ct)
        End Function

        Public Function RestoreVendorAsync(
            id As Integer,
            expectedRowVersion As ULong,
            Optional ct As CancellationToken = Nothing) As Task(Of Vendor)

            SessionWriteGuard.AssertCanWriteWithPermission(PermissionCodes.PUR_VENDOR_MANAGE, UserRole.Manager, UserRole.SuperAdmin)

            Return _txRunner.RunInTransactionAsync(
                Async Function(tx As IPurchasingTransaction, txCt As CancellationToken) As Task(Of Vendor)
                    Dim existing As Vendor = Await _catalogStore.GetVendorByIdAsync(id, tx, RowLockMode.ForUpdate, txCt).ConfigureAwait(False)
                    If existing Is Nothing Then
                        Throw New InvalidOperationException($"Vendor {id} was not found.")
                    End If
                    If existing.RowVersion <> expectedRowVersion Then
                        Throw New ConcurrencyConflictException("Pur_Vendors", id.ToString())
                    End If
                    If Not existing.IsDeleted Then
                        Throw New InvalidOperationException("Vendor is already active.")
                    End If

                    Dim utcNow As DateTime = ManilaBusinessClock.UtcNow()
                    Dim user As String = SessionContext.CurrentUsername
                    Dim rows As Integer = Await _catalogStore.RestoreVendorAsync(tx, id, expectedRowVersion, user, utcNow, txCt).ConfigureAwait(False)
                    If rows <> 1 Then
                        Throw New ConcurrencyConflictException("Pur_Vendors", id.ToString())
                    End If

                    existing.IsDeleted = False
                    existing.DeletedBy = Nothing
                    existing.DeletedAt = Nothing
                    existing.ModifiedBy = user
                    existing.ModifiedAt = utcNow
                    existing.RowVersion = expectedRowVersion + 1UL
                    Return existing
                End Function,
                ct)
        End Function

        Private Shared Sub ValidateVendorRequest(request As SaveVendorRequest)
            If request Is Nothing Then Throw New ArgumentNullException(NameOf(request))

            Dim name As String = If(request.Name, String.Empty).Trim()
            If name.Length = 0 OrElse name.Length > 255 Then
                Throw New ArgumentException("Vendor name must be between 1 and 255 characters.")
            End If

            Dim contact As String = If(request.ContactPerson, String.Empty).Trim()
            If contact.Length = 0 OrElse contact.Length > 255 Then
                Throw New ArgumentException("Contact person must be between 1 and 255 characters.")
            End If

            Dim phone As String = If(request.Phone, String.Empty).Trim()
            If phone.Length = 0 OrElse phone.Length > 64 Then
                Throw New ArgumentException("Phone number must be between 1 and 64 characters.")
            End If

            Dim email As String = NormalizeOptional(request.Email)
            If email IsNot Nothing Then
                If email.Length > 255 Then
                    Throw New ArgumentException("Email address cannot exceed 255 characters.")
                End If
                Try
                    Dim addr As New MailAddress(email)
                    If Not String.Equals(addr.Address, email, StringComparison.OrdinalIgnoreCase) OrElse Not addr.Host.Contains("."c) Then
                        Throw New ArgumentException("Email address format is invalid.")
                    End If
                Catch ex As FormatException
                    Throw New ArgumentException("Email address format is invalid.", ex)
                End Try
            End If

            Dim address As String = If(request.Address, String.Empty).Trim()
            If address.Length = 0 OrElse address.Length > 512 Then
                Throw New ArgumentException("Address must be between 1 and 512 characters.")
            End If

            If request.DefaultLeadTimeDays < 0 OrElse request.DefaultLeadTimeDays > 365 Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Default lead time must be between 0 and 365 days.")
            End If

            If request.PaymentTermsDays < 0 OrElse request.PaymentTermsDays > 365 Then
                Throw New ArgumentOutOfRangeException(NameOf(request), "Payment terms must be between 0 and 365 days.")
            End If

            Dim tin As String = NormalizeOptional(request.TaxIdNumber)
            If tin IsNot Nothing Then
                If tin.Length > 32 OrElse Not Regex.IsMatch(tin, "^\d{3}-\d{3}-\d{3}(-\d{3}|-\d{5})?$") Then
                    Throw New ArgumentException("Tax ID Number (TIN) must match ###-###-### or ###-###-###-### format.")
                End If
            End If
        End Sub

        Private Shared Function NormalizeOptional(value As String) As String
            If String.IsNullOrWhiteSpace(value) Then
                Return Nothing
            End If

            Return value.Trim()
        End Function
    End Class
End Namespace
