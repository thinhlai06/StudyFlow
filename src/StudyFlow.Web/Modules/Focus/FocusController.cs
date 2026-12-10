using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Focus;

/// <summary>Serves the Pomodoro page. The timer runs in the browser.</summary>
[Route("tap-trung")]
public sealed class FocusController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
