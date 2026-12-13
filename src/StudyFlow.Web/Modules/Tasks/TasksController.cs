using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Tasks;

[Route("viec")]
public sealed class TasksController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();
}
