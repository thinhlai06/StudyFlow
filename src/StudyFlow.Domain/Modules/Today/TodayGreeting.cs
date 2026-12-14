namespace StudyFlow.Domain.Modules.Today;

public sealed record TodayHeaderInfo(string Greeting, string DateText, DateOnly LearningDate);

/// <summary>US-36 AC 1 va AC 7: loi chao theo gio dia phuong cua khong gian va ngay tieng Viet.</summary>
public static class TodayGreeting
{
    public static TodayHeaderInfo Build(DateTime utcNow, string timeZoneId, string? displayName)
    {
        if (utcNow.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Thoi diem phai o mui gio UTC.", nameof(utcNow));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new ArgumentException($"Mui gio khong hop le: {timeZoneId}.", nameof(timeZoneId), ex);
        }

        var local = TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone);
        var trimmedName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        var greeting = trimmedName is null
            ? "Xin chào"
            : $"{GetPeriodGreeting(local.Hour)}, {trimmedName}";

        var dateText = $"{FormatDayOfWeek(local.DayOfWeek)}, {local.Day} tháng {local.Month}";
        return new TodayHeaderInfo(greeting, dateText, DateOnly.FromDateTime(local));
    }

    private static string GetPeriodGreeting(int hour) => hour switch
    {
        < 12 => "Chào buổi sáng",
        < 18 => "Chào buổi chiều",
        _ => "Chào buổi tối",
    };

    private static string FormatDayOfWeek(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Monday => "Thứ Hai",
        DayOfWeek.Tuesday => "Thứ Ba",
        DayOfWeek.Wednesday => "Thứ Tư",
        DayOfWeek.Thursday => "Thứ Năm",
        DayOfWeek.Friday => "Thứ Sáu",
        DayOfWeek.Saturday => "Thứ Bảy",
        _ => "Chủ Nhật",
    };
}
