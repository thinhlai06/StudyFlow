using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Nhap the hang loat trong mot lan luu nguyen tu; kiem tra tran 5.000 the cua khong gian (R9).</summary>
public sealed class ImportCards(IDeckRepository decks, ICardRepository cards, IClock clock)
{
    public async Task<ImportResultDto> HandleAsync(
        Guid deckId,
        CardImportInput input,
        CancellationToken cancellationToken)
    {
        _ = await decks.FindAsync(deckId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var (text, separator, duplicates) = CardImportRules.ValidateRequest(input);
        var existingFronts = await cards.ListFrontsByDeckAsync(deckId, cancellationToken);
        var parsed = CardImportRules.ParseAndCheckRecordLimit(text, separator, existingFronts);

        var rowsToInsert = duplicates == DuplicatePolicy.AddAnyway
            ? parsed.ValidRows
            : parsed.ValidRows.Where(r => !r.IsDuplicate).ToList();

        var existingTotal = await cards.CountAllAsync(cancellationToken);
        if (existingTotal + rowsToInsert.Count > CardRules.MaxCardsPerOwner)
        {
            throw new LimitExceededException("Đã đạt tối đa 5.000 thẻ. Hãy xóa bớt thẻ không cần.");
        }

        if (rowsToInsert.Count > 0)
        {
            var nowUtc = clock.UtcNow;
            var entities = rowsToInsert
                .Select(r => Card.CreateNew(deckId, r.Front, r.Back, nowUtc))
                .ToList();
            await cards.AddRangeAsync(entities, cancellationToken);
        }

        var skippedDuplicates = duplicates == DuplicatePolicy.Skip ? parsed.DuplicateCount : 0;
        var skippedTotal = parsed.TotalErrorCount + skippedDuplicates;

        return new ImportResultDto(rowsToInsert.Count, skippedTotal);
    }
}
