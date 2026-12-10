using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Sua mat truoc va mat sau cua the; giu nguyen lich on SM-2.</summary>
public sealed class UpdateCard(ICardRepository cards)
{
    public async Task<CardDto> HandleAsync(Guid id, CardInput input, CancellationToken cancellationToken)
    {
        var card = await cards.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thẻ.");

        var (front, back) = CardInputRules.Validate(input);

        card.ChangeContent(front, back);
        await cards.UpdateAsync(card, cancellationToken);

        return CardDto.From(card);
    }
}
