using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Tao bo the moi; bo moi co so lieu 0/0/0/0 va cho phep trung ten.</summary>
public sealed class CreateDeck(IDeckRepository decks, ISubjectLookup subjects)
{
    public async Task<DeckDto> HandleAsync(DeckInput input, CancellationToken cancellationToken)
    {
        var (name, description, subjectId, newPerDay, reviewPerDay) =
            await DeckRules.ValidateAsync(input, subjects, cancellationToken);

        var deck = new Deck(name, description, subjectId, newPerDay, reviewPerDay);
        await decks.AddAsync(deck, cancellationToken);

        return DeckDto.From(deck, DeckCounts.Empty);
    }
}
