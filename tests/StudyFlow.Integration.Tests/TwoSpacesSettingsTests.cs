using System.Net;

namespace StudyFlow.Integration.Tests;

/// <summary>US-02 AC 4, 5 (R1): hai khong gian khong thay du lieu cua nhau; ownerId do client gui bi bo qua.</summary>
public sealed class TwoSpacesSettingsTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static async Task<string?> DisplayNameAsync(HttpClient client, string cookie, string url = "/api/settings", Action<HttpRequestMessage>? tweak = null)
    {
        using var request = TestSupport.Request(HttpMethod.Get, url, cookie);
        tweak?.Invoke(request);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await TestSupport.ReadJsonAsync(response);
        return json.GetProperty("displayName").GetString();
    }

    [Fact]
    public async Task AC4_SpaceB_DoesNotSeeWhatSpaceASaved()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        Assert.NotEqual(a, b);

        using (var patch = await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", a, "{\"displayName\":\"An\"}"))
        {
            Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        }

        Assert.Equal("An", await DisplayNameAsync(client, a));
        Assert.Null(await DisplayNameAsync(client, b));
    }

    [Fact]
    public async Task AC5_OwnerIdInQueryOrHeader_IsIgnored()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        using (await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", a, "{\"displayName\":\"An\"}"))
        {
        }

        Assert.Null(await DisplayNameAsync(client, b, $"/api/settings?ownerId={a}&OwnerId={a}"));
        Assert.Null(await DisplayNameAsync(client, b, tweak: r =>
        {
            r.Headers.Add("X-Owner-Id", a);
            r.Headers.Add("OwnerId", a);
        }));
    }

    [Fact]
    public async Task AC5_OwnerIdInBody_IsIgnored_AndOnlyTheCallersSpaceChanges()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        using (await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", a, "{\"displayName\":\"An\"}"))
        {
        }

        using var patch = await TestSupport.SendAsync(
            client, HttpMethod.Patch, "/api/settings", b, $"{{\"ownerId\":\"{a}\",\"displayName\":\"Binh\"}}");

        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        Assert.Equal("Binh", await DisplayNameAsync(client, b));
        Assert.Equal("An", await DisplayNameAsync(client, a));
    }

    [Fact]
    public async Task AC5_BodyWithOnlyOwnerId_IsBadRequest()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", b, $"{{\"ownerId\":\"{a}\"}}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
