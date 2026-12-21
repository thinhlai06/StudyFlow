using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Xem chi tiet mot bo the kem so lieu hien tai va hang doi hom nay (US-21, US-41).</summary>
public sealed class GetDeck(
    IDeckRepository decks,
    IReviewLogRepository reviewLogs,
    IClock clock,
    IOwnerSettings ownerSettings)
{
    public async Task<DeckDto> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var deck = await decks.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var (_, todayStartUtc, nextLearningDayStartUtc) = await DeckRules.GetLearningDayBoundsAsync(clock, ownerSettings, cancellationToken);
        var counts = await decks.GetCountsAsync(deck.Id, nextLearningDayStartUtc, cancellationToken);
        var todayEntries = await reviewLogs.ListTodayEntriesByDeckAsync(deck.Id, todayStartUtc, nextLearningDayStartUtc, cancellationToken);
        var usage = Sm2DailyLimit.Calculate(todayEntries, deck.NewPerDay, deck.ReviewPerDay);
        var todayQueue = DeckTodayCounts.Calculate(counts, usage);

        return DeckDto.From(deck, counts, todayQueue);
    }
}
