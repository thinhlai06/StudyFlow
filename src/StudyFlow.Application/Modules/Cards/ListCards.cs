using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Liet ke the trong mot bo theo trang, ho tro tim kiem ILIKE co thoat ky tu dac biet.</summary>
public sealed class ListCards(IDeckRepository decks, ICardRepository cards)
{
    public async Task<CardPageDto> HandleAsync(
        Guid deckId,
        string? q = null,
        int page = 1,
        int pageSize = CardRules.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        _ = await decks.FindAsync(deckId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bộ thẻ.");

        var errors = new Dictionary<string, string[]>();
        var trimmedQuery = q?.Trim();

        if (trimmedQuery is { Length: > CardRules.SearchQueryMaxLength })
        {
            errors["q"] = [$"Từ khóa tìm kiếm tối đa {CardRules.SearchQueryMaxLength} ký tự."];
        }

        if (page < 1)
        {
            errors["page"] = ["Số trang phải từ 1 trở lên."];
        }

        if (pageSize is < 1 or > CardRules.MaxPageSize)
        {
            errors["pageSize"] = [$"Số phần tử mỗi trang phải từ 1 đến {CardRules.MaxPageSize}."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        var likePattern = string.IsNullOrEmpty(trimmedQuery) ? null : LikePattern.Contains(trimmedQuery);
        var (items, totalItems) = await cards.ListPageAsync(deckId, likePattern, page, pageSize, cancellationToken);

        return new CardPageDto(
            items.Select(CardDto.From).ToList(),
            page,
            pageSize,
            totalItems);
    }
}
