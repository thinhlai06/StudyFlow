using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>
/// /api/decks (docs/api/paths/cards.yaml). Mong: nhan DTO, goi dung mot use case, tra ket qua.
/// Khong nhan ownerId o dau (R1); loi nghiep vu nem ngoai le dung chung de ApiExceptionFilter chuyen thanh ProblemDetails.
/// </summary>
[ApiController]
[Route("api/decks")]
public sealed class DecksApiController(
    ListDecks listDecks,
    GetDeck getDeck,
    CreateDeck createDeck,
    UpdateDeck updateDeck,
    DeleteDeck deleteDeck) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeckDto>>> List(CancellationToken cancellationToken) =>
        Ok(await listDecks.HandleAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DeckDto>> Get(Guid id, CancellationToken cancellationToken) =>
        await getDeck.HandleAsync(id, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<DeckDto>> Create([FromBody] DeckInput input, CancellationToken cancellationToken)
    {
        var created = await createDeck.HandleAsync(input, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DeckDto>> Update(Guid id, [FromBody] DeckInput input, CancellationToken cancellationToken) =>
        await updateDeck.HandleAsync(id, input, cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await deleteDeck.HandleAsync(id, cancellationToken);
        return NoContent();
    }
}
