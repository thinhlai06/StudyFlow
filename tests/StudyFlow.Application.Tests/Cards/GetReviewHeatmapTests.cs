using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-41 AC 3, 4, 5: GetReviewHeatmapQuery mac dinh nam hien tai theo IClock/IOwnerSettings va validate year.</summary>
public sealed class GetReviewHeatmapTests
{
    private readonly FakeCardRepository cards = new();

    [Fact]
    public async Task HandleAsync_DefaultsToOwnerCurrentYear_AndReturnsCalculatedHeatmap()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var cardId = Guid.NewGuid();
        var clock = new FakeCardsClock(new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc)); // 12:00 VN
        reviewLogs.Seed(cardId, ReviewGrade.Good, new DateTime(2026, 12, 20, 5, 0, 0, DateTimeKind.Utc), 0, 1);
        reviewLogs.Seed(cardId, ReviewGrade.Good, new DateTime(2026, 12, 21, 1, 0, 0, DateTimeKind.Utc), 1, 6);
        reviewLogs.Seed(cardId, ReviewGrade.Easy, new DateTime(2026, 12, 21, 2, 0, 0, DateTimeKind.Utc), 0, 4);

        var query = new GetReviewHeatmapQuery(reviewLogs, clock, new FakeCardsOwnerSettings("Asia/Ho_Chi_Minh"));

        var dto = await query.HandleAsync(year: null, CancellationToken.None);

        Assert.Equal(2026, dto.Year);
        Assert.Equal(2026, dto.MinYear);
        Assert.Equal(2026, dto.MaxYear);
        Assert.Equal(new DateOnly(2026, 12, 21), dto.Today);
        Assert.Equal(2, dto.TodayReviewed);
        Assert.Equal(2, dto.CurrentStreak);
        Assert.Equal(2, dto.LongestStreak);
        Assert.Equal(2, dto.Days.Count);
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2027)]
    public async Task HandleAsync_YearOutOfRange_ThrowsValidationFailedOnYear(int invalidYear)
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var clock = new FakeCardsClock(new DateTime(2026, 12, 21, 5, 0, 0, DateTimeKind.Utc));
        var query = new GetReviewHeatmapQuery(reviewLogs, clock, new FakeCardsOwnerSettings("Asia/Ho_Chi_Minh"));

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            query.HandleAsync(invalidYear, CancellationToken.None));

        Assert.Equal(["year"], ex.Errors.Keys);
    }
}
