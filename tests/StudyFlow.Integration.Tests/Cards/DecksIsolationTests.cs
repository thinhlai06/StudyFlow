using System.Net;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Integration.Tests.Subjects;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-21 AC 9, 10 (R1): hai khong gian an danh tach biet hoan toan, ke ca subjectId va ISubjectUsageSource.</summary>
public sealed class DecksIsolationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task SpaceB_CannotReadUpdateDeleteSpaceAsDeck_OrAttachSpaceAsSubject()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);

        var subjectInA = (await SubjectsTestSupport.CreateAsync(client, a, "Toán A")).GetProperty("id").GetGuid();
        var deckInA = (await CardsTestSupport.CreateDeckAsync(client, a, "Bộ A", subjectId: subjectInA)).GetProperty("id").GetGuid();
        var deckInB = (await CardsTestSupport.CreateDeckAsync(client, b, "Bộ B")).GetProperty("id").GetGuid();

        Assert.Single((await CardsTestSupport.ListDecksAsync(client, b)).EnumerateArray());
        Assert.DoesNotContain(
            (await CardsTestSupport.ListDecksAsync(client, b)).EnumerateArray(),
            d => d.GetProperty("id").GetGuid() == deckInA);

        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckInA}", b);
        using var put = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/decks/{deckInA}", b, CardsTestSupport.Json("Hack"));
        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/decks/{deckInA}", b);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

        using var createWithForeignSubject = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/decks", b, CardsTestSupport.Json("Dùng môn A", subjectId: subjectInA));
        using var updateWithForeignSubject = await TestSupport.SendAsync(
            client, HttpMethod.Put, $"/api/decks/{deckInB}", b, CardsTestSupport.Json("Bộ B", subjectId: subjectInA));

        Assert.Equal(HttpStatusCode.BadRequest, createWithForeignSubject.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, updateWithForeignSubject.StatusCode);
        Assert.True((await TestSupport.ReadJsonAsync(createWithForeignSubject)).GetProperty("errors").TryGetProperty("subjectId", out _));
        Assert.True((await TestSupport.ReadJsonAsync(updateWithForeignSubject)).GetProperty("errors").TryGetProperty("subjectId", out _));
    }

    [Fact]
    public async Task SubjectUsageSource_CountsOnlyCurrentSpacesCards()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);

        var subjectA = (await SubjectsTestSupport.CreateAsync(client, a, "Anh")).GetProperty("id").GetGuid();
        var subjectB = (await SubjectsTestSupport.CreateAsync(client, b, "Anh")).GetProperty("id").GetGuid();
        var deckA = (await CardsTestSupport.CreateDeckAsync(client, a, "Bộ A", subjectId: subjectA)).GetProperty("id").GetGuid();
        var deckB = (await CardsTestSupport.CreateDeckAsync(client, b, "Bộ B", subjectId: subjectB)).GetProperty("id").GetGuid();

        await using (var seedA = db.CreateContext(CardsTestSupport.OwnerIdOf(a)))
        {
            seedA.Set<Card>().AddRange(
                new Card(deckA, "A1", "1", DateTime.UtcNow),
                new Card(deckA, "A2", "2", DateTime.UtcNow),
                new Card(deckA, "A3", "3", DateTime.UtcNow));
            await seedA.SaveChangesAsync();
        }

        await using (var seedB = db.CreateContext(CardsTestSupport.OwnerIdOf(b)))
        {
            seedB.Set<Card>().Add(new Card(deckB, "B1", "1", DateTime.UtcNow));
            await seedB.SaveChangesAsync();
        }

        var subjectsA = await SubjectsTestSupport.ListAsync(client, a);
        var subjectsB = await SubjectsTestSupport.ListAsync(client, b);

        Assert.Equal(3, Assert.Single(subjectsA.EnumerateArray()).GetProperty("cardCount").GetInt32());
        Assert.Equal(1, Assert.Single(subjectsB.EnumerateArray()).GetProperty("cardCount").GetInt32());
    }
}
