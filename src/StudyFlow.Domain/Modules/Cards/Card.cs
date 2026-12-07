using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

public sealed class Card : BaseEntity
{
    public const decimal InitialEase = 2.50m;

    private Card()
    {
    }

    public Card(Guid deckId, string front, string back, DateTime dueAt)
    {
        DeckId = deckId;
        Front = front;
        Back = back;
        DueAt = dueAt;
    }

    public Guid DeckId { get; private set; }

    public string Front { get; private set; } = string.Empty;

    public string Back { get; private set; } = string.Empty;

    public CardState State { get; private set; } = CardState.New;

    /// <summary>He so de (SM-2), toi thieu 1.30 (R6).</summary>
    public decimal Ease { get; private set; } = InitialEase;

    public int IntervalDays { get; private set; }

    public int Reps { get; private set; }

    public int Lapses { get; private set; }

    /// <summary>The moi: thoi diem tao.</summary>
    public DateTime DueAt { get; private set; }
}
