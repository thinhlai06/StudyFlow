using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>
/// /api/decks/{deckId}/cards, /api/cards/{id} va nhap hang loat (docs/api/paths/cards.yaml).
/// Mong: nhan DTO/query, goi dung mot use case, tra ket qua. Loi nghiep vu do ApiExceptionFilter chuyen thanh ProblemDetails.
/// </summary>
[ApiController]
public sealed class CardsApiController(
    ListCards listCards,
    GetCard getCard,
    CreateCard createCard,
    UpdateCard updateCard,
    DeleteCard deleteCard,
    PreviewCardImport previewCardImport,
    ImportCards importCards) : ControllerBase
{
    [HttpGet("api/decks/{deckId:guid}/cards")]
    public async Task<ActionResult<CardPageDto>> List(
        Guid deckId,
        [FromQuery] string? q = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = CardRules.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        Ok(await listCards.HandleAsync(deckId, q, page, pageSize, cancellationToken));

    [HttpGet("api/cards/{id:guid}")]
    public async Task<ActionResult<CardDto>> Get(Guid id, CancellationToken cancellationToken) =>
        await getCard.HandleAsync(id, cancellationToken);

    [HttpPost("api/decks/{deckId:guid}/cards")]
    public async Task<ActionResult<CardDto>> Create(
        Guid deckId,
        [FromBody] CardInput input,
        CancellationToken cancellationToken)
    {
        var created = await createCard.HandleAsync(deckId, input, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("api/cards/{id:guid}")]
    public async Task<ActionResult<CardDto>> Update(
        Guid id,
        [FromBody] CardInput input,
        CancellationToken cancellationToken) =>
        await updateCard.HandleAsync(id, input, cancellationToken);

    [HttpDelete("api/cards/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await deleteCard.HandleAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("api/decks/{deckId:guid}/cards/import/preview")]
    public async Task<ActionResult<ImportPreviewDto>> PreviewImport(
        Guid deckId,
        [FromBody] CardImportRequest request,
        CancellationToken cancellationToken) =>
        await previewCardImport.HandleAsync(deckId, ToInput(request), cancellationToken);

    [HttpPost("api/decks/{deckId:guid}/cards/import")]
    public async Task<ActionResult<ImportResultDto>> Import(
        Guid deckId,
        [FromBody] CardImportRequest request,
        CancellationToken cancellationToken) =>
        await importCards.HandleAsync(deckId, ToInput(request), cancellationToken);

    private static CardImportInput ToInput(CardImportRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        ImportSeparator separator = default;
        switch (request.Separator)
        {
            case "Tab":
                separator = ImportSeparator.Tab;
                break;
            case "Comma":
                separator = ImportSeparator.Comma;
                break;
            case "DashSpaced":
                separator = ImportSeparator.DashSpaced;
                break;
            default:
                errors["separator"] = ["Dấu phân tách phải là Tab, Comma hoặc DashSpaced."];
                break;
        }

        DuplicatePolicy duplicates = DuplicatePolicy.Skip;
        switch (request.Duplicates)
        {
            case null:
            case "":
            case "Skip":
                duplicates = DuplicatePolicy.Skip;
                break;
            case "AddAnyway":
                duplicates = DuplicatePolicy.AddAnyway;
                break;
            default:
                errors["duplicates"] = ["Chính sách trùng phải là Skip hoặc AddAnyway."];
                break;
        }

        if (request.Text is null)
        {
            errors["text"] = ["Cần có nội dung văn bản để nhập."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return new CardImportInput(request.Text, separator, duplicates);
    }

    public sealed record CardImportRequest(string? Text, string? Separator, string? Duplicates);
}
