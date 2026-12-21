using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards.Ports;

/// <summary>Truy van hang doi on, dem luot da hoc trong ngay va luu luot cham nguyen tu (Global Query Filter, R1).</summary>
public interface IReviewLogRepository
{
    Task<IReadOnlyList<Sm2DailyReviewEntry>> ListTodayEntriesByDeckAsync(
        Guid deckId,
        DateTime todayStartUtc,
        DateTime nextDayStartUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Sm2DailyReviewEntry>>> ListTodayEntriesByAllDecksAsync(
        DateTime todayStartUtc,
        DateTime nextDayStartUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Card>> ListDueCardsAsync(
        Guid deckId,
        DateTime nextLearningDayStartUtc,
        int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Card>> ListNewCardsAsync(
        Guid deckId,
        int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<DateTime>> ListReviewedAtUtcAsync(CancellationToken cancellationToken);

    Task SaveReviewAsync(Card card, ReviewLog log, CancellationToken cancellationToken);
}
