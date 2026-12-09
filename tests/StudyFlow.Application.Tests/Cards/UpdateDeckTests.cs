using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-21 AC 3, 4: sua bo the, kiem tra mon va tra so lieu hien tai.</summary>
public sealed class UpdateDeckTests
{
    private readonly FakeDeckRepository repository = new();
    private readonly FakeCardsClock clock = new(new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc));

    [Fact]
    public async Task ValidInput_UpdatesDeckAndPreservesCounts()
    {
        var subjectId = Guid.NewGuid();
        var deck = repository.Seed("Cũ", "Mô tả cũ", null, 20, 200, new DeckCounts(5, 2, 1, 3));
        var useCase = new UpdateDeck(repository, new FakeSubjectLookup(subjectId), clock, new FakeCardsOwnerSettings());

        var dto = await useCase.HandleAsync(
            deck.Id,
            new DeckInput("  Mới  ", "Mô tả mới", subjectId, NewPerDay: 15, ReviewPerDay: 150),
            CancellationToken.None);

        Assert.Equal(deck.Id, dto.Id);
        Assert.Equal("Mới", dto.Name);
        Assert.Equal("Mô tả mới", dto.Description);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Equal(15, dto.NewPerDay);
        Assert.Equal(150, dto.ReviewPerDay);
        Assert.Equal(new DeckCountsDto(5, 2, 1, 3), dto.Counts);
        Assert.Equal(new DateTime(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc), repository.LastNextLearningDayStartUtc);
    }

    [Fact]
    public async Task ClearingOptionalFields_SetsDescriptionAndSubjectToNull()
    {
        var subjectId = Guid.NewGuid();
        var deck = repository.Seed("Bộ", "Mô tả", subjectId);
        var useCase = new UpdateDeck(repository, new FakeSubjectLookup(subjectId), clock, new FakeCardsOwnerSettings());

        var dto = await useCase.HandleAsync(deck.Id, new DeckInput("Bộ", "   ", null, 20, 200), CancellationToken.None);

        Assert.Null(dto.Description);
        Assert.Null(dto.SubjectId);
    }

    [Fact]
    public async Task UnknownDeck_ThrowsNotFound()
    {
        var useCase = new UpdateDeck(repository, new FakeSubjectLookup(), clock, new FakeCardsOwnerSettings());

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), new DeckInput("Tên"), CancellationToken.None));
    }

    [Fact]
    public async Task UnknownSubject_ThrowsValidationFailedWithoutWriting()
    {
        var deck = repository.Seed("Bộ");
        var useCase = new UpdateDeck(repository, new FakeSubjectLookup(), clock, new FakeCardsOwnerSettings());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(deck.Id, new DeckInput("Bộ", null, Guid.NewGuid()), CancellationToken.None));

        Assert.Equal(["subjectId"], ex.Errors.Keys);
        Assert.Equal(0, repository.WriteCount);
    }
}
