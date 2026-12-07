using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

public sealed class ReviewLog : BaseEntity
{
    private ReviewLog()
    {
    }

    public ReviewLog(Guid cardId, ReviewGrade grade, DateTime reviewedAt, int intervalBefore, int intervalAfter)
    {
        CardId = cardId;
        Grade = grade;
        ReviewedAt = reviewedAt;
        IntervalBefore = intervalBefore;
        IntervalAfter = intervalAfter;
    }

    public Guid CardId { get; private set; }

    public ReviewGrade Grade { get; private set; }

    public DateTime ReviewedAt { get; private set; }

    public int IntervalBefore { get; private set; }

    public int IntervalAfter { get; private set; }
}
