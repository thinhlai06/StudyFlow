using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-21 AC 2, 3, 8: tao bo the, chuan hoa, kiem tra mon va han muc.</summary>
public sealed class CreateDeckTests
{
    private readonly FakeDeckRepository repository = new();

    [Fact]
    public async Task ValidInputWithDefaults_CreatesDeckWithZeroCounts()
    {
        var subjectId = Guid.NewGuid();
        var useCase = new CreateDeck(repository, new FakeSubjectLookup(subjectId));

        var dto = await useCase.HandleAsync(new DeckInput("  Từ   vựng IELTS ", "  Ôn mỗi ngày\nH₂O  ", subjectId), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, dto.Id);
        Assert.Equal("Từ vựng IELTS", dto.Name);
        Assert.Equal("Ôn mỗi ngày\nH₂O", dto.Description);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Equal(20, dto.NewPerDay);
        Assert.Equal(200, dto.ReviewPerDay);
        Assert.Equal(new DeckCountsDto(0, 0, 0, 0), dto.Counts);
        Assert.Single(repository.All);
        Assert.Equal(1, repository.WriteCount);
    }

    [Fact]
    public async Task DuplicateDeckName_IsAllowed()
    {
        repository.Seed("Từ vựng");
        var useCase = new CreateDeck(repository, new FakeSubjectLookup());

        var second = await useCase.HandleAsync(new DeckInput("Từ vựng"), CancellationToken.None);

        Assert.Equal("Từ vựng", second.Name);
        Assert.Equal(2, repository.All.Count);
    }

    [Fact]
    public async Task MissingSubject_ThrowsValidationFailedOnSubjectId()
    {
        var useCase = new CreateDeck(repository, new FakeSubjectLookup());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(new DeckInput("Toán", null, Guid.NewGuid()), CancellationToken.None));

        Assert.Equal(["subjectId"], ex.Errors.Keys);
        Assert.Equal(0, repository.WriteCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankName_ThrowsValidationFailedOnName(string? name)
    {
        var useCase = new CreateDeck(repository, new FakeSubjectLookup());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(new DeckInput(name), CancellationToken.None));

        Assert.Equal(["name"], ex.Errors.Keys);
        Assert.Equal(0, repository.WriteCount);
    }

    [Fact]
    public async Task OutOfRangeLimitsAndLongDescription_ReportAllFields()
    {
        var useCase = new CreateDeck(repository, new FakeSubjectLookup());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(
                new DeckInput("Bộ test", new string('a', 501), null, NewPerDay: 1001, ReviewPerDay: -1),
                CancellationToken.None));

        Assert.Equal(["description", "newPerDay", "reviewPerDay"], ex.Errors.Keys.Order());
        Assert.Equal(0, repository.WriteCount);
    }

    [Fact]
    public async Task UnicodeAndFormulaNames_ArePreserved()
    {
        var useCase = new CreateDeck(repository, new FakeSubjectLookup());

        var dto = await useCase.HandleAsync(new DeckInput("日本語 N3 - H₂O, E = mc²"), CancellationToken.None);

        Assert.Equal("日本語 N3 - H₂O, E = mc²", dto.Name);
    }
}
