using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>GET va PATCH /api/settings (docs/api/paths/platform.yaml). Khong nhan ownerId o dau (R1); chu so huu chi tu ICurrentOwner.</summary>
[ApiController]
[Route("api/settings")]
public sealed class SettingsApiController(IOwnerSettings settings) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<OwnerSettingsDto>> Get(CancellationToken cancellationToken) =>
        await settings.GetAsync(cancellationToken);

    /// <summary>Chi truong co trong body duoc doi. Chi doc duoc application/json (khac thi 415), la lop chan CSRF cua spec.</summary>
    [HttpPatch]
    public async Task<ActionResult<OwnerSettingsDto>> Patch([FromBody] JsonElement body, CancellationToken cancellationToken) =>
        await settings.UpdateAsync(SettingsPatchReader.Read(body), cancellationToken);
}
