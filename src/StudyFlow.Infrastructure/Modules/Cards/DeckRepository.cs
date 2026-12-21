using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Cards;

/// <summary>
/// Doc va ghi bang Decks, dong thoi tinh so lieu bang mot truy van gom nhom tren Cards.
/// Global Query Filter tu dong loc theo chu so huu (R1).
/// </summary>
internal sealed class DeckRepository(AppDbContext db) : IDeckRepository
{
    public async Task<IReadOnlyList<Deck>> ListAsync(CancellationToken cancellationToken) =>
        await db.Set<Deck>().AsNoTracking().ToListAsync(cancellationToken);

    public async Task<Deck?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<Deck>().FirstOrDefaultAsync(d => d.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, DeckCounts>> GetCountsByDeckAsync(
        DateTime nextLearningDayStartUtc,
        CancellationToken cancellationToken)
    {
        var rows = await db.Set<Card>()
            .AsNoTracking()
            .GroupBy(c => c.DeckId)
            .Select(g => new
            {
                DeckId = g.Key,
                New = g.Count(c => c.State == CardState.New),
                Learning = g.Count(c => c.State != CardState.New && c.IntervalDays < CardRules.MatureIntervalDays),
                Mature = g.Count(c => c.State != CardState.New && c.IntervalDays >= CardRules.MatureIntervalDays),
                Due = g.Count(c => c.State != CardState.New && c.DueAt < nextLearningDayStartUtc),
                LearningDue = g.Count(c => c.State == CardState.Learning && c.DueAt < nextLearningDayStartUtc),
            })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(
            r => r.DeckId,
            r => new DeckCounts(r.New, r.Learning, r.Mature, r.Due, r.LearningDue));
    }

    public async Task<DeckCounts> GetCountsAsync(
        Guid deckId,
        DateTime nextLearningDayStartUtc,
        CancellationToken cancellationToken)
    {
        var row = await db.Set<Card>()
            .AsNoTracking()
            .Where(c => c.DeckId == deckId)
            .GroupBy(c => c.DeckId)
            .Select(g => new
            {
                New = g.Count(c => c.State == CardState.New),
                Learning = g.Count(c => c.State != CardState.New && c.IntervalDays < CardRules.MatureIntervalDays),
                Mature = g.Count(c => c.State != CardState.New && c.IntervalDays >= CardRules.MatureIntervalDays),
                Due = g.Count(c => c.State != CardState.New && c.DueAt < nextLearningDayStartUtc),
                LearningDue = g.Count(c => c.State == CardState.Learning && c.DueAt < nextLearningDayStartUtc),
            })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? DeckCounts.Empty
            : new DeckCounts(row.New, row.Learning, row.Mature, row.Due, row.LearningDue);
    }

    public async Task AddAsync(Deck deck, CancellationToken cancellationToken)
    {
        db.Set<Deck>().Add(deck);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Deck deck, CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(Deck deck, CancellationToken cancellationToken)
    {
        db.Set<Deck>().Remove(deck);
        await db.SaveChangesAsync(cancellationToken);
    }
}
