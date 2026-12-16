using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Music;

namespace StudyFlow.Web.Modules.Music;

[ApiController]
[Route("api/music")]
public sealed class MusicApiController(MusicLibrary music) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public Task<IReadOnlyList<MusicItemDto>> List(CancellationToken ct) => music.ListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<MusicItemDto>> Add(AddMusicRequest input, CancellationToken ct)
    {
        var result = await music.AddAsync(input.Url, input.Title, ct);
        if (result.UsedFallbackTitle)
            Response.Headers["X-StudyFlow-Title-Fallback"] = "true";

        return Created($"{Request.PathBase}{Request.Path}/{result.Item.Id}", result.Item);
    }

    [HttpPut("{id:guid}")]
    public Task<MusicItemDto> Rename(Guid id, RenameMusicRequest input, CancellationToken ct) =>
        music.RenameAsync(id, input.Title, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await music.DeleteAsync(id, ct);
        return NoContent();
    }
}

public sealed record AddMusicRequest(string? Url, string? Title);
public sealed record RenameMusicRequest(string? Title);
