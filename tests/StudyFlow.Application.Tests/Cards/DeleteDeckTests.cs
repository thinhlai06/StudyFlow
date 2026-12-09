using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-21 AC 5: xoa bo the va bao 404 khi khong tim thay.</summary>
public sealed class DeleteDeckTests
{
    private readonly FakeDeckRepository repository = new();

    [Fact]
    public async Task ExistingDeck_IsDeleted()
    {
        var deck = repository.Seed("IELTS");
        var useCase = new DeleteDeck(repository);

        await useCase.HandleAsync(deck.Id, CancellationToken.None);

        Assert.Empty(repository.All);
        Assert.Equal(1, repository.WriteCount);
    }

    [Fact]
    public async Task UnknownDeck_ThrowsNotFound()
    {
        var useCase = new DeleteDeck(repository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }
}
