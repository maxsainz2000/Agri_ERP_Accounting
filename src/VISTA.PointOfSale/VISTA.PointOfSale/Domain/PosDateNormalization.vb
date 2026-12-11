Option Strict On
Option Explicit On
Option Compare Binary

Imports System.Globalization
Imports VISTA.Shared.Data

Namespace Domain
    ''' <summary>
    ''' UTC microsecond normalization and Asia/Manila (UTC+8) calendar boundary helpers for POS.
    ''' </summary>
    Public NotInheritable Class PosDateNormalization
        Private Sub New()
        End Sub

        Public Shared Function EnsureUtc(value As DateTime, Optional paramName As String = Nothing) As DateTime
            If value.Kind <> DateTimeKind.Utc Then
                Throw New ArgumentException("Timestamp must have DateTimeKind.Utc.", If(String.IsNullOrWhiteSpace(paramName), NameOf(value), paramName))
            End If

            Return value
        End Function

        Public Shared Function SpecifyUtc(value As DateTime) As DateTime
            If value.Kind = DateTimeKind.Local Then
                Return value.ToUniversalTime()
            End If

            Return DateTime.SpecifyKind(value, DateTimeKind.Utc)
        End Function

        Public Shared Function TruncateToMicroseconds(utc As DateTime) As DateTime
            Dim normalized As DateTime = EnsureUtc(utc, NameOf(utc))
            Return New DateTime(normalized.Ticks - (normalized.Ticks Mod 10L), DateTimeKind.Utc)
        End Function

        Public Shared Function FormatCanonicalIsoUtc(utc As DateTime) As String
            Return TruncateToMicroseconds(utc).ToString("yyyy-MM-ddTHH:mm:ss.ffffffZ", CultureInfo.InvariantCulture)
        End Function

        Public Shared Function ToManilaDateTime(utc As DateTime) As DateTime
            Return ManilaBusinessClock.ToManila(EnsureUtc(utc, NameOf(utc)))
        End Function

        Public Shared Function GetManilaDayRangeUtc(manilaDate As Date) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            Return ManilaBusinessClock.GetDayBoundsUtc(manilaDate)
        End Function

        Public Shared Function GetManilaWeekRangeUtc(manilaDateInWeek As Date) As (StartUtc As DateTime, EndUtcExclusive As DateTime, WeekStartManila As Date, WeekEndManila As Date)
            Dim daysFromMonday As Integer = (CInt(manilaDateInWeek.DayOfWeek) + 6) Mod 7
            Dim weekStart As Date = manilaDateInWeek.Date.AddDays(-daysFromMonday)
            Dim weekEnd As Date = weekStart.AddDays(6)
            Dim startUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(weekStart).StartUtc
            Dim endUtcExclusive As DateTime = ManilaBusinessClock.GetDayBoundsUtc(weekEnd).EndUtcExclusive
            Return (startUtc, endUtcExclusive, weekStart, weekEnd)
        End Function

        Public Shared Function GetManilaMonthRangeUtc(year As Integer, month As Integer) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            Return ManilaBusinessClock.GetMonthBoundsUtc(year, month)
        End Function

        Public Shared Function GetManila30DaysAgoStartUtc(Optional manilaToday As Date? = Nothing) As DateTime
            Dim anchor As Date = If(manilaToday.HasValue, manilaToday.Value.Date, ManilaBusinessClock.TodayManila())
            Return ManilaBusinessClock.GetDayBoundsUtc(anchor.AddDays(-30)).StartUtc
        End Function
    End Class
End Namespace
