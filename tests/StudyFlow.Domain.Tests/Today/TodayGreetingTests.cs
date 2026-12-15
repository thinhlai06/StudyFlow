using StudyFlow.Domain.Modules.Today;

namespace StudyFlow.Domain.Tests.Today;

/// <summary>US-36 AC 1 va AC 7: loi chao theo gio dia phuong, ten hien thi, dinh dang ngay va mui gio.</summary>
public sealed class TodayGreetingTests
{
    private const string Hcm = "Asia/Ho_Chi_Minh";
    private const string NewYork = "America/New_York";

    [Theory]
    [InlineData(2026, 12, 6, 17, 0, 0, "Chào buổi sáng, Minh", "Thứ Hai, 7 tháng 12")]      // 00:00:00 UTC+7
    [InlineData(2026, 12, 7, 4, 59, 59, "Chào buổi sáng, Minh", "Thứ Hai, 7 tháng 12")]     // 11:59:59 UTC+7
    [InlineData(2026, 12, 7, 5, 0, 0, "Chào buổi chiều, Minh", "Thứ Hai, 7 tháng 12")]      // 12:00:00 UTC+7
    [InlineData(2026, 12, 7, 10, 59, 59, "Chào buổi chiều, Minh", "Thứ Hai, 7 tháng 12")]   // 17:59:59 UTC+7
    [InlineData(2026, 12, 7, 11, 0, 0, "Chào buổi tối, Minh", "Thứ Hai, 7 tháng 12")]       // 18:00:00 UTC+7
    [InlineData(2026, 12, 7, 16, 59, 59, "Chào buổi tối, Minh", "Thứ Hai, 7 tháng 12")]     // 23:59:59 UTC+7
    public void Build_WithDisplayName_GreetsByLocalHourBoundaries(
        int year, int month, int day, int hour, int minute, int second,
        string expectedGreeting, string expectedDateText)
    {
        var utcNow = new DateTime(year, month, day, hour, minute, second, DateTimeKind.Utc);

        var header = TodayGreeting.Build(utcNow, Hcm, "  Minh  ");

        Assert.Equal(expectedGreeting, header.Greeting);
        Assert.Equal(expectedDateText, header.DateText);
        Assert.Equal(new DateOnly(2026, 12, 7), header.LearningDate);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_WithoutDisplayName_AlwaysReturnsXinChao(string? displayName)
    {
        var morningUtc = new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc);
        var eveningUtc = new DateTime(2026, 12, 7, 13, 0, 0, DateTimeKind.Utc);

        Assert.Equal("Xin chào", TodayGreeting.Build(morningUtc, Hcm, displayName).Greeting);
        Assert.Equal("Xin chào", TodayGreeting.Build(eveningUtc, Hcm, displayName).Greeting);
    }

    [Theory]
    [InlineData(7, "Thứ Hai, 7 tháng 12")]
    [InlineData(8, "Thứ Ba, 8 tháng 12")]
    [InlineData(9, "Thứ Tư, 9 tháng 12")]
    [InlineData(10, "Thứ Năm, 10 tháng 12")]
    [InlineData(11, "Thứ Sáu, 11 tháng 12")]
    [InlineData(12, "Thứ Bảy, 12 tháng 12")]
    [InlineData(13, "Chủ Nhật, 13 tháng 12")]
    public void Build_FormatsAllSevenVietnameseDaysOfWeek(int day, string expectedDateText)
    {
        var utcNow = new DateTime(2026, 12, day, 2, 0, 0, DateTimeKind.Utc);

        var header = TodayGreeting.Build(utcNow, Hcm, "Lan");

        Assert.Equal(expectedDateText, header.DateText);
    }

    [Fact]
    public void Build_SameUtcInstantInDifferentTimeZones_UsesOwnerTimeZone()
    {
        // 2026-12-07 18:30 UTC -> 01:30 Tue 8 Dec in HCM (+7); 13:30 Mon 7 Dec in New York (-5).
        var utcNow = new DateTime(2026, 12, 7, 18, 30, 0, DateTimeKind.Utc);

        var hcm = TodayGreeting.Build(utcNow, Hcm, "Minh");
        var ny = TodayGreeting.Build(utcNow, NewYork, "Minh");

        Assert.Equal("Chào buổi sáng, Minh", hcm.Greeting);
        Assert.Equal("Thứ Ba, 8 tháng 12", hcm.DateText);
        Assert.Equal(new DateOnly(2026, 12, 8), hcm.LearningDate);

        Assert.Equal("Chào buổi chiều, Minh", ny.Greeting);
        Assert.Equal("Thứ Hai, 7 tháng 12", ny.DateText);
        Assert.Equal(new DateOnly(2026, 12, 7), ny.LearningDate);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Build_NonUtcDateTime_ThrowsArgumentException(DateTimeKind kind)
    {
        var nonUtc = new DateTime(2026, 12, 7, 8, 0, 0, kind);

        Assert.Throws<ArgumentException>(() => TodayGreeting.Build(nonUtc, Hcm, "Minh"));
    }
}
