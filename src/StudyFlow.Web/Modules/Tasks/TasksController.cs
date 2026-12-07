using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Tasks;

/// <summary>Trang placeholder (S0-12). US-17 thay bang noi dung that.</summary>
[Route("viec")]
public sealed class TasksController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
