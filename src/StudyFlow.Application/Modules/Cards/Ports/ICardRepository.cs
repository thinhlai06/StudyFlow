using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards.Ports;

/// <summary>Kho luu the ghi nho trong khong gian hien tai (Global Query Filter, R1).</summary>
public interface ICardRepository
{
    Task<Card?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAllAsync(CancellationToken cancellationToken);

    Task<(IReadOnlyList<Card> Items, int TotalItems)> ListPageAsync(
        Guid deckId,
        string? escapedLikePattern,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ListFrontsByDeckAsync(Guid deckId, CancellationToken cancellationToken);

    Task AddAsync(Card card, CancellationToken cancellationToken);

    Task AddRangeAsync(IReadOnlyCollection<Card> cards, CancellationToken cancellationToken);

    Task UpdateAsync(Card card, CancellationToken cancellationToken);

    Task DeleteAsync(Card card, CancellationToken cancellationToken);
}
