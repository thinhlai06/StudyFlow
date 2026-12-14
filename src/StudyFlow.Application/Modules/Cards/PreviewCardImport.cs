using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Phan tich van ban nhap hang loat, bao so hop le, trung va loi dong; khong ghi DB (US-23 AC 2, 7, 10).</summary>
public sealed class PreviewCardImport(IDeckRepository decks, ICardRepository cards)
{
    public async Task<ImportPreviewDto> HandleAsync(
        Guid deckId,
        CardImportInput input,
        CancellationToken cancellationToken)
    {
        _ = await decks.FindAsync(deckId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var (text, separator, _) = CardImportRules.ValidateRequest(input);
        var existingFronts = await cards.ListFrontsByDeckAsync(deckId, cancellationToken);
        var parsed = CardImportRules.ParseAndCheckRecordLimit(text, separator, existingFronts);

        var validCount = parsed.ValidRows.Count - parsed.DuplicateCount;
        var errorDtos = parsed.Errors
            .Select(e => new ImportLineErrorDto(e.Line, e.Message))
            .ToList();

        return new ImportPreviewDto(validCount, parsed.DuplicateCount, errorDtos);
    }
}
