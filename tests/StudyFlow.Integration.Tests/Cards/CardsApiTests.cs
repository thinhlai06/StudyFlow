using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-22 AC 1, 2, 3, 6, 7, 8, 9 va #70: hop dong API /api/decks/{deckId}/cards, /api/cards/{id} va trang /the/{id}.</summary>
public sealed partial class CardsApiTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task UnauthenticatedRequests_Return401_AndMissingDeckReturns404()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var randomId = Guid.NewGuid();

        using var unauthList = await client.GetAsync($"/api/decks/{randomId}/cards");
        using var unauthGet = await client.GetAsync($"/api/cards/{randomId}");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthList.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthGet.StatusCode);

        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        using var missingList = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{randomId}/cards", cookie);
        using var missingCreate = await TestSupport.SendAsync(client, HttpMethod.Post, $"/api/decks/{randomId}/cards", cookie, CardsTestSupport.CardJson("a", "b"));
        using var missingCard = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{randomId}", cookie);
        using var missingPage = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{randomId}", cookie);

        Assert.Equal(HttpStatusCode.NotFound, missingList.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingCreate.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingCard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingPage.StatusCode);
    }

    [Fact]
    public async Task CreateCard_InitializesSm2DefaultsWithClock_AndIncrementsDeckNewCount()
    {
        var fixedNowUtc = new DateTime(2026, 12, 10, 9, 15, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Từ vựng IELTS")).GetProperty("id").GetGuid();

        using var createResponse = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards",
            cookie,
            CardsTestSupport.CardJson("  ubiquitous  ", "  phổ biến  "));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await TestSupport.ReadJsonAsync(createResponse);
        var cardId = created.GetProperty("id").GetGuid();
        Assert.Equal($"/api/cards/{cardId}", createResponse.Headers.Location?.AbsolutePath);
        Assert.Equal(deckId, created.GetProperty("deckId").GetGuid());
        Assert.Equal("ubiquitous", created.GetProperty("front").GetString());
        Assert.Equal("phổ biến", created.GetProperty("back").GetString());
        Assert.Equal("New", created.GetProperty("state").GetString());
        Assert.Equal(2.50m, created.GetProperty("ease").GetDecimal());
        Assert.Equal(0, created.GetProperty("intervalDays").GetInt32());
        Assert.Equal(0, created.GetProperty("reps").GetInt32());
        Assert.Equal(0, created.GetProperty("lapses").GetInt32());
        Assert.Equal(fixedNowUtc, created.GetProperty("dueAt").GetDateTime().ToUniversalTime());

        using var getCard = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardId}", cookie);
        Assert.Equal(HttpStatusCode.OK, getCard.StatusCode);

        using var getDeck = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}", cookie);
        var deck = await TestSupport.ReadJsonAsync(getDeck);
        Assert.Equal(1, deck.GetProperty("counts").GetProperty("new").GetInt32());

        using var deckPage = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, deckPage.StatusCode);
        var html = await deckPage.Content.ReadAsStringAsync();
        Assert.Contains("Từ vựng IELTS", html, StringComparison.Ordinal);
        Assert.Contains($"data-deck-id=\"{deckId}\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidCardAndQueryParameters_Return400ProblemDetails()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS")).GetProperty("id").GetGuid();

        using var blank = await TestSupport.SendAsync(client, HttpMethod.Post, $"/api/decks/{deckId}/cards", cookie, CardsTestSupport.CardJson("   ", "ok"));
        using var tooLong = await TestSupport.SendAsync(client, HttpMethod.Post, $"/api/decks/{deckId}/cards", cookie, CardsTestSupport.CardJson("ok", new string('x', 2001)));
        using var nul = await TestSupport.SendAsync(client, HttpMethod.Post, $"/api/decks/{deckId}/cards", cookie, CardsTestSupport.CardJson("a\0b", "ok"));
        using var badPage = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}/cards?page=0", cookie);
        using var badSize = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}/cards?pageSize=201", cookie);
        using var badQ = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}/cards?q={new string('a', 201)}", cookie);

        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, nul.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badPage.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badSize.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badQ.StatusCode);

        Assert.True((await TestSupport.ReadJsonAsync(blank)).GetProperty("errors").TryGetProperty("front", out _));
        Assert.True((await TestSupport.ReadJsonAsync(tooLong)).GetProperty("errors").TryGetProperty("back", out _));
        Assert.True((await TestSupport.ReadJsonAsync(badQ)).GetProperty("errors").TryGetProperty("q", out _));
    }

    [Fact]
    public async Task UpdateCard_PreservesSeededSchedulingFields_AndDeleteCascadesReviewLogs()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS")).GetProperty("id").GetGuid();

        var dueAt = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Utc);
        Guid cardId;
        Guid reviewLogId;
        await using (var seed = db.CreateContext(owner))
        {
            var card = new Card(deckId, "cũ", "đáp án cũ", dueAt);
            seed.Set<Card>().Add(card);
            seed.Entry(card).Property(c => c.State).CurrentValue = CardState.Review;
            seed.Entry(card).Property(c => c.Ease).CurrentValue = 2.35m;
            seed.Entry(card).Property(c => c.IntervalDays).CurrentValue = 6;
            seed.Entry(card).Property(c => c.Reps).CurrentValue = 2;
            seed.Entry(card).Property(c => c.Lapses).CurrentValue = 1;
            await seed.SaveChangesAsync();
            cardId = card.Id;

            var reviewLog = new ReviewLog(cardId, ReviewGrade.Good, DateTime.UtcNow, 1, 6);
            seed.Set<ReviewLog>().Add(reviewLog);
            await seed.SaveChangesAsync();
            reviewLogId = reviewLog.Id;
        }

        using var update = await TestSupport.SendAsync(
            client,
            HttpMethod.Put,
            $"/api/cards/{cardId}",
            cookie,
            CardsTestSupport.CardJson("mới sửa", "đáp án mới"));

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await TestSupport.ReadJsonAsync(update);
        Assert.Equal("mới sửa", updated.GetProperty("front").GetString());
        Assert.Equal("đáp án mới", updated.GetProperty("back").GetString());
        Assert.Equal("Review", updated.GetProperty("state").GetString());
        Assert.Equal(2.35m, updated.GetProperty("ease").GetDecimal());
        Assert.Equal(6, updated.GetProperty("intervalDays").GetInt32());
        Assert.Equal(2, updated.GetProperty("reps").GetInt32());
        Assert.Equal(1, updated.GetProperty("lapses").GetInt32());
        Assert.Equal(dueAt, updated.GetProperty("dueAt").GetDateTime().ToUniversalTime());

        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/cards/{cardId}", cookie);
        using var getDeleted = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardId}", cookie);
        using var deleteAgain = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/cards/{cardId}", cookie);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);

        await using var check = db.CreateContext(owner);
        Assert.False(await check.Set<Card>().AnyAsync(c => c.Id == cardId));
        Assert.False(await check.Set<ReviewLog>().AnyAsync(r => r.Id == reviewLogId));
    }

    [Fact]
    public async Task Pagination_DefaultsTo50NewestFirst_AndReturnsSecondPage()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "55 thẻ")).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(owner))
        {
            var batch = new List<Card>(55);
            for (var i = 1; i <= 55; i++)
            {
                batch.Add(Card.CreateNew(deckId, $"Card {i:00}", $"Back {i:00}", DateTime.UtcNow));
                await Task.Delay(2);
            }

            seed.Set<Card>().AddRange(batch);
            await seed.SaveChangesAsync();
        }

        var page1 = await CardsTestSupport.ListCardsAsync(client, cookie, deckId);
        Assert.Equal(1, page1.GetProperty("page").GetInt32());
        Assert.Equal(50, page1.GetProperty("pageSize").GetInt32());
        Assert.Equal(55, page1.GetProperty("totalItems").GetInt32());
        var items1 = page1.GetProperty("items");
        Assert.Equal(50, items1.GetArrayLength());
        Assert.Equal("Card 55", items1[0].GetProperty("front").GetString());

        var page2 = await CardsTestSupport.ListCardsAsync(client, cookie, deckId, "?page=2&pageSize=50");
        Assert.Equal(2, page2.GetProperty("page").GetInt32());
        Assert.Equal(55, page2.GetProperty("totalItems").GetInt32());
        var items2 = page2.GetProperty("items");
        Assert.Equal(5, items2.GetArrayLength());
        Assert.Equal("Card 01", items2[4].GetProperty("front").GetString());
    }

    [Fact]
    public async Task DeckPage_AppendsVersionQueryToModuleAssets()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Cache-busting")).GetProperty("id").GetGuid();

        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}", cookie);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Matches(CardsCssVersionRegex(), html);
        Assert.Matches(CardTextJsVersionRegex(), html);
        Assert.Matches(CardsJsVersionRegex(), html);
        Assert.Matches(ImportJsVersionRegex(), html);
    }

    [GeneratedRegex(@"/cards/cards\.css\?v=[A-Za-z0-9_-]+")]
    private static partial Regex CardsCssVersionRegex();

    [GeneratedRegex(@"/cards/card-text\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex CardTextJsVersionRegex();

    [GeneratedRegex(@"/cards/cards\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex CardsJsVersionRegex();

    [GeneratedRegex(@"/cards/import\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex ImportJsVersionRegex();

    private sealed class FixedClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow => utcNow;
    }
}
