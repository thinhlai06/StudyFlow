using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>Trang placeholder (S0-12). US-05 thay bang noi dung that.</summary>
[Route("cai-dat")]
public sealed class SettingsController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
