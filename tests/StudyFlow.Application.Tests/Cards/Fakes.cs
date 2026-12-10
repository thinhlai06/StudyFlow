using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

internal sealed class FakeDeckRepository : IDeckRepository
{
    private readonly List<Deck> store = [];
    private readonly Dictionary<Guid, DeckCounts> countsByDeck = [];

    public IReadOnlyList<Deck> All => store;

    public int WriteCount { get; private set; }

    public int CountsQueryCount { get; private set; }

    public DateTime? LastNextLearningDayStartUtc { get; private set; }

    public Deck Seed(string name, string? description = null, Guid? subjectId = null, short newPerDay = 20, short reviewPerDay = 200, DeckCounts? counts = null)
    {
        var deck = new Deck(name, description, subjectId, newPerDay, reviewPerDay);
        store.Add(deck);
        if (counts is { } c)
        {
            countsByDeck[deck.Id] = c;
        }

        return deck;
    }

    public Task<IReadOnlyList<Deck>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Deck>>(store.ToList());

    public Task<Deck?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(store.FirstOrDefault(d => d.Id == id));

    public Task<IReadOnlyDictionary<Guid, DeckCounts>> GetCountsByDeckAsync(DateTime nextLearningDayStartUtc, CancellationToken cancellationToken)
    {
        CountsQueryCount++;
        LastNextLearningDayStartUtc = nextLearningDayStartUtc;
        IReadOnlyDictionary<Guid, DeckCounts> result = new Dictionary<Guid, DeckCounts>(countsByDeck);
        return Task.FromResult(result);
    }

    public Task<DeckCounts> GetCountsAsync(Guid deckId, DateTime nextLearningDayStartUtc, CancellationToken cancellationToken)
    {
        CountsQueryCount++;
        LastNextLearningDayStartUtc = nextLearningDayStartUtc;
        return Task.FromResult(countsByDeck.GetValueOrDefault(deckId, DeckCounts.Empty));
    }

    public Task AddAsync(Deck deck, CancellationToken cancellationToken)
    {
        WriteCount++;
        store.Add(deck);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Deck deck, CancellationToken cancellationToken)
    {
        WriteCount++;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Deck deck, CancellationToken cancellationToken)
    {
        WriteCount++;
        store.Remove(deck);
        countsByDeck.Remove(deck.Id);
        return Task.CompletedTask;
    }
}

internal sealed class FakeSubjectLookup(params Guid[] existingIds) : ISubjectLookup
{
    private readonly HashSet<Guid> ids = [.. existingIds];

    public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) =>
        Task.FromResult(ids.Contains(subjectId));

    public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> subjectIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, SubjectRef>>(new Dictionary<Guid, SubjectRef>());
}

internal sealed class FakeCardsClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; } = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
}

internal sealed class FakeCardsOwnerSettings(string timeZone = "Asia/Ho_Chi_Minh") : IOwnerSettings
{
    public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new OwnerSettingsDto(null, timeZone, 60, 10));

    public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}

internal sealed class FakeCardRepository : ICardRepository
{
    private readonly List<Card> store = [];

    public IReadOnlyList<Card> All => store;

    public int WriteCount { get; private set; }

    public int BatchWriteCount { get; private set; }

    public string? LastLikePattern { get; private set; }

    public int LastPage { get; private set; }

    public int LastPageSize { get; private set; }

    public int FakeTotalCardCountOffset { get; set; }

    public Card Seed(Guid deckId, string front, string back, DateTime dueAtUtc)
    {
        var card = Card.CreateNew(deckId, front, back, dueAtUtc);
        store.Add(card);
        return card;
    }

    public Task<Card?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(store.FirstOrDefault(c => c.Id == id));

    public Task<int> CountAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult(store.Count + FakeTotalCardCountOffset);

    public Task<(IReadOnlyList<Card> Items, int TotalItems)> ListPageAsync(
        Guid deckId,
        string? escapedLikePattern,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        LastLikePattern = escapedLikePattern;
        LastPage = page;
        LastPageSize = pageSize;

        IEnumerable<Card> query = store.Where(c => c.DeckId == deckId);
        if (!string.IsNullOrEmpty(escapedLikePattern))
        {
            var inner = escapedLikePattern.StartsWith('%') && escapedLikePattern.EndsWith('%') && escapedLikePattern.Length >= 2
                ? escapedLikePattern[1..^1]
                : escapedLikePattern;
            var term = inner
                .Replace("\\%", "%", StringComparison.Ordinal)
                .Replace("\\_", "_", StringComparison.Ordinal)
                .Replace("\\\\", "\\", StringComparison.Ordinal);

            query = query.Where(c =>
                c.Front.Contains(term, StringComparison.OrdinalIgnoreCase)
                || c.Back.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        var ordered = query.OrderByDescending(c => c.Id).ToList();
        var items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult<(IReadOnlyList<Card> Items, int TotalItems)>((items, ordered.Count));
    }

    public Task<IReadOnlyList<string>> ListFrontsByDeckAsync(Guid deckId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>(
            store.Where(c => c.DeckId == deckId).Select(c => c.Front).ToList());

    public Task AddAsync(Card card, CancellationToken cancellationToken)
    {
        WriteCount++;
        store.Add(card);
        return Task.CompletedTask;
    }

    public Task AddRangeAsync(IReadOnlyCollection<Card> cards, CancellationToken cancellationToken)
    {
        WriteCount++;
        BatchWriteCount++;
        store.AddRange(cards);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Card card, CancellationToken cancellationToken)
    {
        WriteCount++;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Card card, CancellationToken cancellationToken)
    {
        WriteCount++;
        store.Remove(card);
        return Task.CompletedTask;
    }
}
