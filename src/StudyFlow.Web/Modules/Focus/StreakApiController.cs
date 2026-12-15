using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Focus;

namespace StudyFlow.Web.Modules.Focus;

[ApiController]
[Route("api/streak")]
public sealed class StreakApiController(GetStreak getStreak) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<StreakDto>> Get(CancellationToken cancellationToken)
    {
        var overview = await getStreak.ExecuteAsync(cancellationToken);
        return Ok(overview.Streak);
    }
}
