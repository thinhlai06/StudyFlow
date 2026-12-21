using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Cards;

/// <summary>
/// Truy van hang doi on, luot cham trong ngay hoc va luu Card + ReviewLog trong mot SaveChangesAsync.
/// Global Query Filter tu dong loc theo chu so huu (R1).
/// </summary>
internal sealed class ReviewLogRepository(AppDbContext db) : IReviewLogRepository
{
    public async Task<IReadOnlyList<Sm2DailyReviewEntry>> ListTodayEntriesByDeckAsync(
        Guid deckId,
        DateTime todayStartUtc,
        DateTime nextDayStartUtc,
        CancellationToken cancellationToken) =>
        await (
            from log in db.Set<ReviewLog>().AsNoTracking()
            join card in db.Set<Card>().AsNoTracking() on log.CardId equals card.Id
            where card.DeckId == deckId && log.ReviewedAt >= todayStartUtc && log.ReviewedAt < nextDayStartUtc
            select new Sm2DailyReviewEntry(log.CardId, log.IntervalBefore))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Sm2DailyReviewEntry>>> ListTodayEntriesByAllDecksAsync(
        DateTime todayStartUtc,
        DateTime nextDayStartUtc,
        CancellationToken cancellationToken)
    {
        var rows = await (
            from log in db.Set<ReviewLog>().AsNoTracking()
            join card in db.Set<Card>().AsNoTracking() on log.CardId equals card.Id
            where log.ReviewedAt >= todayStartUtc && log.ReviewedAt < nextDayStartUtc
            select new { card.DeckId, log.CardId, log.IntervalBefore })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.DeckId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<Sm2DailyReviewEntry>)g
                    .Select(r => new Sm2DailyReviewEntry(r.CardId, r.IntervalBefore))
                    .ToList());
    }

    public async Task<IReadOnlyList<Card>> ListDueCardsAsync(
        Guid deckId,
        DateTime nextLearningDayStartUtc,
        int take,
        CancellationToken cancellationToken) =>
        await db.Set<Card>()
            .AsNoTracking()
            .Where(c => c.DeckId == deckId && c.State != CardState.New && c.DueAt < nextLearningDayStartUtc)
            .OrderBy(c => c.State == CardState.Learning ? 0 : 1)
            .ThenBy(c => c.DueAt)
            .ThenBy(c => c.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Card>> ListNewCardsAsync(
        Guid deckId,
        int take,
        CancellationToken cancellationToken) =>
        await db.Set<Card>()
            .AsNoTracking()
            .Where(c => c.DeckId == deckId && c.State == CardState.New)
            .OrderBy(c => c.CreatedAt)
            .ThenBy(c => c.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DateTime>> ListReviewedAtUtcAsync(CancellationToken cancellationToken) =>
        await db.Set<ReviewLog>()
            .AsNoTracking()
            .Select(l => l.ReviewedAt)
            .ToListAsync(cancellationToken);

    public async Task SaveReviewAsync(Card card, ReviewLog log, CancellationToken cancellationToken)
    {
        db.Set<ReviewLog>().Add(log);
        await db.SaveChangesAsync(cancellationToken);
    }
}
