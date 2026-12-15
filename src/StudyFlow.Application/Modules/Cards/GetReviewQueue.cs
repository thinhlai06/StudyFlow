using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Lay hang doi on the cua mot bo, ton trong han muc ngay tu ReviewLogs (US-24b AC 6, 11).</summary>
public sealed class GetReviewQueueQuery(
    IDeckRepository decks,
    IReviewLogRepository reviewLogs,
    IClock clock,
    IOwnerSettings ownerSettings)
{
    public async Task<ReviewQueueDto> HandleAsync(Guid? deckId, CancellationToken cancellationToken)
    {
        if (deckId is null || deckId == Guid.Empty)
        {
            throw new ValidationFailedException("deckId", "Cần chọn bộ thẻ để ôn.");
        }

        var deck = await decks.FindAsync(deckId.Value, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var (_, todayStartUtc, nextDayStartUtc) = await DeckRules.GetLearningDayBoundsAsync(clock, ownerSettings, cancellationToken);
        var todayEntries = await reviewLogs.ListTodayEntriesByDeckAsync(deck.Id, todayStartUtc, nextDayStartUtc, cancellationToken);
        var usage = Sm2DailyLimit.Calculate(todayEntries, deck.NewPerDay, deck.ReviewPerDay);

        var dueCards = usage.RemainingReviewCards > 0
            ? await reviewLogs.ListDueCardsAsync(deck.Id, nextDayStartUtc, usage.RemainingReviewCards, cancellationToken)
            : [];

        var newCards = usage.RemainingNewCards > 0
            ? await reviewLogs.ListNewCardsAsync(deck.Id, usage.RemainingNewCards, cancellationToken)
            : [];

        var queue = new List<ReviewCardDto>(dueCards.Count + newCards.Count);
        foreach (var card in dueCards)
        {
            queue.Add(ToDto(card));
        }

        foreach (var card in newCards)
        {
            queue.Add(ToDto(card));
        }

        return new ReviewQueueDto(
            queue,
            usage.RemainingNewCards,
            usage.RemainingReviewCards,
            queue.Count == 0);
    }

    private static ReviewCardDto ToDto(Card card) =>
        new(
            card.Id,
            card.DeckId,
            card.Front,
            card.Back,
            card.State.ToString(),
            IntervalPreviewDto.From(Sm2Scheduler.PreviewIntervals(card.ToSm2State())));
}
