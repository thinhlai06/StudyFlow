namespace StudyFlow.Application.Modules.Calendar;

/// <summary>DTO tra ve cua /api/events va /api/events/{id} (docs/api/schemas/calendar.yaml#/Event).</summary>
public sealed record EventDto(
    Guid Id,
    string Title,
    DateTime StartUtc,
    DateTime EndUtc,
    bool AllDay,
    Guid? SubjectId,
    Guid? PlanId,
    string? Rrule,
    string? Note);
