using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Plans;

/// <summary>Trang placeholder (S0-12). US-13 thay bang noi dung that.</summary>
[Route("plan")]
public sealed class PlansController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
