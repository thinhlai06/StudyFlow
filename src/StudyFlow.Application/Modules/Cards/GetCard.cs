using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Xem chi tiet mot the trong khong gian hien tai.</summary>
public sealed class GetCard(ICardRepository cards)
{
    public async Task<CardDto> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var card = await cards.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thẻ.");

        return CardDto.From(card);
    }
}
