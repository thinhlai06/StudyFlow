using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>Trang /the (US-21), /the/{id} (US-22) va /the/{id}/on (US-24b).</summary>
[Route("the")]
public sealed class CardsController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

    [HttpGet("on")]
    public async Task<IActionResult> ReviewEntry(
        [FromServices] GetDueCardsSummary dueSummary,
        CancellationToken cancellationToken)
    {
        var summary = await dueSummary.HandleAsync(cancellationToken);
        return Redirect(summary.Decks.Count == 0 ? "/the" : $"/the/{summary.Decks[0].DeckId}/on");
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Deck(
        Guid id,
        [FromServices] GetDeck getDeck,
        CancellationToken cancellationToken)
    {
        try
        {
            var deck = await getDeck.HandleAsync(id, cancellationToken);
            return View(deck);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("{id:guid}/on")]
    public async Task<IActionResult> Review(
        Guid id,
        [FromServices] GetDeck getDeck,
        CancellationToken cancellationToken)
    {
        try
        {
            var deck = await getDeck.HandleAsync(id, cancellationToken);
            return View(deck);
        }
        catch (NotFoundException)
        {
            return NotFound();
        }
    }
}
