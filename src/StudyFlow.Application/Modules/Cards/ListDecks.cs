using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Liet ke bo the sap theo ten vi-VN, kem so lieu lay bang mot truy van gom nhom theo ngay hoc.</summary>
public sealed class ListDecks(IDeckRepository decks, IClock clock, IOwnerSettings ownerSettings)
{
    public async Task<IReadOnlyList<DeckDto>> HandleAsync(CancellationToken cancellationToken)
    {
        var all = await decks.ListAsync(cancellationToken);
        var nextLearningDayStartUtc = await DeckRules.NextLearningDayStartUtcAsync(clock, ownerSettings, cancellationToken);
        var countsByDeck = await decks.GetCountsByDeckAsync(nextLearningDayStartUtc, cancellationToken);

        return all
            .OrderBy(d => d.Name, DeckRules.NameOrder)
            .Select(d => DeckDto.From(d, countsByDeck.GetValueOrDefault(d.Id, DeckCounts.Empty)))
            .ToList();
    }
}
