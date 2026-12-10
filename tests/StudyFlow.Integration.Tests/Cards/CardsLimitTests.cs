using System.Net;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-22 AC 11 (R9): tran 5.000 the tren toan bo cac bo cua mot khong gian, tra 422 ProblemDetails.</summary>
public sealed class CardsLimitTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task CreatingCardAt5000OwnerLimit_Returns422_WhileAnotherSpaceStillSucceeds()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var ownerA = CardsTestSupport.OwnerIdOf(a);

        var deckA1 = (await CardsTestSupport.CreateDeckAsync(client, a, "A1")).GetProperty("id").GetGuid();
        var deckA2 = (await CardsTestSupport.CreateDeckAsync(client, a, "A2")).GetProperty("id").GetGuid();
        var deckB = (await CardsTestSupport.CreateDeckAsync(client, b, "B")).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(ownerA))
        {
            var batch = new List<Card>(CardRules.MaxCardsPerOwner);
            var now = DateTime.UtcNow;
            for (var i = 0; i < 3000; i++)
            {
                batch.Add(Card.CreateNew(deckA1, $"F{i}", $"B{i}", now));
            }

            for (var i = 3000; i < CardRules.MaxCardsPerOwner; i++)
            {
                batch.Add(Card.CreateNew(deckA2, $"F{i}", $"B{i}", now));
            }

            seed.Set<Card>().AddRange(batch);
            await seed.SaveChangesAsync();
        }

        using var limitResponse = await TestSupport.SendAsync(
            client, HttpMethod.Post, $"/api/decks/{deckA2}/cards", a, CardsTestSupport.CardJson("vượt", "trần"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, limitResponse.StatusCode);
        Assert.Equal("application/problem+json", limitResponse.Content.Headers.ContentType?.MediaType);
        var problem = await TestSupport.ReadJsonAsync(limitResponse);
        Assert.Contains("5.000", problem.GetProperty("detail").GetString(), StringComparison.Ordinal);

        // Khong gian B khong bi anh huong boi tran cua A.
        using var okInB = await TestSupport.SendAsync(
            client, HttpMethod.Post, $"/api/decks/{deckB}/cards", b, CardsTestSupport.CardJson("hợp lệ", "ok"));
        Assert.Equal(HttpStatusCode.Created, okInB.StatusCode);
    }
}
