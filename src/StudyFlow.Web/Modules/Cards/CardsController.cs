using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>Trang /the (US-21) va /the/{id} (US-22).</summary>
[Route("the")]
public sealed class CardsController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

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
}
