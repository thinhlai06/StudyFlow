using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Cards;

/// <summary>
/// Doc va ghi bang Cards; tim kiem bang EF.Functions.ILike (khong SQL tho).
/// Global Query Filter tu dong loc theo chu so huu (R1).
/// </summary>
internal sealed class CardRepository(AppDbContext db) : ICardRepository
{
    public async Task<Card?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<Card>().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<int> CountAllAsync(CancellationToken cancellationToken) =>
        await db.Set<Card>().CountAsync(cancellationToken);

    public async Task<(IReadOnlyList<Card> Items, int TotalItems)> ListPageAsync(
        Guid deckId,
        string? escapedLikePattern,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = db.Set<Card>()
            .AsNoTracking()
            .Where(c => c.DeckId == deckId);

        if (!string.IsNullOrEmpty(escapedLikePattern))
        {
            query = query.Where(c =>
                EF.Functions.ILike(c.Front, escapedLikePattern, "\\")
                || EF.Functions.ILike(c.Back, escapedLikePattern, "\\"));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(c => c.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalItems);
    }

    public async Task<IReadOnlyList<string>> ListFrontsByDeckAsync(
        Guid deckId,
        CancellationToken cancellationToken) =>
        await db.Set<Card>()
            .AsNoTracking()
            .Where(c => c.DeckId == deckId)
            .Select(c => c.Front)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Card card, CancellationToken cancellationToken)
    {
        db.Set<Card>().Add(card);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddRangeAsync(IReadOnlyCollection<Card> cards, CancellationToken cancellationToken)
    {
        db.Set<Card>().AddRange(cards);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Card card, CancellationToken cancellationToken) =>
        await db.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(Card card, CancellationToken cancellationToken)
    {
        db.Set<Card>().Remove(card);
        await db.SaveChangesAsync(cancellationToken);
    }
}
