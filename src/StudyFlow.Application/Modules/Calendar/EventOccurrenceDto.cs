namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Mot lan xuat hien cua su kien trong khoang xem (docs/api/schemas/calendar.yaml#/EventOccurrence).</summary>
public sealed record EventOccurrenceDto(
    Guid EventId,
    string Title,
    DateTime StartUtc,
    DateTime EndUtc,
    bool AllDay,
    bool Recurring,
    Guid? SubjectId,
    string? SubjectName,
    string? ColorHex,
    string? Note,
    bool Overlaps,
    string? Rrule = null);
