using StudyFlow.Application.Modules.Cards.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Cards;

public sealed record ReviewHeatmapDayDto(DateOnly Date, int Count, int Level)
{
    public static ReviewHeatmapDayDto From(ReviewHeatmapDay day) =>
        new(day.Date, day.Count, day.Level);
}

public sealed record ReviewHeatmapDto(
    int Year,
    int MinYear,
    int MaxYear,
    DateOnly Today,
    int TodayReviewed,
    int DailyAverage,
    int DaysLearnedPercent,
    int LongestStreak,
    int CurrentStreak,
    IReadOnlyList<ReviewHeatmapDayDto> Days)
{
    public static ReviewHeatmapDto From(ReviewHeatmapResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return new ReviewHeatmapDto(
            result.Year,
            result.MinYear,
            result.MaxYear,
            result.Today,
            result.TodayReviewed,
            result.DailyAverage,
            result.DaysLearnedPercent,
            result.LongestStreak,
            result.CurrentStreak,
            result.Days.Select(ReviewHeatmapDayDto.From).ToList());
    }
}

/// <summary>Tong hop ban do nhiet on the theo nam tu ReviewLogs cua chu so huu (US-41, R1-R3).</summary>
public sealed class GetReviewHeatmapQuery(
    IReviewLogRepository reviewLogs,
    IClock clock,
    IOwnerSettings ownerSettings)
{
    public async Task<ReviewHeatmapDto> HandleAsync(int? year, CancellationToken cancellationToken)
    {
        var settings = await ownerSettings.GetAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        var nowUtc = clock.UtcNow;
        var currentYear = LearningDay.From(nowUtc, zone).Date.Year;

        if (year is { } requested && (requested < ReviewHeatmapCalculator.EarliestSupportedYear || requested > currentYear))
        {
            throw new ValidationFailedException(
                "year",
                $"Năm phải nằm trong khoảng từ {ReviewHeatmapCalculator.EarliestSupportedYear} đến {currentYear}.");
        }

        var timestamps = await reviewLogs.ListReviewedAtUtcAsync(cancellationToken);
        var result = ReviewHeatmapCalculator.Calculate(timestamps, nowUtc, zone, year);
        return ReviewHeatmapDto.From(result);
    }
}
