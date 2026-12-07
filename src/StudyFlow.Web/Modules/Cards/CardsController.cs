using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>Trang placeholder (S0-12). US-21 thay bang noi dung that.</summary>
[Route("the")]
public sealed class CardsController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
