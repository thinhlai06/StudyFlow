namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Du lieu toi thieu cua mot the de tinh so lieu bo the khong can truy cap DB.</summary>
public readonly record struct CardCountSnapshot(CardState State, int IntervalDays, DateTime DueAt);

/// <summary>
/// So lieu bon chi so cua mot bo the (US-21): Moi, Dang hoc, Thuoc va Den han hom nay,
/// kem phan tach LearningDue de tinh hang doi hom nay kieu Anki (US-41).
/// Moi + Dang hoc + Thuoc luon bang tong so the cua bo; the Moi khong tinh vao Den han.
/// </summary>
public readonly record struct DeckCounts(int New, int Learning, int Mature, int Due, int LearningDue = 0)
{
    public static DeckCounts Empty { get; } = new(0, 0, 0, 0, 0);

    public int Total => New + Learning + Mature;

    public int ReviewDue => Math.Max(0, Due - LearningDue);

    /// <summary>
    /// Tinh so lieu tu danh sach the va moc 00:00 UTC cua ngay hoc ke tiep (<see cref="SharedKernel.LearningDay.StartUtc"/>).
    /// The den han khi da hoc (<see cref="CardState.New"/> bi loai) va <c>DueAt &lt; nextLearningDayStartUtc</c>.
    /// </summary>
    public static DeckCounts From(IEnumerable<CardCountSnapshot> cards, DateTime nextLearningDayStartUtc)
    {
        ArgumentNullException.ThrowIfNull(cards);
        if (nextLearningDayStartUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Moc ngay ke tiep phai la UTC (DateTimeKind.Utc).", nameof(nextLearningDayStartUtc));
        }

        var @new = 0;
        var learning = 0;
        var mature = 0;
        var due = 0;
        var learningDue = 0;

        foreach (var card in cards)
        {
            if (card.State == CardState.New)
            {
                @new++;
                continue;
            }

            if (card.IntervalDays >= CardRules.MatureIntervalDays)
            {
                mature++;
            }
            else
            {
                learning++;
            }

            if (card.DueAt < nextLearningDayStartUtc)
            {
                due++;
                if (card.State == CardState.Learning)
                {
                    learningDue++;
                }
            }
        }

        return new DeckCounts(@new, learning, mature, due, learningDue);
    }
}
