using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Cham mot the theo SM-2, ghi lich su ReviewLog va cap nhat the trong mot lan luu (US-24b AC 4, 5).</summary>
public sealed class AnswerCard(
    ICardRepository cards,
    IReviewLogRepository reviewLogs,
    IClock clock,
    IOwnerSettings ownerSettings)
{
    public async Task<AnswerResultDto> HandleAsync(AnswerCardInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string[]>();
        if (input.CardId == Guid.Empty)
        {
            errors["cardId"] = ["Cần chọn thẻ để chấm."];
        }

        var grade = (ReviewGrade)input.Grade;
        if (!Enum.IsDefined(grade))
        {
            errors["grade"] = ["Mức chấm phải từ 1 (Again) đến 4 (Easy)."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        var card = await cards.FindAsync(input.CardId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thẻ.");

        var (zone, _, _) = await DeckRules.GetLearningDayBoundsAsync(clock, ownerSettings, cancellationToken);
        var nowUtc = clock.UtcNow;
        var intervalBefore = card.IntervalDays;
        var sm2Result = Sm2Scheduler.Review(card.ToSm2State(), grade, nowUtc, zone);

        card.ApplyReview(sm2Result);
        var log = new ReviewLog(card.Id, grade, nowUtc, intervalBefore, sm2Result.IntervalDays);
        await reviewLogs.SaveReviewAsync(card, log, cancellationToken);

        var updatedIntervals = IntervalPreviewDto.From(Sm2Scheduler.PreviewIntervals(card.ToSm2State()));
        return new AnswerResultDto(CardDto.From(card), sm2Result.Requeue, updatedIntervals);
    }
}
