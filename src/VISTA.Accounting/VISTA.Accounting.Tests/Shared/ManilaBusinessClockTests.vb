Option Strict On
Option Explicit On
Option Compare Binary

Imports VISTA.Shared.Data
Imports VISTA.Shared.Exporting
Imports VISTA.Shared.Security
Imports Xunit

Namespace SharedTests
    <Collection("SessionContext")>
    Public Class ManilaBusinessClockTests
        Implements IDisposable

        Public Sub New()
            ManilaBusinessClock.ResetClock()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            ManilaBusinessClock.ResetClock()
        End Sub

        <Fact>
        Public Sub GetDayBoundsUtc_MidnightManilaMapsToPreviousDay1600Utc()
            Dim bounds = ManilaBusinessClock.GetDayBoundsUtc(New Date(2026, 11, 27))
            Assert.Equal(New DateTime(2026, 11, 26, 16, 0, 0, DateTimeKind.Utc), bounds.StartUtc)
            Assert.Equal(New DateTime(2026, 11, 27, 16, 0, 0, DateTimeKind.Utc), bounds.EndUtcExclusive)
        End Sub

        <Fact>
        Public Sub GetMonthAndQuarterBoundsUtc_ComputeHalfOpenUtcRanges()
            Dim monthBounds = ManilaBusinessClock.GetMonthBoundsUtc(2026, 11)
            Assert.Equal(New DateTime(2026, 10, 31, 16, 0, 0, DateTimeKind.Utc), monthBounds.StartUtc)
            Assert.Equal(New DateTime(2026, 11, 30, 16, 0, 0, DateTimeKind.Utc), monthBounds.EndUtcExclusive)

            Dim q4Bounds = ManilaBusinessClock.GetQuarterBoundsUtc(2026, 4)
            Assert.Equal(New DateTime(2026, 9, 30, 16, 0, 0, DateTimeKind.Utc), q4Bounds.StartUtc)
            Assert.Equal(New DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc), q4Bounds.EndUtcExclusive)
        End Sub

        <Fact>
        Public Sub ClockOverride_DeterminesTodayManilaAndFiscalYear()
            ' 2026-12-31 16:00:00 UTC == 2027-01-01 00:00:00 Manila
            ManilaBusinessClock.SetUtcNowProvider(Function() New DateTime(2026, 12, 31, 16, 0, 0, DateTimeKind.Utc))

            Assert.Equal(New Date(2027, 1, 1), ManilaBusinessClock.TodayManila())
            Assert.Equal(2027, ManilaBusinessClock.GetFiscalYearManila())
        End Sub

        <Fact>
        Public Sub OutOfRangeMonthOrQuarter_ThrowsArgumentOutOfRangeException()
            Assert.Throws(Of ArgumentOutOfRangeException)(Sub() ManilaBusinessClock.GetMonthBoundsUtc(2026, 13))
            Assert.Throws(Of ArgumentOutOfRangeException)(Sub() ManilaBusinessClock.GetQuarterBoundsUtc(2026, 5))
        End Sub

        <Fact>
        Public Sub TimeZone_ResolvesFixedUtcPlus8WithoutDst()
            Assert.NotNull(ManilaBusinessClock.TimeZone)
            Assert.Equal(TimeSpan.FromHours(8), ManilaBusinessClock.TimeZone.BaseUtcOffset)
            Assert.False(ManilaBusinessClock.TimeZone.SupportsDaylightSavingTime)
        End Sub

        <Fact>
        Public Sub DefaultTimestampInitializers_HonorManilaBusinessClockOverride()
            Dim fixedUtc As New DateTime(2026, 12, 15, 6, 30, 0, DateTimeKind.Utc)
            ManilaBusinessClock.SetUtcNowProvider(Function() fixedUtc)
            Try
                Dim spec As New ReportDocumentSpec()
                Dim entry As New ActivityLogEntry()
                Assert.Equal(fixedUtc, spec.GeneratedAtUtc)
                Assert.Equal(fixedUtc, entry.OccurredAtUtc)
            Finally
                ManilaBusinessClock.ResetClock()
            End Try
        End Sub
    End Class
End Namespace
