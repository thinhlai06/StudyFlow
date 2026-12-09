using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Cards;

/// <summary>
/// Cung cap tong so the theo tung mon cho module Subjects (US-04, US-21) ma khong tham chieu bang Subjects.
/// Global Query Filter tu dong loc theo chu so huu (R1).
/// </summary>
internal sealed class CardsSubjectUsageSource(AppDbContext db) : ISubjectUsageSource
{
    public SubjectUsageKind Kind => SubjectUsageKind.Cards;

    public async Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct)
    {
        var rows = await (
                from card in db.Set<Card>().AsNoTracking()
                join deck in db.Set<Deck>().AsNoTracking() on card.DeckId equals deck.Id
                where deck.SubjectId != null
                group card by deck.SubjectId!.Value
                into g
                select new { SubjectId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        return rows.ToDictionary(r => r.SubjectId, r => r.Count);
    }
}
