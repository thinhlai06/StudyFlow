using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards.Ports;

/// <summary>Kho luu bo the va truy van gom nhom so lieu theo bo trong khong gian hien tai (Global Query Filter, R1).</summary>
public interface IDeckRepository
{
    Task<IReadOnlyList<Deck>> ListAsync(CancellationToken cancellationToken);

    Task<Deck?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, DeckCounts>> GetCountsByDeckAsync(DateTime nextLearningDayStartUtc, CancellationToken cancellationToken);

    Task<DeckCounts> GetCountsAsync(Guid deckId, DateTime nextLearningDayStartUtc, CancellationToken cancellationToken);

    Task AddAsync(Deck deck, CancellationToken cancellationToken);

    Task UpdateAsync(Deck deck, CancellationToken cancellationToken);

    Task DeleteAsync(Deck deck, CancellationToken cancellationToken);
}
