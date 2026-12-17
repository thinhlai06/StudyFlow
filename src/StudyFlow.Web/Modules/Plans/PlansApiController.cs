using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Plans;

namespace StudyFlow.Web.Modules.Plans;

[ApiController]
[Route("api/plans")]
public sealed class PlansApiController(
    ListPlans listPlans,
    GetPlan getPlan,
    CreatePlan createPlan,
    UpdatePlan updatePlan,
    DeletePlan deletePlan) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true)]
    public Task<IReadOnlyList<PlanDto>> List(CancellationToken ct) => listPlans.HandleAsync(ct);

    [HttpGet("{id:guid}")]
    public Task<PlanDto> Get(Guid id, CancellationToken ct) => getPlan.HandleAsync(id, ct);

    [HttpPost]
    public async Task<ActionResult<PlanDto>> Create(PlanInput input, CancellationToken ct)
    {
        var created = await createPlan.HandleAsync(input, ct);
        return Created($"{Request.PathBase}{Request.Path}/{created.Id}", created);
    }

    [HttpPut("{id:guid}")]
    public Task<PlanDto> Update(Guid id, PlanInput input, CancellationToken ct) =>
        updatePlan.HandleAsync(id, input, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, [FromQuery] string? tasks, CancellationToken ct)
    {
        await deletePlan.HandleAsync(id, tasks, ct);
        return NoContent();
    }
}
