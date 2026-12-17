namespace StudyFlow.Application.Modules.Plans;

public sealed record PlanProgressDto(int Done, int Total, int Percent);

public sealed record PlanDto(
    Guid Id,
    string Name,
    string? Goal,
    DateOnly StartDate,
    DateOnly EndDate,
    string ColorHex,
    Guid? SubjectId,
    PlanProgressDto Progress,
    int DaysLeft,
    bool Overdue);

public sealed record PlanInput(
    string? Name,
    string? Goal,
    DateOnly? StartDate,
    DateOnly? EndDate,
    string? ColorHex,
    Guid? SubjectId);
