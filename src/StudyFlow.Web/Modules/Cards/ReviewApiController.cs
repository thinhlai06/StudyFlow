using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Cards;

namespace StudyFlow.Web.Modules.Cards;

/// <summary>
/// /api/review/queue, /api/review/answers, /api/review/sessions, /api/review/heatmap (docs/api/paths/review.yaml).
/// </summary>
[ApiController]
public sealed class ReviewApiController(
    GetReviewQueueQuery getReviewQueue,
    AnswerCard answerCard,
    CompleteReviewSession completeReviewSession,
    GetReviewHeatmapQuery getReviewHeatmap) : ControllerBase
{
    [HttpGet("api/review/queue")]
    public async Task<ActionResult<ReviewQueueDto>> GetQueue(
        [FromQuery] Guid? deckId = null,
        CancellationToken cancellationToken = default) =>
        Ok(await getReviewQueue.HandleAsync(deckId, cancellationToken));

    [HttpPost("api/review/answers")]
    public async Task<ActionResult<AnswerResultDto>> Answer(
        [FromBody] AnswerCardInput input,
        CancellationToken cancellationToken) =>
        Ok(await answerCard.HandleAsync(input, cancellationToken));

    [HttpPost("api/review/sessions")]
    public async Task<IActionResult> CompleteSession(
        [FromBody] CompleteReviewSessionInput input,
        CancellationToken cancellationToken)
    {
        await completeReviewSession.HandleAsync(input, cancellationToken);
        return NoContent();
    }

    [HttpGet("api/review/heatmap")]
    public async Task<ActionResult<ReviewHeatmapDto>> GetHeatmap(
        [FromQuery] int? year = null,
        CancellationToken cancellationToken = default) =>
        Ok(await getReviewHeatmap.HandleAsync(year, cancellationToken));
}
