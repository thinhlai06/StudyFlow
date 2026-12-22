using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Tasks;

namespace StudyFlow.Web.Modules.Tasks;

[ApiController]
[Route("api/tasks")]
public sealed class StudyTasksApiController(StudyTasks tasks) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public Task<StudyTaskPage> List(CancellationToken ct, Guid? listId = null, Guid? planId = null,
        bool includeCompleted = true, int page = 1, int pageSize = 50) =>
        tasks.ListAsync(listId, planId, includeCompleted, page, pageSize, ct);

    [HttpGet("open")]
    [ResponseCache(NoStore = true)]
    public Task<IReadOnlyList<OpenTaskOptionDto>> ListOpen(CancellationToken ct, Guid? subjectId = null, int limit = 100) =>
        tasks.ListOpenAsync(subjectId, limit, ct);

    [HttpGet("{id:guid}")]
    public Task<StudyTaskDto> Get(Guid id, CancellationToken ct) => tasks.GetAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<StudyTaskDto>> Create(StudyTaskInput input, CancellationToken ct)
    {
        var task = await tasks.CreateAsync(input, ct);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpPut("{id:guid}")]
    public Task<StudyTaskDto> Update(Guid id, StudyTaskInput input, CancellationToken ct) =>
        tasks.UpdateAsync(id, input, ct);

    [HttpPatch("{id:guid}/toggle")]
    public Task<StudyTaskDto> Toggle(Guid id, CancellationToken ct) => tasks.ToggleAsync(id, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await tasks.DeleteAsync(id, ct);
        return NoContent();
    }
}
