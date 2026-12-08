namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Cap nhat mot phan: truong nao khong dat (default) thi giu nguyen. DisplayName null hoac rong sau khi cat thi xoa ten.</summary>
public sealed record UpdateOwnerSettingsRequest(
    FieldValue<string?> DisplayName = default,
    FieldValue<string?> TimeZone = default,
    FieldValue<int> DailyGoalMin = default,
    FieldValue<int> StreakThresholdMin = default);
