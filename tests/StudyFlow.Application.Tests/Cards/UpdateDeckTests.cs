using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-21 AC 3, 4 va US-41 AC 1, 2: sua bo the, kiem tra mon va tinh lai todayQueue theo han muc moi.</summary>
public sealed class UpdateDeckTests
{
    private readonly FakeDeckRepository repository = new();
    private readonly FakeCardRepository cards = new();
    private readonly FakeCardsClock clock = new(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task ValidInput_UpdatesDeckAndRecomputesTodayQueue()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var subjectId = Guid.NewGuid();
        var deck = repository.Seed("Cũ", "Mô tả cũ", null, 20, 200, new DeckCounts(5, 2, 1, 3, LearningDue: 1));
        var useCase = new UpdateDeck(repository, reviewLogs, new FakeSubjectLookup(subjectId), clock, new FakeCardsOwnerSettings());

        var dto = await useCase.HandleAsync(
            deck.Id,
            new DeckInput("  Mới  ", "Mô tả mới", subjectId, NewPerDay: 2, ReviewPerDay: 2),
            CancellationToken.None);

        Assert.Equal(deck.Id, dto.Id);
        Assert.Equal("Mới", dto.Name);
        Assert.Equal("Mô tả mới", dto.Description);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Equal(2, dto.NewPerDay);
        Assert.Equal(2, dto.ReviewPerDay);
        Assert.Equal(new DeckCountsDto(5, 2, 1, 3), dto.Counts);
        Assert.Equal(new DeckTodayQueueDto(New: 2, Learn: 1, Due: 1), dto.TodayQueue);
        Assert.Equal(new DateTime(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc), repository.LastNextLearningDayStartUtc);
    }

    [Fact]
    public async Task ClearingOptionalFields_SetsDescriptionAndSubjectToNull()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var subjectId = Guid.NewGuid();
        var deck = repository.Seed("Bộ", "Mô tả", subjectId);
        var useCase = new UpdateDeck(repository, reviewLogs, new FakeSubjectLookup(subjectId), clock, new FakeCardsOwnerSettings());

        var dto = await useCase.HandleAsync(deck.Id, new DeckInput("Bộ", "   ", null, 20, 200), CancellationToken.None);

        Assert.Null(dto.Description);
        Assert.Null(dto.SubjectId);
    }

    [Fact]
    public async Task UnknownDeck_ThrowsNotFound()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var useCase = new UpdateDeck(repository, reviewLogs, new FakeSubjectLookup(), clock, new FakeCardsOwnerSettings());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), new DeckInput("Tên"), CancellationToken.None));
    }

    [Fact]
    public async Task UnknownSubject_ThrowsValidationFailedWithoutWriting()
    {
        var reviewLogs = new FakeReviewLogRepository(cards);
        var deck = repository.Seed("Bộ");
        var useCase = new UpdateDeck(repository, reviewLogs, new FakeSubjectLookup(), clock, new FakeCardsOwnerSettings());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(deck.Id, new DeckInput("Bộ", null, Guid.NewGuid()), CancellationToken.None));

        Assert.Equal(["subjectId"], ex.Errors.Keys);
        Assert.Equal(0, repository.WriteCount);
    }
}
