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

    [Fact]
    public void Ac6_OverlapsWith_PartialOverlap_ReturnsTrueForBothEvents()
    {
        var a = CalendarEvent.Create("Toan", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));
        var b = CalendarEvent.Create("Ly", Utc(2026, 12, 7, 8, 30), Utc(2026, 12, 7, 10, 0));

        Assert.True(a.OverlapsWith(b));
        Assert.True(b.OverlapsWith(a));
    }

    [Fact]
    public void Ac6_OverlapsWith_NestedEvent_ReturnsTrueForOuterAndInner()
    {
        var outer = CalendarEvent.Create("On tong hop", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 10, 0));
        var inner = CalendarEvent.Create("Nghi ngan", Utc(2026, 12, 7, 8, 30), Utc(2026, 12, 7, 9, 30));

        Assert.True(outer.OverlapsWith(inner));
        Assert.True(inner.OverlapsWith(outer));
    }

    [Fact]
    public void Ac6_OverlapsWith_SameStartOrSameEnd_ReturnsTrue()
    {
        var baseEv = CalendarEvent.Create("A", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 10, 0));
        var sameStart = CalendarEvent.Create("B", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));
        var sameEnd = CalendarEvent.Create("C", Utc(2026, 12, 7, 9, 0), Utc(2026, 12, 7, 10, 0));

        Assert.True(baseEv.OverlapsWith(sameStart));
        Assert.True(baseEv.OverlapsWith(sameEnd));
    }

    [Fact]
    public void Ac6_OverlapsWith_TouchingEdges_ReturnsFalse()
    {
        var first = CalendarEvent.Create("Toan", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));
        var second = CalendarEvent.Create("Hoa", Utc(2026, 12, 7, 9, 0), Utc(2026, 12, 7, 10, 0));

        Assert.False(first.OverlapsWith(second));
        Assert.False(second.OverlapsWith(first));
    }

    [Fact]
    public void Ac6_OverlapsWith_AllDayEvents_NeverOverlapWithTimedOrOtherAllDay()
    {
        var allDay1 = CalendarEvent.Create("Thi hoc ky", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true);
        var allDay2 = CalendarEvent.Create("Nop do an", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 9, 0, 0), allDay: true);
        var timed = CalendarEvent.Create("On Toan", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0), allDay: false);

        Assert.False(allDay1.OverlapsWith(allDay2));
        Assert.False(allDay1.OverlapsWith(timed));
        Assert.False(timed.OverlapsWith(allDay1));
    }

    [Fact]
    public void OverlapsWith_SameEventInstance_ReturnsFalse()
    {
        var ev = CalendarEvent.Create("Toan", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));

        Assert.False(ev.OverlapsWith(ev));
    }

    [Fact]
    public void Ac6_FindOverlappingIds_NestedAndChainedThreeEvents_ExcludesTouchingAndAllDay()
    {
        var outer = CalendarEvent.Create("Outer", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 10, 0));
        var inner1 = CalendarEvent.Create("Inner 1", Utc(2026, 12, 7, 8, 15), Utc(2026, 12, 7, 8, 45));
        var inner2 = CalendarEvent.Create("Inner 2", Utc(2026, 12, 7, 9, 0), Utc(2026, 12, 7, 9, 30));
        var touching = CalendarEvent.Create("Touching", Utc(2026, 12, 7, 10, 0), Utc(2026, 12, 7, 11, 0));
        var allDay = CalendarEvent.Create("All day", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true);
        var isolated = CalendarEvent.Create("Isolated", Utc(2026, 12, 7, 14, 0), Utc(2026, 12, 7, 15, 0));

        var ids = CalendarEvent.FindOverlappingIds([isolated, allDay, touching, inner2, outer, inner1]);

        Assert.Equal(3, ids.Count);
        Assert.Contains(outer.Id, ids);
        Assert.Contains(inner1.Id, ids);
        Assert.Contains(inner2.Id, ids);
        Assert.DoesNotContain(touching.Id, ids);
        Assert.DoesNotContain(allDay.Id, ids);
        Assert.DoesNotContain(isolated.Id, ids);
    }

    [Fact]
    public void Ac6_FindOverlappingIds_ThreeChainedPartialOverlaps_MarksAllThree()
    {
        var first = CalendarEvent.Create("A", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));
        var second = CalendarEvent.Create("B", Utc(2026, 12, 7, 8, 30), Utc(2026, 12, 7, 9, 30));
        var third = CalendarEvent.Create("C", Utc(2026, 12, 7, 9, 15), Utc(2026, 12, 7, 10, 0));

        var ids = CalendarEvent.FindOverlappingIds([third, first, second]);

        Assert.Equal(new HashSet<Guid> { first.Id, second.Id, third.Id }, ids);
    }
}
