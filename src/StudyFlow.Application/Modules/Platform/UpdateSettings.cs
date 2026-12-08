using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Modules.Platform;

/// <summary>Cap nhat mot phan (AC 11): chi truong co mat moi doi; gom loi theo tung truong (camelCase) truoc khi sua gi.</summary>
public sealed class UpdateSettings(ICurrentOwner currentOwner, IOwnerRepository owners, IUnitOfWork unitOfWork)
{
    public async Task<OwnerSettingsDto> HandleAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new Dictionary<string, string[]>();
        string? displayName = null;

        if (request.DisplayName.IsSet)
        {
            Collect(errors, "displayName", OwnerSettingsRules.ValidateDisplayName(request.DisplayName.Value, out displayName));
        }

        if (request.TimeZone.IsSet)
        {
            Collect(errors, "timeZone", OwnerSettingsRules.ValidateTimeZone(request.TimeZone.Value));
        }

        if (request.DailyGoalMin.IsSet)
        {
            Collect(errors, "dailyGoalMin", OwnerSettingsRules.ValidateDailyGoal(request.DailyGoalMin.Value));
        }

        if (request.StreakThresholdMin.IsSet)
        {
            Collect(errors, "streakThresholdMin", OwnerSettingsRules.ValidateStreakThreshold(request.StreakThresholdMin.Value));
        }

        if (!request.DisplayName.IsSet && !request.TimeZone.IsSet && !request.DailyGoalMin.IsSet && !request.StreakThresholdMin.IsSet)
        {
            errors[string.Empty] = ["Cần gửi ít nhất một trường để cập nhật."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        var owner = await owners.FindAsync(currentOwner.OwnerId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy không gian của bạn.");

        if (request.DisplayName.IsSet)
        {
            owner.ChangeDisplayName(displayName);
        }

        if (request.TimeZone.IsSet)
        {
            owner.ChangeTimeZone(request.TimeZone.Value!);
        }

        if (request.DailyGoalMin.IsSet)
        {
            owner.ChangeDailyGoal(request.DailyGoalMin.Value);
        }

        if (request.StreakThresholdMin.IsSet)
        {
            owner.ChangeStreakThreshold(request.StreakThresholdMin.Value);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return OwnerSettingsDto.From(owner);
    }

    private static void Collect(Dictionary<string, string[]> errors, string field, string? error)
    {
        if (error is not null)
        {
            errors[field] = [error];
        }
    }
}
