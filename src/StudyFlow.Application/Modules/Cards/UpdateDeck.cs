using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Sua thong tin bo the (ten, mo ta, mon, han muc); khong doi cac the ben trong.</summary>
public sealed class UpdateDeck(IDeckRepository decks, ISubjectLookup subjects, IClock clock, IOwnerSettings ownerSettings)
{
    public async Task<DeckDto> HandleAsync(Guid id, DeckInput input, CancellationToken cancellationToken)
    {
        var deck = await decks.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var (name, description, subjectId, newPerDay, reviewPerDay) =
            await DeckRules.ValidateAsync(input, subjects, cancellationToken);

        deck.Update(name, description, subjectId, newPerDay, reviewPerDay);
        await decks.UpdateAsync(deck, cancellationToken);

        var nextLearningDayStartUtc = await DeckRules.NextLearningDayStartUtcAsync(clock, ownerSettings, cancellationToken);
        var counts = await decks.GetCountsAsync(deck.Id, nextLearningDayStartUtc, cancellationToken);
        return DeckDto.From(deck, counts);
    }
}
