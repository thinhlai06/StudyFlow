using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Tasks;

namespace StudyFlow.Web.Modules.Tasks;

[ApiController]
[Route("api/task-lists")]
public sealed class TaskListsApiController(TaskLists taskLists) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public async Task<IReadOnlyList<TaskListDto>> List(CancellationToken ct) => await taskLists.ListAsync(ct);

    [HttpPost]
    public async Task<ActionResult<TaskListDto>> Create(TaskListInput input, CancellationToken ct)
    {
        var created = await taskLists.CreateAsync(input, ct);
        return Created($"{Request.PathBase}{Request.Path}/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    public async Task<TaskListDto> Update(Guid id, TaskListUpdate input, CancellationToken ct) =>
        await taskLists.UpdateAsync(id, input, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await taskLists.DeleteAsync(id, ct);
        return NoContent();
    }
}
