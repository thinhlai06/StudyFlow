using System.Net;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-22 AC 12 (R1): hai khong gian an danh tach biet hoan toan tren moi endpoint va tim kiem the.</summary>
public sealed class CardsIsolationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task SpaceB_CannotListCreateReadUpdateDeleteOrSearchSpaceAsCards()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);

        var deckA = (await CardsTestSupport.CreateDeckAsync(client, a, "Bộ A")).GetProperty("id").GetGuid();
        var cardA = (await CardsTestSupport.CreateCardAsync(client, a, deckA, "bí mật A", "đáp án A")).GetProperty("id").GetGuid();
        var deckB = (await CardsTestSupport.CreateDeckAsync(client, b, "Bộ B")).GetProperty("id").GetGuid();

        using var listOnA = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckA}/cards", b);
        using var createOnA = await TestSupport.SendAsync(client, HttpMethod.Post, $"/api/decks/{deckA}/cards", b, CardsTestSupport.CardJson("x", "y"));
        using var getCardA = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardA}", b);
        using var putCardA = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/cards/{cardA}", b, CardsTestSupport.CardJson("hack", "hack"));
        using var delCardA = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/cards/{cardA}", b);
        using var pageDeckA = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckA}", b);

        Assert.Equal(HttpStatusCode.NotFound, listOnA.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, createOnA.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getCardA.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, putCardA.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delCardA.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, pageDeckA.StatusCode);

        var searchInB = await CardsTestSupport.ListCardsAsync(client, b, deckB, "?q=b%C3%AD%20m%E1%BA%ADt");
        Assert.Equal(0, searchInB.GetProperty("totalItems").GetInt32());

        // The cua A van nguyen ven.
        using var checkA = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardA}", a);
        Assert.Equal(HttpStatusCode.OK, checkA.StatusCode);
        Assert.Equal("bí mật A", (await TestSupport.ReadJsonAsync(checkA)).GetProperty("front").GetString());
    }
}
