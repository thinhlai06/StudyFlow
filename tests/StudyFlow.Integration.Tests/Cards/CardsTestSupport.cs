using System.Net;
using System.Text.Json;

namespace StudyFlow.Integration.Tests.Cards;

internal static class CardsTestSupport
{
    public static string Json(
        string? name,
        string? description = null,
        Guid? subjectId = null,
        int? newPerDay = null,
        int? reviewPerDay = null) =>
        JsonSerializer.Serialize(new
        {
            name,
            description,
            subjectId,
            newPerDay,
            reviewPerDay,
        });

    public static async Task<JsonElement> CreateDeckAsync(
        HttpClient client,
        string cookie,
        string name,
        string? description = null,
        Guid? subjectId = null,
        int? newPerDay = null,
        int? reviewPerDay = null)
    {
        using var response = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/decks",
            cookie,
            Json(name, description, subjectId, newPerDay, reviewPerDay));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    public static async Task<JsonElement> ListDecksAsync(HttpClient client, string cookie)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/decks", cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    public static Guid OwnerIdOf(string cookie) => Guid.ParseExact(cookie, "N");

    public static string CardJson(string? front, string? back) =>
        JsonSerializer.Serialize(new { front, back });

    public static async Task<JsonElement> CreateCardAsync(
        HttpClient client,
        string cookie,
        Guid deckId,
        string front,
        string back)
    {
        using var response = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            $"/api/decks/{deckId}/cards",
            cookie,
            CardJson(front, back));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    public static async Task<JsonElement> ListCardsAsync(
        HttpClient client,
        string cookie,
        Guid deckId,
        string query = "")
    {
        using var response = await TestSupport.SendAsync(
            client,
            HttpMethod.Get,
            $"/api/decks/{deckId}/cards{query}",
            cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }
}
