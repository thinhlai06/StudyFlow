using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

public sealed record CardDto(
    Guid Id,
    Guid DeckId,
    string Front,
    string Back,
    string State,
    decimal Ease,
    int IntervalDays,
    int Reps,
    int Lapses,
    DateTime DueAt)
{
    public static CardDto From(Card card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return new CardDto(
            card.Id,
            card.DeckId,
            card.Front,
            card.Back,
            card.State.ToString(),
            card.Ease,
            card.IntervalDays,
            card.Reps,
            card.Lapses,
            card.DueAt);
    }
}
