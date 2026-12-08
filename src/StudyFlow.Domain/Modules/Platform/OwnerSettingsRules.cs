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

    /// <summary>Cat khoang trang hai dau; chuoi rong thanh null; kiem do dai va ky tu dieu khien.</summary>
    public static string? ValidateDisplayName(string? value, out string? normalized)
    {
        throw new NotImplementedException();
    }

    public static string? ValidateTimeZone(string? value)
    {
        throw new NotImplementedException();
    }

    public static string? ValidateDailyGoal(int value)
    {
        throw new NotImplementedException();
    }

    public static string? ValidateStreakThreshold(int value)
    {
        throw new NotImplementedException();
    }
}
