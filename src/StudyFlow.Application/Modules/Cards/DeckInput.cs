namespace StudyFlow.Application.Modules.Cards;

public sealed record DeckInput(
    string? Name,
    string? Description = null,
    Guid? SubjectId = null,
    int? NewPerDay = null,
    int? ReviewPerDay = null);
