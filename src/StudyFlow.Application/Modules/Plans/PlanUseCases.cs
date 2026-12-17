using StudyFlow.Application.Modules.Plans.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Domain.Modules.Plans;

namespace StudyFlow.Application.Modules.Plans;

public sealed class ListPlans(
    IPlanRepository plans,
    IOwnerSettings settings,
    IClock clock,
    IPlanTaskPort? planTasks = null)
{
    public async Task<IReadOnlyList<PlanDto>> HandleAsync(CancellationToken ct)
    {
        var items = await plans.ListAsync(ct);
        if (items.Count == 0)
        {
            return [];
        }

        var today = await PlanRules.GetTodayAsync(clock, settings, ct);
        IReadOnlyDictionary<Guid, PlanTaskProgress> progressMap = planTasks is null
            ? new Dictionary<Guid, PlanTaskProgress>()
            : await planTasks.GetProgressByPlanIdsAsync(items.Select(p => p.Id), ct);

        return items
            .Select(p => PlanRules.ToDto(p, today, progressMap.GetValueOrDefault(p.Id)))
            .ToArray();
    }
}

public sealed class GetPlan(
    IPlanRepository plans,
    IOwnerSettings settings,
    IClock clock,
    IPlanTaskPort? planTasks = null)
{
    public async Task<PlanDto> HandleAsync(Guid id, CancellationToken ct)
    {
        var plan = await plans.FindAsync(id, ct) ?? throw new NotFoundException("Không tìm thấy kế hoạch.");
        var today = await PlanRules.GetTodayAsync(clock, settings, ct);
        PlanTaskProgress? progress = null;
        if (planTasks is not null)
        {
            var map = await planTasks.GetProgressByPlanIdsAsync([plan.Id], ct);
            progress = map.GetValueOrDefault(plan.Id);
        }

        return PlanRules.ToDto(plan, today, progress);
    }
}

public sealed class CreatePlan(
    IPlanRepository plans,
    ISubjectLookup subjects,
    IOwnerSettings settings,
    IClock clock)
{
    public async Task<PlanDto> HandleAsync(PlanInput input, CancellationToken ct)
    {
        var valid = await PlanRules.ValidateAsync(input, subjects, ct);
        var plan = Plan.Create(valid.Name, valid.Goal, valid.StartDate, valid.EndDate, valid.ColorHex, valid.SubjectId);
        await plans.AddAsync(plan, ct);
        var today = await PlanRules.GetTodayAsync(clock, settings, ct);
        return PlanRules.ToDto(plan, today, null);
    }
}

public sealed class UpdatePlan(
    IPlanRepository plans,
    ISubjectLookup subjects,
    IOwnerSettings settings,
    IClock clock,
    IPlanTaskPort? planTasks = null)
{
    public async Task<PlanDto> HandleAsync(Guid id, PlanInput input, CancellationToken ct)
    {
        var plan = await plans.FindAsync(id, ct) ?? throw new NotFoundException("Không tìm thấy kế hoạch.");
        var valid = await PlanRules.ValidateAsync(input, subjects, ct);
        plan.Update(valid.Name, valid.Goal, valid.StartDate, valid.EndDate, valid.ColorHex, valid.SubjectId);
        await plans.UpdateAsync(plan, ct);

        var today = await PlanRules.GetTodayAsync(clock, settings, ct);
        PlanTaskProgress? progress = null;
        if (planTasks is not null)
        {
            var map = await planTasks.GetProgressByPlanIdsAsync([plan.Id], ct);
            progress = map.GetValueOrDefault(plan.Id);
        }

        return PlanRules.ToDto(plan, today, progress);
    }
}

public sealed class DeletePlan(IPlanRepository plans, IPlanTaskPort? planTasks = null)
{
    public async Task HandleAsync(Guid id, string? tasksMode, CancellationToken ct)
    {
        var deleteTasks = tasksMode switch
        {
            null or "" or "keep" => false,
            "delete" => true,
            _ => throw new ValidationFailedException("tasks", "Tham số tasks phải là keep hoặc delete."),
        };

        var plan = await plans.FindAsync(id, ct) ?? throw new NotFoundException("Không tìm thấy kế hoạch.");
        if (deleteTasks && planTasks is not null)
        {
            await planTasks.DeleteByPlanAsync(plan.Id, ct);
        }

        await plans.DeleteAsync(plan, ct);
    }
}
