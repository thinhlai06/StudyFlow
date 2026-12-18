using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>
/// US-23 AC 1, 2, 3, 5, 6, 7, 8, 10: kiem thu tich hop nhap the hang loat qua HTTP + PostgreSQL,
/// giao dien /the/{id} va co lap hai khong gian (R1).
/// </summary>
public sealed class CardsImportTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static string ImportJson(string? text, string? separator, string? duplicates = null) =>
        JsonSerializer.Serialize(new { text, separator, duplicates });

    [Fact]
    public async Task DeckPage_RendersImportButtonModalAnkiHint_AndImportScript()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS")).GetProperty("id").GetGuid();

        using var page = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();

        Assert.Contains("id=\"sf-import-open\"", html, StringComparison.Ordinal);
        Assert.Contains("Nhập hàng loạt", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-import-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("Nhập từng dòng theo dạng: Mặt trước [Tab, dấu phẩy hoặc \" - \"] Mặt sau (hỗ trợ tệp văn bản thuần xuất từ Anki, bỏ chọn kèm HTML).", html, StringComparison.Ordinal);
        Assert.Contains("/cards/import.js", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PreviewDoesNotCreateCards_AndImportCreatesAnkiTabAndHandlesDuplicates()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Anki Deck")).GetProperty("id").GetGuid();

        var ankiText = "\uFEFF#separator:tab\n#html:false\n#columns:Front\tBack\tTags\n\n"
            + "\"line 1\nline 2\"\t\"He said \"\"hi\"\"\"\tvocab\n"
            + "ubiquitous\tphổ biến\ttag1\n"
            + "UBIQUITOUS\ttrùng mặt trước\n"
            + "missing-sep";

        using var previewResponse = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards/import/preview",
            cookie,
            ImportJson(ankiText, "Tab"));

        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        var preview = await TestSupport.ReadJsonAsync(previewResponse);
        Assert.Equal(2, preview.GetProperty("validCount").GetInt32());
        Assert.Equal(1, preview.GetProperty("duplicateCount").GetInt32());
        var errors = preview.GetProperty("errors");
        Assert.Equal(1, errors.GetArrayLength());
        Assert.Equal(9, errors[0].GetProperty("line").GetInt32());

        var afterPreview = await CardsTestSupport.ListCardsAsync(client, cookie, deckId);
        Assert.Equal(0, afterPreview.GetProperty("totalItems").GetInt32());

        using var importSkip = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards/import",
            cookie,
            ImportJson(ankiText, "Tab", "Skip"));

        Assert.Equal(HttpStatusCode.OK, importSkip.StatusCode);
        var skipResult = await TestSupport.ReadJsonAsync(importSkip);
        Assert.Equal(2, skipResult.GetProperty("added").GetInt32());
        Assert.Equal(2, skipResult.GetProperty("skipped").GetInt32());

        var listAfterSkip = await CardsTestSupport.ListCardsAsync(client, cookie, deckId);
        Assert.Equal(2, listAfterSkip.GetProperty("totalItems").GetInt32());

        using var importAnyway = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards/import",
            cookie,
            ImportJson("ubiquitous\tnghĩa bổ sung\nbad", "Tab", "AddAnyway"));

        Assert.Equal(HttpStatusCode.OK, importAnyway.StatusCode);
        var anywayResult = await TestSupport.ReadJsonAsync(importAnyway);
        Assert.Equal(1, anywayResult.GetProperty("added").GetInt32());
        Assert.Equal(1, anywayResult.GetProperty("skipped").GetInt32());

        var listAfterAnyway = await CardsTestSupport.ListCardsAsync(client, cookie, deckId);
        Assert.Equal(3, listAfterAnyway.GetProperty("totalItems").GetInt32());
    }

    [Fact]
    public async Task Over1000DataLines_Returns400AndCreatesNothing()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Big")).GetProperty("id").GetGuid();
        var text = string.Join('\n', Enumerable.Range(1, 1001).Select(i => $"front {i}, back {i}"));

        using var preview = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards/import/preview",
            cookie,
            ImportJson(text, "Comma"));
        using var import = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards/import",
            cookie,
            ImportJson(text, "Comma"));

        Assert.Equal(HttpStatusCode.BadRequest, preview.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, import.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(import);
        Assert.Contains("1.000", problem.GetProperty("errors").GetProperty("text")[0].GetString());
    }

    [Fact]
    public async Task Exceeding5000OwnerLimit_Returns422AndAddsZeroCardsAtomically()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Cap")).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(owner))
        {
            var existing = Enumerable.Range(1, 4998)
                .Select(i => Card.CreateNew(deckId, $"Seed {i}", $"Back {i}", DateTime.UtcNow));
            seed.Set<Card>().AddRange(existing);
            await seed.SaveChangesAsync();
        }

        using var response = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards/import",
            cookie,
            ImportJson("a - 1\nb - 2\nc - 3", "DashSpaced"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await TestSupport.ReadJsonAsync(response);
        Assert.Contains("5.000", problem.GetProperty("detail").GetString());

        await using var verify = db.CreateContext(owner);
        Assert.Equal(4998, await verify.Set<Card>().CountAsync(c => c.DeckId == deckId));
    }

    [Fact]
    public async Task TwoAnonymousSpaces_SpaceBCannotPreviewOrImportIntoSpaceADeck()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);
        var deckA = (await CardsTestSupport.CreateDeckAsync(client, cookieA, "Deck A")).GetProperty("id").GetGuid();

        using var previewB = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckA}/cards/import/preview",
            cookieB,
            ImportJson("hello\txin chào", "Tab"));
        using var importB = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckA}/cards/import",
            cookieB,
            ImportJson("hello\txin chào", "Tab"));

        Assert.Equal(HttpStatusCode.NotFound, previewB.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, importB.StatusCode);

        var cardsInA = await CardsTestSupport.ListCardsAsync(client, cookieA, deckA);
        Assert.Equal(0, cardsInA.GetProperty("totalItems").GetInt32());
    }
}
