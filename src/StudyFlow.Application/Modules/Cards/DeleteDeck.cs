using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Xoa bo the (keo theo Cards va ReviewLogs o DB qua CASCADE).</summary>
public sealed class DeleteDeck(IDeckRepository decks)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var deck = await decks.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        await decks.DeleteAsync(deck, cancellationToken);
    }
}
