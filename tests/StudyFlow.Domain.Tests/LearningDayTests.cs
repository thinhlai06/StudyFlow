using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Tests;

/// <summary>R2/R3: ngay hoc theo mui gio nguoi dung, ranh gioi 00:00, phien vat qua nua dem tinh vao ngay ket thuc.</summary>
public class LearningDayTests
{
    private const string Vietnam = "Asia/Ho_Chi_Minh"; // UTC+7, khong doi gio mua he

    private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public void From_2359Local_IsStillSameDay()
    {
        // 16:59 UTC = 23:59 gio Viet Nam.
        var day = LearningDay.From(Utc(2026, 12, 7, 16, 59), Vietnam);

        Assert.Equal(new DateOnly(2026, 12, 7), day.Date);
    }

    [Fact]
    public void From_0000Local_IsNextDay()
    {
        // 17:00 UTC = 00:00 ngay ke tiep gio Viet Nam.
        var day = LearningDay.From(Utc(2026, 12, 7, 17, 0), Vietnam);

        Assert.Equal(new DateOnly(2026, 12, 8), day.Date);
    }

    [Fact]
    public void From_SessionCrossingMidnight_CountsOnEndDay()
    {
        var start = Utc(2026, 12, 7, 16, 50); // 23:50 ngay 7
        var end = Utc(2026, 12, 7, 17, 15);   // 00:15 ngay 8

        Assert.Equal(new DateOnly(2026, 12, 7), LearningDay.From(start, Vietnam).Date);
        Assert.Equal(new DateOnly(2026, 12, 8), LearningDay.From(end, Vietnam).Date);
    }

    [Theory]
    [InlineData("Asia/Ho_Chi_Minh", 2026, 12, 8)]
    [InlineData("America/Los_Angeles", 2026, 12, 7)] // UTC-8 vao mua dong
    [InlineData("Pacific/Kiritimati", 2026, 12, 8)]  // UTC+14
    public void From_SameInstant_DependsOnTimeZone(string zone, int y, int m, int d)
    {
        var instant = Utc(2026, 12, 7, 17, 30);

        Assert.Equal(new DateOnly(y, m, d), LearningDay.From(instant, zone).Date);
    }

    [Fact]
    public void From_ChangingTimeZone_MovesTheDay()
    {
        var instant = Utc(2026, 12, 7, 3, 0);

        var vietnam = LearningDay.From(instant, Vietnam);       // 10:00 ngay 7
        var losAngeles = LearningDay.From(instant, "America/Los_Angeles"); // 19:00 ngay 6

        Assert.Equal(new DateOnly(2026, 12, 7), vietnam.Date);
        Assert.Equal(new DateOnly(2026, 12, 6), losAngeles.Date);
    }

    [Fact]
    public void From_AroundDstChange_UsesOffsetInEffect()
    {
        // New York chuyen sang gio mua he luc 2026-03-08 07:00 UTC (02:00 EST -> 03:00 EDT).
        var before = LearningDay.From(Utc(2026, 3, 8, 4, 59), "America/New_York"); // 23:59 EST ngay 7
        var after = LearningDay.From(Utc(2026, 3, 8, 6, 0), "America/New_York");   // 01:00 EST ngay 8

        Assert.Equal(new DateOnly(2026, 3, 7), before.Date);
        Assert.Equal(new DateOnly(2026, 3, 8), after.Date);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void From_NonUtcKind_Throws(DateTimeKind kind)
    {
        var notUtc = new DateTime(2026, 12, 7, 10, 0, 0, kind);

        Assert.Throws<ArgumentException>(() => LearningDay.From(notUtc, Vietnam));
    }

    [Fact]
    public void From_UnknownTimeZone_Throws()
    {
        Assert.Throws<ArgumentException>(() => LearningDay.From(Utc(2026, 12, 7, 1, 0), "Mars/Olympus_Mons"));
    }

    [Fact]
    public void Days_AreOrderedAndFormatted()
    {
        var a = new LearningDay(new DateOnly(2026, 12, 7));
        var b = new LearningDay(new DateOnly(2026, 12, 8));

        Assert.True(a < b);
        Assert.Equal("2026-12-07", a.ToString());
    }
}
