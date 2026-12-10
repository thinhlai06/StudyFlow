using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-22 AC 8: xoa the va bao 404 khi khong tim thay.</summary>
public sealed class DeleteCardTests
{
    private readonly FakeCardRepository cards = new();

    [Fact]
    public async Task ExistingCard_IsDeleted()
    {
        var card = cards.Seed(Guid.NewGuid(), "trước", "sau", DateTime.UtcNow);
        var useCase = new DeleteCard(cards);

        await useCase.HandleAsync(card.Id, CancellationToken.None);

        Assert.Empty(cards.All);
        Assert.Equal(1, cards.WriteCount);
    }

    [Fact]
    public async Task MissingCard_ThrowsNotFound()
    {
        var useCase = new DeleteCard(cards);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }
}
