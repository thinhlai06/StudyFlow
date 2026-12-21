using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Liet ke bo the sap theo ten vi-VN, kem so lieu gom nhom va hang doi hom nay kieu Anki (US-21, US-41).</summary>
public sealed class ListDecks(
    IDeckRepository decks,
    IReviewLogRepository reviewLogs,
    IClock clock,
    IOwnerSettings ownerSettings)
{
    public async Task<IReadOnlyList<DeckDto>> HandleAsync(CancellationToken cancellationToken)
    {
        var all = await decks.ListAsync(cancellationToken);
        var (_, todayStartUtc, nextLearningDayStartUtc) = await DeckRules.GetLearningDayBoundsAsync(clock, ownerSettings, cancellationToken);
        var countsByDeck = await decks.GetCountsByDeckAsync(nextLearningDayStartUtc, cancellationToken);
        var todayEntriesByDeck = await reviewLogs.ListTodayEntriesByAllDecksAsync(todayStartUtc, nextLearningDayStartUtc, cancellationToken);

        return all
            .OrderBy(d => d.Name, DeckRules.NameOrder)
            .Select(d =>
            {
                var counts = countsByDeck.GetValueOrDefault(d.Id, DeckCounts.Empty);
                var todayEntries = todayEntriesByDeck.GetValueOrDefault(d.Id, []);
                var usage = Sm2DailyLimit.Calculate(todayEntries, d.NewPerDay, d.ReviewPerDay);
                var todayQueue = DeckTodayCounts.Calculate(counts, usage);
                return DeckDto.From(d, counts, todayQueue);
            })
            .ToList();
    }
}
