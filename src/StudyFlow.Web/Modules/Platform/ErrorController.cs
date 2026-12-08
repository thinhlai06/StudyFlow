using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Platform;

public sealed record ErrorViewModel(int StatusCode, string TraceId);

/// <summary>Trang loi than thien (docs/ux/ui-ux-spec.md, "Trang thai toan cuc"): 404 co nut ve Hom nay, 500 co ma tra cuu.</summary>
[Route("loi")]
[SkipOwnerResolution]
public sealed class ErrorController : Controller
{
    [HttpGet("{code:int}")]
    [HttpPost("{code:int}")]
    public IActionResult Index(int code)
    {
        var status = code is >= 400 and <= 599 ? code : StatusCodes.Status500InternalServerError;
        Response.StatusCode = status;
        var model = new ErrorViewModel(status, Activity.Current?.Id ?? HttpContext.TraceIdentifier);

        return status == StatusCodes.Status404NotFound ? View("NotFound", model) : View("ServerError", model);
    }
}
