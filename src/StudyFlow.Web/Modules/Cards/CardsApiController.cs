using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>
/// /api/decks/{deckId}/cards va /api/cards/{id} (docs/api/paths/cards.yaml).
/// Mong: nhan DTO/query, goi dung mot use case, tra ket qua. Loi nghiep vu do ApiExceptionFilter chuyen thanh ProblemDetails.
/// </summary>
[ApiController]
public sealed class CardsApiController(
    ListCards listCards,
    GetCard getCard,
    CreateCard createCard,
    UpdateCard updateCard,
    DeleteCard deleteCard) : ControllerBase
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
}
