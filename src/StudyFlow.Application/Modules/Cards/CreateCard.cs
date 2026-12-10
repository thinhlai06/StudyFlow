using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Them the moi vao bo; kiem tra tran 5.000 the cua toan khong gian (R9).</summary>
public sealed class CreateCard(IDeckRepository decks, ICardRepository cards, IClock clock)
{
    public async Task<CardDto> HandleAsync(Guid deckId, CardInput input, CancellationToken cancellationToken)
    {
        _ = await decks.FindAsync(deckId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var (front, back) = CardInputRules.Validate(input);

        var totalCards = await cards.CountAllAsync(cancellationToken);
        if (totalCards >= CardRules.MaxCardsPerOwner)
        {
            throw new LimitExceededException("Đã đạt tối đa 5.000 thẻ. Hãy xóa bớt thẻ không cần.");
        }

        var card = Card.CreateNew(deckId, front, back, clock.UtcNow);
        await cards.AddAsync(card, cancellationToken);

        return CardDto.From(card);
    }
}
