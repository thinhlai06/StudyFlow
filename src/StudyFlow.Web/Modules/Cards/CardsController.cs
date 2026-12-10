using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>Trang /the (US-21): danh sach bo the va thao tac tao, sua, xoa.</summary>
[Route("the")]
public sealed class CardsController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
