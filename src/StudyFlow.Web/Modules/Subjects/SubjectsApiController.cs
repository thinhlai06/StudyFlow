using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Subjects;

namespace StudyFlow.Web.Modules.Subjects;

/// <summary>
/// /api/subjects (docs/api/paths/subjects.yaml). Mong: nhan DTO, goi dung mot use case, tra ket qua. Khong nhan ownerId o dau (R1);
/// loi nghiep vu la ngoai le dung chung, ApiExceptionFilter chuyen thanh ProblemDetails (400, 404, 409).
/// </summary>
[ApiController]
[Route("api/subjects")]
public sealed class SubjectsApiController(
    ListSubjects listSubjects,
    GetSubject getSubject,
    CreateSubject createSubject,
    UpdateSubject updateSubject,
    DeleteSubject deleteSubject) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SubjectDto>>> List(CancellationToken cancellationToken) =>
        Ok(await listSubjects.HandleAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SubjectDto>> Get(Guid id, CancellationToken cancellationToken) =>
        await getSubject.HandleAsync(id, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<SubjectDto>> Create([FromBody] SubjectInput input, CancellationToken cancellationToken)
    {
        var created = await createSubject.HandleAsync(input, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SubjectDto>> Update(Guid id, [FromBody] SubjectInput input, CancellationToken cancellationToken) =>
        await updateSubject.HandleAsync(id, input, cancellationToken);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await deleteSubject.HandleAsync(id, cancellationToken);
        return NoContent();
    }
}
