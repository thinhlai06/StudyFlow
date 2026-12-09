using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Calendar;

namespace StudyFlow.Web.Modules.Calendar;

/// <summary>
/// /api/events (docs/api/paths/calendar.yaml). Mong: nhan EventInput, goi dung mot use case, tra ket qua.
/// Khong nhan ownerId o dau (R1); loi nghiep vu la ngoai le dung chung, ApiExceptionFilter chuyen thanh ProblemDetails (400, 404, 422).
/// </summary>
[ApiController]
[Route("api/events")]
public sealed class EventsApiController(
    GetEvent getEvent,
    CreateEvent createEvent,
    UpdateEvent updateEvent,
    DeleteEvent deleteEvent) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventDto>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await getEvent.HandleAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<EventDto>> Create([FromBody] EventInput input, CancellationToken cancellationToken)
    {
        var created = await createEvent.HandleAsync(input, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<EventDto>> Update(Guid id, [FromBody] EventInput input, CancellationToken cancellationToken) =>
        Ok(await updateEvent.HandleAsync(id, input, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await deleteEvent.HandleAsync(id, cancellationToken);
        return NoContent();
    }
}
