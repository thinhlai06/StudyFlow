using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Subjects;

/// <summary>Trang placeholder (S0-12). US-04 thay bang noi dung that.</summary>
[Route("mon-hoc")]
public sealed class SubjectsController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
