using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Focus;

/// <summary>Trang placeholder (S0-12). US-28 thay bang noi dung that.</summary>
[Route("tap-trung")]
public sealed class FocusController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
