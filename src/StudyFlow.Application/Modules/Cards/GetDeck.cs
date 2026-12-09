using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Xem chi tiet mot bo the kem so lieu hien tai.</summary>
public sealed class GetDeck(IDeckRepository decks, IClock clock, IOwnerSettings ownerSettings)
{
    public async Task<DeckDto> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var deck = await decks.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var nextLearningDayStartUtc = await DeckRules.NextLearningDayStartUtcAsync(clock, ownerSettings, cancellationToken);
        var counts = await decks.GetCountsAsync(deck.Id, nextLearningDayStartUtc, cancellationToken);
        return DeckDto.From(deck, counts);
    }
}
