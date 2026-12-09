using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Domain.Tests.Calendar;

/// <summary>US-11 AC 3: dieu kien su kien [s, e) thuoc khoang xem [a, b).</summary>
public class CalendarEventOverlapTests
{
    private static readonly DateTime RangeStart = Utc(2026, 12, 7, 0, 0);
    private static readonly DateTime RangeEnd = Utc(2026, 12, 14, 0, 0);

    private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

    private static CalendarEvent Event(DateTime startUtc, DateTime endUtc) => new("Toan", startUtc, endUtc);

    [Fact]
    public void OverlapsRange_CompletelyBeforeRange_ReturnsFalse()
    {
        var ev = Event(Utc(2026, 12, 5, 8, 0), Utc(2026, 12, 5, 9, 0));

        Assert.False(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_CompletelyAfterRange_ReturnsFalse()
    {
        var ev = Event(Utc(2026, 12, 15, 8, 0), Utc(2026, 12, 15, 9, 0));

        Assert.False(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_EndsExactlyAtRangeStart_ReturnsFalse()
    {
        var ev = Event(Utc(2026, 12, 6, 22, 0), RangeStart);

        Assert.False(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_StartsExactlyAtRangeEnd_ReturnsFalse()
    {
        var ev = Event(RangeEnd, Utc(2026, 12, 14, 1, 0));

        Assert.False(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_CompletelyInsideRange_ReturnsTrue()
    {
        var ev = Event(Utc(2026, 12, 8, 8, 0), Utc(2026, 12, 8, 9, 30));

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_SpansEntireRange_ReturnsTrue()
    {
        var ev = Event(Utc(2026, 12, 1, 0, 0), Utc(2026, 12, 31, 0, 0));

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_MatchesRangeExactly_ReturnsTrue()
    {
        var ev = Event(RangeStart, RangeEnd);

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_CrossesRangeStartBoundary_ReturnsTrue()
    {
        var ev = Event(Utc(2026, 12, 6, 23, 0), Utc(2026, 12, 7, 1, 0));

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_CrossesRangeEndBoundary_ReturnsTrue()
    {
        var ev = Event(Utc(2026, 12, 13, 23, 0), Utc(2026, 12, 14, 1, 0));

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_ZeroDurationAtRangeStart_ReturnsTrue()
    {
        var ev = Event(RangeStart, RangeStart);

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_ZeroDurationInsideRange_ReturnsTrue()
    {
        var point = Utc(2026, 12, 10, 12, 0);
        var ev = Event(point, point);

        Assert.True(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_ZeroDurationAtRangeEnd_ReturnsFalse()
    {
        var ev = Event(RangeEnd, RangeEnd);

        Assert.False(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Fact]
    public void OverlapsRange_ZeroDurationBeforeRangeStart_ReturnsFalse()
    {
        var point = RangeStart.AddMinutes(-1);
        var ev = Event(point, point);

        Assert.False(ev.OverlapsRange(RangeStart, RangeEnd));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void OverlapsRange_NonUtcRangeStart_Throws(DateTimeKind kind)
    {
        var ev = Event(Utc(2026, 12, 8, 8, 0), Utc(2026, 12, 8, 9, 0));
        var nonUtc = new DateTime(2026, 12, 7, 0, 0, 0, kind);

        Assert.Throws<ArgumentException>(() => ev.OverlapsRange(nonUtc, RangeEnd));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void OverlapsRange_NonUtcRangeEnd_Throws(DateTimeKind kind)
    {
        var ev = Event(Utc(2026, 12, 8, 8, 0), Utc(2026, 12, 8, 9, 0));
        var nonUtc = new DateTime(2026, 12, 14, 0, 0, 0, kind);

        Assert.Throws<ArgumentException>(() => ev.OverlapsRange(RangeStart, nonUtc));
    }

    [Fact]
    public void OverlapsRange_RangeStartEqualsOrAfterRangeEnd_Throws()
    {
        var ev = Event(Utc(2026, 12, 8, 8, 0), Utc(2026, 12, 8, 9, 0));

        Assert.Throws<ArgumentException>(() => ev.OverlapsRange(RangeStart, RangeStart));
        Assert.Throws<ArgumentException>(() => ev.OverlapsRange(RangeEnd, RangeStart));
    }
}
