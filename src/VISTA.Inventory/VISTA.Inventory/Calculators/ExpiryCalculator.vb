Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Inventory.Domain

Namespace Calculators
    Public NotInheritable Class ExpiryCalculator
        Private Sub New()
        End Sub

        Public Shared Function ClassifyBatch(
            expiryDateUtc As DateTime?,
            manilaTodayStartUtc As DateTime,
            expiryAlertDays As Integer) As ExpiryBucket

            InventoryDateNormalization.EnsureUtc(manilaTodayStartUtc, NameOf(manilaTodayStartUtc))
            If expiryAlertDays < 1 Then
                Throw New ArgumentException("Expiry alert days must be at least 1.", NameOf(expiryAlertDays))
            End If

            If Not expiryDateUtc.HasValue Then
                Return ExpiryBucket.Ok
            End If

            Dim expUtc As DateTime = InventoryDateNormalization.EnsureUtc(expiryDateUtc.Value, NameOf(expiryDateUtc))
            If expUtc < manilaTodayStartUtc Then
                Return ExpiryBucket.Expired
            End If

            Dim nearCutoff As DateTime = manilaTodayStartUtc.AddDays(expiryAlertDays)
            If expUtc <= nearCutoff Then
                Return ExpiryBucket.NearExpiry
            End If

            Return ExpiryBucket.Ok
        End Function
    End Class
End Namespace
