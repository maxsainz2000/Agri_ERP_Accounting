Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Data

Namespace Domain
    ''' <summary>
    ''' Local Asia/Manila (UTC+8) date normalization helpers wrapping frozen ManilaBusinessClock.
    ''' </summary>
    Public NotInheritable Class InventoryDateNormalization
        Private Sub New()
        End Sub

        Public Shared Function EnsureUtc(value As DateTime, paramName As String) As DateTime
            If value.Kind <> DateTimeKind.Utc Then
                Throw New ArgumentException("Timestamp must have DateTimeKind.Utc.", paramName)
            End If
            Return value
        End Function

        Public Shared Function ManilaToday() As DateTime
            Return DateTime.SpecifyKind(ManilaBusinessClock.TodayManila(), DateTimeKind.Unspecified)
        End Function

        Public Shared Function ToManilaDate(utcTimestamp As DateTime) As DateTime
            EnsureUtc(utcTimestamp, NameOf(utcTimestamp))
            Return DateTime.SpecifyKind(ManilaBusinessClock.ToManila(utcTimestamp).Date, DateTimeKind.Unspecified)
        End Function

        Public Shared Function GetManilaTodayStartUtc() As DateTime
            Return ManilaBusinessClock.GetDayBoundsUtc(ManilaToday()).StartUtc
        End Function

        Public Shared Function GetManilaNextDayStartUtc() As DateTime
            Return GetManilaTodayStartUtc().AddDays(1)
        End Function

        Public Shared Function GetManilaMonthStartUtc() As DateTime
            Dim today As DateTime = ManilaToday()
            Return ManilaBusinessClock.GetDayBoundsUtc(New Date(today.Year, today.Month, 1)).StartUtc
        End Function

        Public Shared Function NormalizeManilaCalendarDateToUtcStart(pickerDate As DateTime) As DateTime
            Return ManilaBusinessClock.GetDayBoundsUtc(pickerDate.Date).StartUtc
        End Function
    End Class
End Namespace
