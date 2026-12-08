using System.Text.Json;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Doc body PATCH /api/settings thanh <see cref="UpdateOwnerSettingsRequest"/>. Tu doc JsonElement de phan biet truong vang
/// voi null (xoa ten), bo qua truong la (ke ca ownerId, R1) va tra loi sai kieu o khoa camelCase cua truong.
/// </summary>
internal static class SettingsPatchReader
{
    public static UpdateOwnerSettingsRequest Read(JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            throw new ValidationFailedException(string.Empty, "Nội dung phải là một đối tượng JSON.");
        }

        var errors = new Dictionary<string, string[]>();
        FieldValue<string?> displayName = default;
        FieldValue<string?> timeZone = default;
        FieldValue<int> dailyGoalMin = default;
        FieldValue<int> streakThresholdMin = default;

        foreach (var property in body.EnumerateObject())
        {
            if (Is(property, "displayName"))
            {
                displayName = property.Value.ValueKind switch
                {
                    JsonValueKind.String => FieldValue.Of<string?>(property.Value.GetString()),
                    JsonValueKind.Null => FieldValue.Of<string?>(null),
                    _ => Fail(errors, "displayName", "Tên hiển thị phải là chuỗi hoặc null.", displayName),
                };
            }
            else if (Is(property, "timeZone"))
            {
                timeZone = property.Value.ValueKind == JsonValueKind.String
                    ? FieldValue.Of<string?>(property.Value.GetString())
                    : Fail(errors, "timeZone", "Múi giờ phải là chuỗi.", timeZone);
            }
            else if (Is(property, "dailyGoalMin"))
            {
                dailyGoalMin = ReadInt(property, errors, "dailyGoalMin", "Mục tiêu mỗi ngày phải là số nguyên.", dailyGoalMin);
            }
            else if (Is(property, "streakThresholdMin"))
            {
                streakThresholdMin = ReadInt(property, errors, "streakThresholdMin", "Ngưỡng chuỗi học phải là số nguyên.", streakThresholdMin);
            }
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return new UpdateOwnerSettingsRequest(displayName, timeZone, dailyGoalMin, streakThresholdMin);
    }

    private static bool Is(JsonProperty property, string name) =>
        string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase);

    private static FieldValue<int> ReadInt(JsonProperty property, Dictionary<string, string[]> errors, string field, string message, FieldValue<int> current) =>
        property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var value)
            ? FieldValue.Of(value)
            : Fail(errors, field, message, current);

    private static FieldValue<T> Fail<T>(Dictionary<string, string[]> errors, string field, string message, FieldValue<T> current)
    {
        errors[field] = [message];
        return current;
    }
}
