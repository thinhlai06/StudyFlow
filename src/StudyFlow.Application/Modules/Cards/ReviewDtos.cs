using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

public sealed record IntervalPreviewDto(string Again, string Hard, string Good, string Easy)
{
    public static IntervalPreviewDto From(Sm2IntervalPreview preview) =>
        new(
            $"{preview.AgainDays} ngày",
            $"{preview.HardDays} ngày",
            $"{preview.GoodDays} ngày",
            $"{preview.EasyDays} ngày");
}

public sealed record ReviewCardDto(
    Guid CardId,
    Guid DeckId,
    string Front,
    string Back,
    string State,
    IntervalPreviewDto Intervals);

public sealed record ReviewQueueDto(
    IReadOnlyList<ReviewCardDto> Cards,
    int NewRemaining,
    int ReviewRemaining,
    bool DoneToday);

public sealed record AnswerCardInput(Guid CardId, int Grade);

public sealed record AnswerResultDto(
    CardDto Card,
    bool Requeue,
    IntervalPreviewDto Intervals);

public sealed record CompleteReviewSessionInput(
    string? SessionKey,
    int Minutes,
    int CardsReviewed,
    Guid? DeckId = null);

public sealed record DueDeckSummaryDto(
    Guid DeckId,
    string Name,
    int DueCount,
    int NewCount);

public sealed record DueCardsSummaryDto(
    bool HasAnyDecks,
    int TotalCount,
    IReadOnlyList<DueDeckSummaryDto> Decks);
