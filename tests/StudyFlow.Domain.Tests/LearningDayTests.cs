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
    [Fact]
    public void StartUtc_Vietnam_IsPreviousDay1700Utc()
    {
        var day = new LearningDay(new DateOnly(2026, 12, 8));

        Assert.Equal(Utc(2026, 12, 7, 17, 0), day.StartUtc(TimeZoneInfo.FindSystemTimeZoneById(Vietnam)));
    }

    [Fact]
    public void StartUtc_RoundTripsWithFrom_AtTheBoundary()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(Vietnam);
        var day = new LearningDay(new DateOnly(2026, 12, 8));
        var start = day.StartUtc(zone);

        Assert.Equal(day, LearningDay.From(start, zone));
        Assert.Equal(day.Date.AddDays(-1), LearningDay.From(start.AddTicks(-1), zone).Date);
    }

    [Fact]
    public void StartUtc_ReturnsUtcKind()
    {
        var day = new LearningDay(new DateOnly(2026, 12, 8));

        Assert.Equal(DateTimeKind.Utc, day.StartUtc(TimeZoneInfo.FindSystemTimeZoneById(Vietnam)).Kind);
    }

    [Theory]
    [InlineData("America/Los_Angeles", 2026, 3, 7, 8)]   // truoc khi doi gio: UTC-8
    [InlineData("America/Los_Angeles", 2026, 3, 8, 8)]   // ngay chuyen sang gio mua he: 00:00 van la UTC-8
    [InlineData("America/Los_Angeles", 2026, 3, 9, 7)]   // sau khi doi gio: UTC-7
    [InlineData("America/Los_Angeles", 2026, 11, 1, 7)]  // ngay quay ve gio chuan: 00:00 con la UTC-7
    [InlineData("America/Los_Angeles", 2026, 11, 2, 8)]
    public void StartUtc_AcrossDaylightSaving_UsesOffsetOfThatMidnight(string zoneId, int y, int m, int d, int utcHour)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneId);
        var day = new LearningDay(new DateOnly(y, m, d));

        Assert.Equal(Utc(y, m, d, utcHour, 0), day.StartUtc(zone));
    }

    [Fact]
    public void StartUtc_DaylightSavingDay_Lasts23Hours()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
        var start = new LearningDay(new DateOnly(2026, 3, 8)).StartUtc(zone);
        var next = new LearningDay(new DateOnly(2026, 3, 9)).StartUtc(zone);

        Assert.Equal(TimeSpan.FromHours(23), next - start);
    }

    [Fact]
    public void StartUtc_MidnightSkippedByDaylightSaving_UsesFirstInstantOfTheDay()
    {
        // Brazil bo gio mua he 2018: 00:00 ngay 4/11/2018 khong ton tai o Sao_Paulo, ngay bat dau luc 01:00 (UTC-2) = 03:00 UTC.
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        var day = new LearningDay(new DateOnly(2018, 11, 4));

        var start = day.StartUtc(zone);

        Assert.Equal(Utc(2018, 11, 4, 3, 0), start);
        Assert.Equal(day, LearningDay.From(start, zone));
    }

    [Fact]
    public void StartUtc_NullTimeZone_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new LearningDay(new DateOnly(2026, 12, 8)).StartUtc(null!));
    }

    [Fact]
    public void StartUtc_MidnightOccursTwice_UsesTheFirstOccurrence()
    {
        // Cuba lui gio luc 01:00 ngay 1/11/2026 ve 00:00: 00:00 xuat hien hai lan, lan dau la UTC-4 (04:00 UTC).
        var zone = TimeZoneInfo.FindSystemTimeZoneById("America/Havana");
        var day = new LearningDay(new DateOnly(2026, 11, 1));

        var start = day.StartUtc(zone);

        Assert.Equal(Utc(2026, 11, 1, 4, 0), start);
        Assert.Equal(day, LearningDay.From(start, zone));
        Assert.Equal(day.Date.AddDays(-1), LearningDay.From(start.AddTicks(-1), zone).Date);
    }
}
