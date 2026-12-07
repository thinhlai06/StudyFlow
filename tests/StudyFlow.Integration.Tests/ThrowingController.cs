using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Integration.Tests;

/// <summary>Chi dung de kiem tra trang loi 500: duoc nap vao app test bang AddApplicationPart.</summary>
[ApiController]
[Route("test-throw")]
public sealed class ThrowingController : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => throw new InvalidOperationException("boom-secret-detail");
}
