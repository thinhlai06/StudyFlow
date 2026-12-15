using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Tong hop so the can on hom nay theo tung bo trong han muc ngay cho widget DueCards va /the/on.</summary>
public sealed class GetDueCardsSummary(
    IDeckRepository decks,
    IReviewLogRepository reviewLogs,
    IClock clock,
    IOwnerSettings ownerSettings)
{
    public async Task<DueCardsSummaryDto> HandleAsync(CancellationToken cancellationToken)
    {
        var allDecks = await decks.ListAsync(cancellationToken);
        if (allDecks.Count == 0)
        {
            return new DueCardsSummaryDto(false, 0, []);
        }

        var (_, todayStartUtc, nextDayStartUtc) = await DeckRules.GetLearningDayBoundsAsync(clock, ownerSettings, cancellationToken);
        var countsByDeck = await decks.GetCountsByDeckAsync(nextDayStartUtc, cancellationToken);
        var todayEntriesByDeck = await reviewLogs.ListTodayEntriesByAllDecksAsync(todayStartUtc, nextDayStartUtc, cancellationToken);

        var activeDecks = new List<DueDeckSummaryDto>();
        var total = 0;

        foreach (var deck in allDecks)
        {
            var counts = countsByDeck.GetValueOrDefault(deck.Id, DeckCounts.Empty);
            var todayEntries = todayEntriesByDeck.GetValueOrDefault(deck.Id, []);
            var usage = Sm2DailyLimit.Calculate(todayEntries, deck.NewPerDay, deck.ReviewPerDay);

            var dueToday = Math.Min(counts.Due, usage.RemainingReviewCards);
            var newToday = Math.Min(counts.New, usage.RemainingNewCards);

            if (dueToday + newToday > 0)
            {
                activeDecks.Add(new DueDeckSummaryDto(deck.Id, deck.Name, dueToday, newToday));
                total += dueToday + newToday;
            }
        }

        var ordered = activeDecks
            .OrderByDescending(d => d.DueCount + d.NewCount)
            .ThenByDescending(d => d.DueCount)
            .ThenBy(d => d.Name, DeckRules.NameOrder)
            .ToList();

        return new DueCardsSummaryDto(true, total, ordered);
    }
}
