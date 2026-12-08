namespace StudyFlow.Domain.Modules.Platform;

/// <summary>Quy tac thuan cho cai dat ca nhan (US-02, khop docs/api/schemas/platform.yaml). Tra ve thong bao loi tieng Viet hoac null.</summary>
public static class OwnerSettingsRules
{
    public const int DisplayNameMaxLength = 50;
    public const int TimeZoneMaxLength = 64;
    public const int DailyGoalMinValue = 10;
    public const int DailyGoalMaxValue = 720;
    public const int StreakThresholdMinValue = 1;
    public const int StreakThresholdMaxValue = 120;

    /// <summary>Cat khoang trang hai dau; chuoi rong thanh null; kiem do dai va ky tu dieu khien (ke ca NUL).</summary>
    public static string? ValidateDisplayName(string? value, out string? normalized)
    {
        normalized = null;
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > DisplayNameMaxLength)
        {
            return $"Tên hiển thị tối đa {DisplayNameMaxLength} ký tự.";
        }

        if (trimmed.Any(char.IsControl))
        {
            return "Tên hiển thị không được chứa ký tự điều khiển.";
        }

        normalized = trimmed;
        return null;
    }

    public static string? ValidateTimeZone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Múi giờ không được để trống.";
        }

        if (value.Length > TimeZoneMaxLength)
        {
            return $"Múi giờ tối đa {TimeZoneMaxLength} ký tự.";
        }

        try
        {
            TimeZoneInfo.FindSystemTimeZoneById(value);
            return null;
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return "Múi giờ không hợp lệ. Hãy dùng tên IANA, ví dụ Asia/Ho_Chi_Minh.";
        }
    }

    public static string? ValidateDailyGoal(int value) =>
        value is >= DailyGoalMinValue and <= DailyGoalMaxValue
            ? null
            : $"Mục tiêu mỗi ngày phải từ {DailyGoalMinValue} đến {DailyGoalMaxValue} phút.";

    public static string? ValidateStreakThreshold(int value) =>
        value is >= StreakThresholdMinValue and <= StreakThresholdMaxValue
            ? null
            : $"Ngưỡng chuỗi học phải từ {StreakThresholdMinValue} đến {StreakThresholdMaxValue} phút.";
}
