Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports VISTA.Shared.Data

Namespace Domain
    ''' <summary>
    ''' Normalizes calendar dates between UI DateTimePickers, UTC database columns, and Asia/Manila (UTC+8) boundaries.
    ''' </summary>
    Public NotInheritable Class ProcurementDateNormalization
        Private Sub New()
        End Sub

        Public Shared Function NormalizeCalendarDateToManilaMidnightUtc(inputDate As DateTime) As DateTime
            Dim manilaDate As Date
            If inputDate.Kind = DateTimeKind.Utc Then
                manilaDate = ManilaBusinessClock.ToManila(inputDate).Date
            Else
                manilaDate = inputDate.Date
            End If

            Return ManilaBusinessClock.GetDayBoundsUtc(manilaDate).StartUtc
        End Function

        Public Shared Function NormalizeNullableCalendarDateToManilaMidnightUtc(inputDate As DateTime?) As DateTime?
            If Not inputDate.HasValue Then
                Return Nothing
            End If

            Return NormalizeCalendarDateToManilaMidnightUtc(inputDate.Value)
        End Function

        Public Shared Function ToManilaDate(utcTimestamp As DateTime) As Date
            Return ManilaBusinessClock.ToManila(utcTimestamp).Date
        End Function

        Public Shared Function FormatManilaDate(utcTimestamp As DateTime) As String
            Return ToManilaDate(utcTimestamp).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        End Function

        Public Shared Function FormatNullableManilaDate(utcTimestamp As DateTime?) As String
            If Not utcTimestamp.HasValue Then
                Return String.Empty
            End If

            Return FormatManilaDate(utcTimestamp.Value)
        End Function
    End Class
End Namespace
