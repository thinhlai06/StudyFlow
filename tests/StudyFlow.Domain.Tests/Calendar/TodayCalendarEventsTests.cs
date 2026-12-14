using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Tests.Calendar;

/// <summary>US-36 AC 6 va AC 7: chon su kien ca ngay (ngay troi noi), su kien co gio (ke ca vat dem), loai su kien ngoai ngay va sap xep.</summary>
public sealed class TodayCalendarEventsTests
{
    private static readonly TimeZoneInfo HcmZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
    private static readonly TimeZoneInfo NewYorkZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public void Ac06_SelectForLearningDay_IncludesAllDayOvernightAndTodayTimed_ExcludesBoundariesAndAdjacentDays()
    {
        var today = new LearningDay(new DateOnly(2026, 12, 7));

        // 08:00-09:30 hom nay (UTC+7 -> 01:00-02:30 UTC)
        var morning = CalendarEvent.Create("Toán 08:00", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 30));
        // 23:30 hom qua -> 00:30 hom nay (UTC+7 -> 2026-12-06 16:30 -> 17:30 UTC)
        var overnight = CalendarEvent.Create("Ôn bài vắt đêm", Utc(2026, 12, 6, 16, 30), Utc(2026, 12, 6, 17, 30));
        // Ket thuc dung 00:00 hom nay -> khong thuoc hom nay
        var endedAtMidnight = CalendarEvent.Create("Kết thúc đúng nửa đêm", Utc(2026, 12, 6, 15, 0), Utc(2026, 12, 6, 17, 0));
        // Bat dau dung 00:00 ngay mai -> khong thuoc hom nay
        var tomorrowMidnight = CalendarEvent.Create("Sự kiện 00:00 ngày mai", Utc(2026, 12, 7, 17, 0), Utc(2026, 12, 7, 18, 0));
        // Ca ngay hom nay (ngay troi noi 2026-12-07..2026-12-08)
        var allDayToday = CalendarEvent.Create("Thi học kỳ", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true);
        // Ca ngay hom qua (ngay troi noi 2026-12-06..2026-12-07) -> KHONG duoc lot vao hom nay o UTC+7
        var allDayYesterday = CalendarEvent.Create("Cả ngày hôm qua", Utc(2026, 12, 6, 0, 0), Utc(2026, 12, 7, 0, 0), allDay: true);
        // Ca ngay ngay mai
        var allDayTomorrow = CalendarEvent.Create("Cả ngày ngày mai", Utc(2026, 12, 8, 0, 0), Utc(2026, 12, 9, 0, 0), allDay: true);

        var selected = CalendarEvent.SelectForLearningDay(
            [morning, tomorrowMidnight, endedAtMidnight, overnight, allDayTomorrow, allDayYesterday, allDayToday],
            today,
            HcmZone);

        Assert.Equal(3, selected.Count);
        Assert.Equal("Thi học kỳ", selected[0].Title);
        Assert.Equal("Ôn bài vắt đêm", selected[1].Title);
        Assert.Equal("Toán 08:00", selected[2].Title);
    }

    [Fact]
    public void Ac07_AllDayFloatingEvent_DoesNotLeakFromTomorrowInNegativeUtcOffsetTimeZone()
    {
        var today = new LearningDay(new DateOnly(2026, 12, 7));

        var allDayToday = CalendarEvent.Create("Hôm nay", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true);
        var allDayTomorrow = CalendarEvent.Create("Ngày mai", Utc(2026, 12, 8, 0, 0), Utc(2026, 12, 9, 0, 0), allDay: true);
        var multiDayCoveringToday = CalendarEvent.Create("Tuần lễ ôn thi", Utc(2026, 12, 6, 0, 0), Utc(2026, 12, 9, 0, 0), allDay: true);

        Assert.True(allDayToday.IsOnLearningDay(today, NewYorkZone));
        Assert.False(allDayTomorrow.IsOnLearningDay(today, NewYorkZone));
        Assert.True(multiDayCoveringToday.IsOnLearningDay(today, NewYorkZone));
    }
}
