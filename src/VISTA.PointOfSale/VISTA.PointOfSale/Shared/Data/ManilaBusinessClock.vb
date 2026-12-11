Option Strict On
Option Explicit On
Option Compare Binary

Namespace Global.VISTA.Shared.Data
    ''' <summary>
    ''' Deterministic Asia/Manila (UTC+8) business clock and UTC half-open range calculator.
    ''' </summary>
    Public NotInheritable Class ManilaBusinessClock
        Private Shared ReadOnly ManilaTimeZone As TimeZoneInfo = ResolveManilaTimeZone()
        Private Shared ReadOnly SyncRoot As New Object()
        Private Shared _utcNowProvider As Func(Of DateTime) = Function() DateTime.UtcNow

        Private Sub New()
        End Sub

        Public Shared ReadOnly Property TimeZone As TimeZoneInfo
            Get
                Return ManilaTimeZone
            End Get
        End Property

        Private Shared Function ResolveManilaTimeZone() As TimeZoneInfo
            For Each tzId As String In {"Asia/Manila", "Singapore Standard Time"}
                Try
                    Return TimeZoneInfo.FindSystemTimeZoneById(tzId)
                Catch ex As TimeZoneNotFoundException
                Catch ex As InvalidTimeZoneException
                End Try
            Next

            Return TimeZoneInfo.CreateCustomTimeZone("Asia/Manila", TimeSpan.FromHours(8), "Asia/Manila", "PST")
        End Function

        Public Shared Sub SetUtcNowProvider(provider As Func(Of DateTime))
            If provider Is Nothing Then
                Throw New ArgumentNullException(NameOf(provider))
            End If

            SyncLock SyncRoot
                _utcNowProvider = provider
            End SyncLock
        End Sub

        Public Shared Sub ResetClock()
            SyncLock SyncRoot
                _utcNowProvider = Function() DateTime.UtcNow
            End SyncLock
        End Sub

        Public Shared Function UtcNow() As DateTime
            Dim provider As Func(Of DateTime)
            SyncLock SyncRoot
                provider = _utcNowProvider
            End SyncLock

            Dim current As DateTime = provider.Invoke()
            If current.Kind = DateTimeKind.Local Then
                Return current.ToUniversalTime()
            End If

            Return DateTime.SpecifyKind(current, DateTimeKind.Utc)
        End Function

        Public Shared Function ToManila(utcDateTime As DateTime) As DateTime
            Dim normalizedUtc As DateTime = If(utcDateTime.Kind = DateTimeKind.Local,
                                               utcDateTime.ToUniversalTime(),
                                               DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc))
            Return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(normalizedUtc, ManilaTimeZone), DateTimeKind.Unspecified)
        End Function

        Public Shared Function TodayManila() As Date
            Return ToManila(UtcNow()).Date
        End Function

        Public Shared Function GetDayBoundsUtc(manilaDate As Date) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            Dim manilaStart As New DateTime(manilaDate.Year, manilaDate.Month, manilaDate.Day, 0, 0, 0, DateTimeKind.Unspecified)
            Dim startUtc As DateTime = TimeZoneInfo.ConvertTimeToUtc(manilaStart, ManilaTimeZone)
            Dim endUtc As DateTime = TimeZoneInfo.ConvertTimeToUtc(manilaStart.AddDays(1), ManilaTimeZone)
            Return (startUtc, endUtc)
        End Function

        Public Shared Function GetMonthBoundsUtc(year As Integer, month As Integer) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            If year < 1 OrElse year > 9999 Then
                Throw New ArgumentOutOfRangeException(NameOf(year), "Year must be between 1 and 9999.")
            End If
            If month < 1 OrElse month > 12 Then
                Throw New ArgumentOutOfRangeException(NameOf(month), "Month must be between 1 and 12.")
            End If

            Dim manilaStart As New DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Unspecified)
            Dim manilaEnd As DateTime = manilaStart.AddMonths(1)
            Dim startUtc As DateTime = TimeZoneInfo.ConvertTimeToUtc(manilaStart, ManilaTimeZone)
            Dim endUtc As DateTime = TimeZoneInfo.ConvertTimeToUtc(manilaEnd, ManilaTimeZone)
            Return (startUtc, endUtc)
        End Function

        Public Shared Function GetQuarterBoundsUtc(year As Integer, quarter As Integer) As (StartUtc As DateTime, EndUtcExclusive As DateTime)
            If year < 1 OrElse year > 9999 Then
                Throw New ArgumentOutOfRangeException(NameOf(year), "Year must be between 1 and 9999.")
            End If
            If quarter < 1 OrElse quarter > 4 Then
                Throw New ArgumentOutOfRangeException(NameOf(quarter), "Quarter must be between 1 and 4.")
            End If

            Dim startMonth As Integer = ((quarter - 1) * 3) + 1
            Dim manilaStart As New DateTime(year, startMonth, 1, 0, 0, 0, DateTimeKind.Unspecified)
            Dim manilaEnd As DateTime = manilaStart.AddMonths(3)
            Dim startUtc As DateTime = TimeZoneInfo.ConvertTimeToUtc(manilaStart, ManilaTimeZone)
            Dim endUtc As DateTime = TimeZoneInfo.ConvertTimeToUtc(manilaEnd, ManilaTimeZone)
            Return (startUtc, endUtc)
        End Function

        Public Shared Function GetFiscalYearManila(Optional utcInstant As DateTime? = Nothing) As Integer
            Dim instant As DateTime = If(utcInstant.HasValue, utcInstant.Value, UtcNow())
            Return ToManila(instant).Year
        End Function
    End Class
End Namespace
