using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-22 AC 3, 7: sua noi dung the, giu nguyen lich on, 404 khi khong tim thay.</summary>
public sealed class UpdateCardTests
{
    private readonly FakeCardRepository cards = new();

    [Fact]
    public async Task ValidInput_UpdatesContentAndPreservesSchedulingFields()
    {
        var dueAt = new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc);
        var card = cards.Seed(Guid.NewGuid(), "cũ", "đáp án cũ", dueAt);
        var useCase = new UpdateCard(cards);

        var dto = await useCase.HandleAsync(card.Id, new CardInput("  mới  ", "  đáp án mới  "), CancellationToken.None);

        Assert.Equal("mới", dto.Front);
        Assert.Equal("đáp án mới", dto.Back);
        Assert.Equal("New", dto.State);
        Assert.Equal(2.50m, dto.Ease);
        Assert.Equal(0, dto.IntervalDays);
        Assert.Equal(dueAt, dto.DueAt);
        Assert.Equal(1, cards.WriteCount);
    }

    [Fact]
    public async Task MissingCard_ThrowsNotFound()
    {
        var useCase = new UpdateCard(cards);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), new CardInput("a", "b"), CancellationToken.None));
    }

    [Fact]
    public async Task InvalidContent_ThrowsValidationFailedWithoutWriting()
    {
        var card = cards.Seed(Guid.NewGuid(), "trước", "sau", DateTime.UtcNow);
        var useCase = new UpdateCard(cards);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(card.Id, new CardInput("a\0b", ""), CancellationToken.None));

        Assert.Equal(["back", "front"], ex.Errors.Keys.Order());
        Assert.Equal(0, cards.WriteCount);
    }
}
