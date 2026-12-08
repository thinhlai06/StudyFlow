using System.Net;
using System.Text.Json;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Integration.Tests.Subjects;

internal static class SubjectsTestSupport
{
    public static string Json(string name, string color) =>
        JsonSerializer.Serialize(new { name, colorHex = color });

    public static async Task<JsonElement> CreateAsync(HttpClient client, string cookie, string name, string color = "#2563EB")
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/subjects", cookie, Json(name, color));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    public static async Task<JsonElement> ListAsync(HttpClient client, string cookie)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/subjects", cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    public static Guid OwnerIdOf(string cookie) => Guid.ParseExact(cookie, "N");
}

/// <summary>Nguon so lieu gia de kiem AC 10 ma khong can module Tasks, Cards, Focus.</summary>
internal sealed class StubUsageSource(SubjectUsageKind kind, Func<IReadOnlyDictionary<Guid, int>> counts) : ISubjectUsageSource
{
    public SubjectUsageKind Kind { get; } = kind;

    public Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct) => Task.FromResult(counts());
}
