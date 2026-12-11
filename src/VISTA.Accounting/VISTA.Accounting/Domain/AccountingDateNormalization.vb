Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Data

Namespace Domain
    ''' <summary>
    ''' Local Asia/Manila (UTC+8) calendar boundary and UTC normalization helpers wrapping ManilaBusinessClock.
    ''' </summary>
    Public NotInheritable Class AccountingDateNormalization
        Private Sub New()
        End Sub

        Public Shared Function EnsureUtc(timestamp As DateTime) As DateTime
            If timestamp.Kind <> DateTimeKind.Utc Then
                Throw New ArgumentException("Timestamp must have DateTimeKind.Utc.", NameOf(timestamp))
            End If

            Return timestamp
        End Function

        Public Shared Function SpecifyUtc(timestamp As DateTime) As DateTime
            If timestamp.Kind = DateTimeKind.Local Then
                Return timestamp.ToUniversalTime()
            End If

            Return DateTime.SpecifyKind(timestamp, DateTimeKind.Utc)
        End Function

        Public Shared Function ToManilaDateTime(utcTimestamp As DateTime) As DateTime
            Return ManilaBusinessClock.ToManila(EnsureUtc(utcTimestamp))
        End Function

        Public Shared Function ToManilaDate(utcTimestamp As DateTime) As Date
            Return ToManilaDateTime(utcTimestamp).Date
        End Function

        Public Shared Function GetManilaWeekBoundsUtc(manilaDate As Date) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            ValidateYear(manilaDate.Year, NameOf(manilaDate))
            Dim dayIndex As Integer = (CInt(manilaDate.DayOfWeek) + 6) Mod 7 ' Monday = 0 .. Sunday = 6
            Dim monday As Date = manilaDate.Date.AddDays(-dayIndex)
            Dim nextMonday As Date = monday.AddDays(7)
            Dim startUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(monday).StartUtc
            Dim endUtc As DateTime = ManilaBusinessClock.GetDayBoundsUtc(nextMonday).StartUtc
            Return (startUtc, endUtc)
        End Function

        Public Shared Function GetManilaMonthBoundsUtc(year As Integer, month As Integer) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            ValidateYear(year, NameOf(year))
            If month < 1 OrElse month > 12 Then
                Throw New ArgumentOutOfRangeException(NameOf(month), "Month must be between 1 and 12.")
            End If

            Return ManilaBusinessClock.GetMonthBoundsUtc(year, month)
        End Function

        Public Shared Function GetManilaQuarterBoundsUtc(year As Integer, quarter As Integer) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            ValidateYear(year, NameOf(year))
            If quarter < 1 OrElse quarter > 4 Then
                Throw New ArgumentOutOfRangeException(NameOf(quarter), "Quarter must be between 1 and 4.")
            End If

            Return ManilaBusinessClock.GetQuarterBoundsUtc(year, quarter)
        End Function

        Public Shared Function GetManilaYearBoundsUtc(year As Integer) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            ValidateYear(year, NameOf(year))
            Dim startUtc As DateTime = ManilaBusinessClock.GetMonthBoundsUtc(year, 1).StartUtc
            Dim endUtc As DateTime = ManilaBusinessClock.GetMonthBoundsUtc(year + 1, 1).StartUtc
            Return (startUtc, endUtc)
        End Function

        Public Shared Function GetManila30DaysAgoStartUtc(Optional referenceUtc As DateTime? = Nothing) As DateTime
            Dim refUtc As DateTime = If(referenceUtc.HasValue, EnsureUtc(referenceUtc.Value), ManilaBusinessClock.UtcNow())
            Dim todayManila As Date = ToManilaDate(refUtc)
            Return ManilaBusinessClock.GetDayBoundsUtc(todayManila.AddDays(-30)).StartUtc
        End Function

        Public Shared Function GetManilaMonthNumberInQuarter(utcTimestamp As DateTime) As Integer
            Dim manila As DateTime = ToManilaDateTime(utcTimestamp)
            Return ((manila.Month - 1) Mod 3) + 1
        End Function

        Private Shared Sub ValidateYear(year As Integer, paramName As String)
            If year < 2000 OrElse year > 2100 Then
                Throw New ArgumentOutOfRangeException(paramName, "Year must be between 2000 and 2100.")
            End If
        End Sub
    End Class
End Namespace
