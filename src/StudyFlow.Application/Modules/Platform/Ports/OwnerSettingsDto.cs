using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Cai dat cua khong gian hien tai (khop schema Settings). Khong chua OwnerId.</summary>
public sealed record OwnerSettingsDto(string? DisplayName, string TimeZone, int DailyGoalMin, int StreakThresholdMin)
{
    public static OwnerSettingsDto From(Owner owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return new OwnerSettingsDto(owner.DisplayName, owner.TimeZone, owner.DailyGoalMin, owner.StreakThresholdMin);
    }
}
