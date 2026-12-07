using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Today;

/// <summary>Trang placeholder (S0-12). US-36 thay bang noi dung that.</summary>
[Route("")]
public sealed class TodayController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
