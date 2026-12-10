namespace StudyFlow.Application.Modules.Cards;

public sealed record CardPageDto(
    IReadOnlyList<CardDto> Items,
    int Page,
    int PageSize,
    int TotalItems);
