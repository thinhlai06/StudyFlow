using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Calendar;

/// <summary>Trang placeholder (S0-12). US-11 thay bang noi dung that.</summary>
[Route("lich")]
public sealed class CalendarController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
