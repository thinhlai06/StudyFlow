using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Xoa the (keo theo ReviewLogs qua CASCADE o DB).</summary>
public sealed class DeleteCard(ICardRepository cards)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var card = await cards.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thẻ.");

        await cards.DeleteAsync(card, cancellationToken);
    }
}
