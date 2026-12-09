using System.Net;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Integration.Tests.Subjects;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-21: hop dong API /api/decks (docs/api/paths/cards.yaml): CRUD, validation, sap xep vi-VN, Unicode, R1.</summary>
public sealed class DecksApiTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task NewSpace_ListsNoDecks_AndWithoutCookieReturns401()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);

        using var unauthorized = await client.GetAsync("/api/decks");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var list = await CardsTestSupport.ListDecksAsync(client, cookie);
        Assert.Equal(0, list.GetArrayLength());
    }

    [Fact]
    public async Task Create_Returns201WithLocationAndZeroCounts_AndAllowsDuplicateName()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var subjectId = (await SubjectsTestSupport.CreateAsync(client, cookie, "Tiếng Anh")).GetProperty("id").GetGuid();

        using var response = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/decks",
            cookie,
            CardsTestSupport.Json("  Từ   vựng IELTS ", "  Mỗi ngày 20 từ ", subjectId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await TestSupport.ReadJsonAsync(response);
        var id = json.GetProperty("id").GetGuid();
        Assert.Equal($"/api/decks/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Từ vựng IELTS", json.GetProperty("name").GetString());
        Assert.Equal("Mỗi ngày 20 từ", json.GetProperty("description").GetString());
        Assert.Equal(subjectId, json.GetProperty("subjectId").GetGuid());
        Assert.Equal(20, json.GetProperty("newPerDay").GetInt32());
        Assert.Equal(200, json.GetProperty("reviewPerDay").GetInt32());

        var counts = json.GetProperty("counts");
        Assert.Equal(0, counts.GetProperty("new").GetInt32());
        Assert.Equal(0, counts.GetProperty("learning").GetInt32());
        Assert.Equal(0, counts.GetProperty("mature").GetInt32());
        Assert.Equal(0, counts.GetProperty("due").GetInt32());

        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, response.Headers.Location!.ToString(), cookie);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(id, (await TestSupport.ReadJsonAsync(get)).GetProperty("id").GetGuid());

        // Cho phep trung ten bo the trong cung khong gian.
        await CardsTestSupport.CreateDeckAsync(client, cookie, "Từ vựng IELTS");
        Assert.Equal(2, (await CardsTestSupport.ListDecksAsync(client, cookie)).GetArrayLength());
    }

    [Theory]
    [InlineData("", null, null, null, "name")]
    [InlineData("   ", null, null, null, "name")]
    public async Task InvalidInput_Returns400WithFieldKey(
        string name, string? description, int? newPerDay, int? reviewPerDay, string field)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var response = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/decks",
            cookie,
            CardsTestSupport.Json(name, description, null, newPerDay, reviewPerDay));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await TestSupport.ReadJsonAsync(response);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out _), $"Thieu loi o '{field}'");
    }

    [Fact]
    public async Task LengthAndLimitBoundaries_Return400WhenOutOfRange()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var badName = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/decks", cookie, CardsTestSupport.Json(new string('a', 101)));
        using var badDesc = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/decks", cookie, CardsTestSupport.Json("Hợp lệ", new string('b', 501)));
        using var badNew = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/decks", cookie, CardsTestSupport.Json("Hợp lệ", null, null, 1001, 200));
        using var badReview = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/decks", cookie, CardsTestSupport.Json("Hợp lệ", null, null, 20, 10001));
        using var badSubject = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/decks", cookie, CardsTestSupport.Json("Hợp lệ", null, Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.BadRequest, badName.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badDesc.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badNew.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badReview.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badSubject.StatusCode);

        Assert.True((await TestSupport.ReadJsonAsync(badName)).GetProperty("errors").TryGetProperty("name", out _));
        Assert.True((await TestSupport.ReadJsonAsync(badDesc)).GetProperty("errors").TryGetProperty("description", out _));
        Assert.True((await TestSupport.ReadJsonAsync(badNew)).GetProperty("errors").TryGetProperty("newPerDay", out _));
        Assert.True((await TestSupport.ReadJsonAsync(badReview)).GetProperty("errors").TryGetProperty("reviewPerDay", out _));
        Assert.True((await TestSupport.ReadJsonAsync(badSubject)).GetProperty("errors").TryGetProperty("subjectId", out _));
    }

    [Fact]
    public async Task Update_ChangesMetadataAndLimits_WithoutChangingCardsInDeck()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var subjectId = (await SubjectsTestSupport.CreateAsync(client, cookie, "Hóa học")).GetProperty("id").GetGuid();
        var created = await CardsTestSupport.CreateDeckAsync(client, cookie, "Hóa hữu cơ");
        var deckId = created.GetProperty("id").GetGuid();

        Guid cardId;
        await using (var seed = db.CreateContext(owner))
        {
            var card = new Card(deckId, "CH4", "Metan", DateTime.UtcNow);
            seed.Set<Card>().Add(card);
            await seed.SaveChangesAsync();
            cardId = card.Id;
        }

        using var update = await TestSupport.SendAsync(
            client,
            HttpMethod.Put,
            $"/api/decks/{deckId}",
            cookie,
            CardsTestSupport.Json("Hóa đại cương", "Cập nhật mô tả", subjectId, 35, 250));

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        var updated = await TestSupport.ReadJsonAsync(update);
        Assert.Equal("Hóa đại cương", updated.GetProperty("name").GetString());
        Assert.Equal("Cập nhật mô tả", updated.GetProperty("description").GetString());
        Assert.Equal(subjectId, updated.GetProperty("subjectId").GetGuid());
        Assert.Equal(35, updated.GetProperty("newPerDay").GetInt32());
        Assert.Equal(250, updated.GetProperty("reviewPerDay").GetInt32());
        Assert.Equal(1, updated.GetProperty("counts").GetProperty("new").GetInt32());

        await using (var check = db.CreateContext(owner))
        {
            var cardAfter = await check.Set<Card>().SingleAsync(c => c.Id == cardId);
            Assert.Equal("CH4", cardAfter.Front);
            Assert.Equal("Metan", cardAfter.Back);
        }

        using var missing = await TestSupport.SendAsync(
            client, HttpMethod.Put, $"/api/decks/{Guid.NewGuid()}", cookie, CardsTestSupport.Json("Không tồn tại"));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task List_IsSortedByVietnameseName_AndPreservesUnicode()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        foreach (var name in new[] { "Toán", "Hóa học H₂O", "Địa lý", "Anh - 日本語", "E = mc²" })
        {
            await CardsTestSupport.CreateDeckAsync(client, cookie, name, $"Mô tả: {name}");
        }

        var list = await CardsTestSupport.ListDecksAsync(client, cookie);

        Assert.Equal(
            ["Anh - 日本語", "Địa lý", "E = mc²", "Hóa học H₂O", "Toán"],
            list.EnumerateArray().Select(d => d.GetProperty("name").GetString()));
    }

    [Fact]
    public async Task OwnerIdInBody_IsIgnored()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);

        var body = $"{{\"name\":\"Bộ riêng\",\"ownerId\":\"{CardsTestSupport.OwnerIdOf(b)}\"}}";
        using var created = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/decks", a, body);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(1, (await CardsTestSupport.ListDecksAsync(client, a)).GetArrayLength());
        Assert.Equal(0, (await CardsTestSupport.ListDecksAsync(client, b)).GetArrayLength());
    }
}
