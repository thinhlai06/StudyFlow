using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Domain.Modules.Plans;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Plans;

internal sealed record ValidatedPlanInput(
    string Name,
    string? Goal,
    DateOnly StartDate,
    DateOnly EndDate,
    string ColorHex,
    Guid? SubjectId);

internal static class PlanRules
{
    public static async Task<ValidatedPlanInput> ValidateAsync(
        PlanInput input,
        ISubjectLookup subjects,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        var nameError = Plan.NormalizeName(input.Name, out var name);
        if (nameError is not null)
        {
            errors["name"] = [nameError];
        }

        var goalError = Plan.NormalizeGoal(input.Goal, out var goal);
        if (goalError is not null)
        {
            errors["goal"] = [goalError];
        }

        if (input.StartDate is null)
        {
            errors["startDate"] = ["Chọn ngày bắt đầu."];
        }

        if (input.EndDate is null)
        {
            errors["endDate"] = ["Chọn ngày kết thúc."];
        }
        else if (input.StartDate is not null && input.EndDate.Value < input.StartDate.Value)
        {
            errors["endDate"] = ["Ngày kết thúc phải cùng ngày hoặc sau ngày bắt đầu."];
        }

        var colorError = Plan.NormalizeColor(input.ColorHex, out var colorHex);
        if (colorError is not null)
        {
            errors["colorHex"] = [colorError];
        }

        if (input.SubjectId is { } subjectId && !await subjects.ExistsAsync(subjectId, ct))
        {
            errors["subjectId"] = ["Môn học không hợp lệ."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return new ValidatedPlanInput(name, goal, input.StartDate!.Value, input.EndDate!.Value, colorHex, input.SubjectId);
    }

    public static async Task<DateOnly> GetTodayAsync(IClock clock, IOwnerSettings settings, CancellationToken ct)
    {
        var owner = await settings.GetAsync(ct);
        var tz = TimeZoneInfo.TryFindSystemTimeZoneById(owner.TimeZone, out var found) ? found : TimeZoneInfo.Utc;
        return LearningDay.From(clock.UtcNow, tz).Date;
    }

    public static PlanDto ToDto(Plan plan, DateOnly today, PlanTaskProgress? progress)
    {
        var done = progress?.Done ?? 0;
        var total = progress?.Total ?? 0;
        var metrics = plan.ComputeMetrics(today, done, total);
        return new PlanDto(
            plan.Id,
            plan.Name,
            plan.Goal,
            plan.StartDate,
            plan.EndDate,
            plan.ColorHex,
            plan.SubjectId,
            new PlanProgressDto(metrics.Done, metrics.Total, metrics.Percent),
            metrics.DaysLeft,
            metrics.Overdue);
    }
}
