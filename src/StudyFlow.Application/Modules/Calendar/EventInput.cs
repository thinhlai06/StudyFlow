namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Du lieu gui len de tao hoac thay toan bo su kien (docs/api/schemas/calendar.yaml#/EventInput).</summary>
public sealed record EventInput(
    string? Title,
    DateTimeOffset? StartUtc,
    DateTimeOffset? EndUtc,
    bool AllDay = false,
    Guid? SubjectId = null,
    Guid? PlanId = null,
    string? Rrule = null,
    string? Note = null);
