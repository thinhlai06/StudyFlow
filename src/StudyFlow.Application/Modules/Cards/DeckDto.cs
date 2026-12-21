using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

public sealed record DeckCountsDto(int New, int Learning, int Mature, int Due)
{
    public static DeckCountsDto From(DeckCounts counts) =>
        new(counts.New, counts.Learning, counts.Mature, counts.Due);
}

public sealed record DeckTodayQueueDto(int New, int Learn, int Due)
{
    public static DeckTodayQueueDto Empty { get; } = new(0, 0, 0);

    public static DeckTodayQueueDto From(DeckTodayCounts counts) =>
        new(counts.New, counts.Learn, counts.Due);
}

public sealed record DeckDto(
    Guid Id,
    string Name,
    string? Description,
    Guid? SubjectId,
    int NewPerDay,
    int ReviewPerDay,
    DeckCountsDto Counts,
    DeckTodayQueueDto TodayQueue)
{
    public static DeckDto From(Deck deck, DeckCounts counts, DeckTodayCounts todayQueue)
    {
        ArgumentNullException.ThrowIfNull(deck);
        return new DeckDto(
            deck.Id,
            deck.Name,
            deck.Description,
            deck.SubjectId,
            deck.NewPerDay,
            deck.ReviewPerDay,
            DeckCountsDto.From(counts),
            DeckTodayQueueDto.From(todayQueue));
    }

    public static DeckDto From(Deck deck, DeckCounts counts) =>
        From(deck, counts, DeckTodayCounts.Empty);
}
