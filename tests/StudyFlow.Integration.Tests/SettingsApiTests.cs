using System.Net;
using System.Text;
using System.Text.Json;

namespace StudyFlow.Integration.Tests;

/// <summary>US-02 AC 6 (phan server), AC 11: GET va PATCH /api/settings, ranh gioi tung truong, loi ValidationProblemDetails camelCase.</summary>
public sealed class SettingsApiTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private async Task<(StudyFlowWebFactory Factory, HttpClient Client, string Cookie)> NewSpaceAsync()
    {
        var factory = new StudyFlowWebFactory(db.ConnectionString);
        var client = TestSupport.NewClient(factory);
        return (factory, client, await TestSupport.OpenNewSpaceAsync(client));
    }

    private static Task<HttpResponseMessage> Patch(HttpClient client, string cookie, string json) =>
        TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", cookie, json);

    private static async Task<JsonElement> GetSettings(HttpClient client, string cookie)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    [Fact]
    public async Task Get_ReturnsAllFieldsWithDefaults_InCamelCase()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        var json = await GetSettings(client, cookie);

        Assert.Equal(JsonValueKind.Null, json.GetProperty("displayName").ValueKind);
        Assert.Equal("Asia/Ho_Chi_Minh", json.GetProperty("timeZone").GetString());
        Assert.Equal(60, json.GetProperty("dailyGoalMin").GetInt32());
        Assert.Equal(10, json.GetProperty("streakThresholdMin").GetInt32());
        Assert.False(json.TryGetProperty("ownerId", out _));
        Assert.False(json.TryGetProperty("id", out _));
    }

    [Theory]
    [InlineData("dailyGoalMin", 10)]
    [InlineData("dailyGoalMin", 720)]
    [InlineData("streakThresholdMin", 1)]
    [InlineData("streakThresholdMin", 120)]
    public async Task Patch_AcceptsBoundaryValues_AndChangesOnlyThatField(string field, int value)
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var response = await Patch(client, cookie, $"{{\"{field}\":{value}}}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var json = await TestSupport.ReadJsonAsync(response);
        Assert.Equal(value, json.GetProperty(field).GetInt32());
        var other = field == "dailyGoalMin" ? "streakThresholdMin" : "dailyGoalMin";
        Assert.Equal(field == "dailyGoalMin" ? 10 : 60, json.GetProperty(other).GetInt32());
        Assert.Equal(value, (await GetSettings(client, cookie)).GetProperty(field).GetInt32());
    }

    [Theory]
    [InlineData("dailyGoalMin", "9")]
    [InlineData("dailyGoalMin", "721")]
    [InlineData("streakThresholdMin", "0")]
    [InlineData("streakThresholdMin", "121")]
    [InlineData("dailyGoalMin", "\"abc\"")]
    [InlineData("dailyGoalMin", "10.5")]
    [InlineData("dailyGoalMin", "null")]
    [InlineData("timeZone", "\"Not/AZone\"")]
    [InlineData("timeZone", "\"\"")]
    [InlineData("timeZone", "5")]
    [InlineData("timeZone", "null")]
    [InlineData("displayName", "5")]
    [InlineData("displayName", "\"a\\u0000b\"")]
    [InlineData("displayName", "\"a\\nb\"")]
    public async Task Patch_InvalidField_IsBadRequestWithErrorUnderThatCamelCaseKey(string field, string rawValue)
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var response = await Patch(client, cookie, $"{{\"{field}\":{rawValue}}}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await TestSupport.ReadJsonAsync(response);
        Assert.True(problem.GetProperty("errors").TryGetProperty(field, out var messages), $"Thieu khoa loi '{field}'");
        Assert.NotEmpty(messages.EnumerateArray());
        Assert.True(problem.TryGetProperty("traceId", out _));
        var settings = await GetSettings(client, cookie);
        Assert.Equal(60, settings.GetProperty("dailyGoalMin").GetInt32());
        Assert.Equal("Asia/Ho_Chi_Minh", settings.GetProperty("timeZone").GetString());
    }

    [Fact]
    public async Task Patch_DisplayNameOver50Characters_IsRejected_And50IsAccepted()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var tooLong = await Patch(client, cookie, $"{{\"displayName\":\"{new string('a', 51)}\"}}");
        using var fifty = await Patch(client, cookie, $"{{\"displayName\":\"{new string('b', 50)}\"}}");

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.OK, fifty.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"foo\":1}")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    public async Task Patch_WithNoKnownField_IsBadRequest(string body)
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var response = await Patch(client, cookie, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_UnknownFieldsAreIgnoredWhenAKnownFieldIsPresent()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var response = await Patch(client, cookie, "{\"foo\":1,\"dailyGoalMin\":90}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(90, (await TestSupport.ReadJsonAsync(response)).GetProperty("dailyGoalMin").GetInt32());
    }

    [Fact]
    public async Task Patch_EmptyBody_IsBadRequest()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;
        using var request = TestSupport.Request(HttpMethod.Patch, "/api/settings", cookie);
        request.Content = new StringContent(string.Empty, Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_NonJsonContentType_IsUnsupportedMediaType()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;
        using var request = TestSupport.Request(HttpMethod.Patch, "/api/settings", cookie);
        request.Content = new StringContent("{\"dailyGoalMin\":90}", Encoding.UTF8, "text/plain");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal(60, (await GetSettings(client, cookie)).GetProperty("dailyGoalMin").GetInt32());
    }

    [Fact]
    public async Task Patch_DisplayName_TrimsKeepsVietnameseAndBlankOrNullClearsIt()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using (var set = await Patch(client, cookie, "{\"displayName\":\"  Nguyễn Văn Ánh  \"}"))
        {
            Assert.Equal("Nguyễn Văn Ánh", (await TestSupport.ReadJsonAsync(set)).GetProperty("displayName").GetString());
        }

        using (var blank = await Patch(client, cookie, "{\"displayName\":\"   \"}"))
        {
            Assert.Equal(JsonValueKind.Null, (await TestSupport.ReadJsonAsync(blank)).GetProperty("displayName").ValueKind);
        }

        using (await Patch(client, cookie, "{\"displayName\":\"Lan\"}"))
        {
        }

        using (var cleared = await Patch(client, cookie, "{\"displayName\":null}"))
        {
            Assert.Equal(JsonValueKind.Null, (await TestSupport.ReadJsonAsync(cleared)).GetProperty("displayName").ValueKind);
        }
    }

    [Fact]
    public async Task AC6_Patch_SavesIanaTimeZone_AndRejectsUnknownKeepingTheDefault()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var bad = await Patch(client, cookie, "{\"timeZone\":\"Mars/Olympus\"}");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal("Asia/Ho_Chi_Minh", (await GetSettings(client, cookie)).GetProperty("timeZone").GetString());

        using var good = await Patch(client, cookie, "{\"timeZone\":\"Asia/Tokyo\"}");
        Assert.Equal(HttpStatusCode.OK, good.StatusCode);
        Assert.Equal("Asia/Tokyo", (await GetSettings(client, cookie)).GetProperty("timeZone").GetString());
    }

    [Fact]
    public async Task Patch_SeveralFieldsAtOnce_ChangesAllOfThem()
    {
        var (factory, client, cookie) = await NewSpaceAsync();
        using var f = factory;
        using var c = client;

        using var response = await Patch(client, cookie, "{\"displayName\":\"Lan\",\"dailyGoalMin\":120,\"streakThresholdMin\":20,\"timeZone\":\"Asia/Bangkok\"}");

        var json = await TestSupport.ReadJsonAsync(response);
        Assert.Equal("Lan", json.GetProperty("displayName").GetString());
        Assert.Equal(120, json.GetProperty("dailyGoalMin").GetInt32());
        Assert.Equal(20, json.GetProperty("streakThresholdMin").GetInt32());
        Assert.Equal("Asia/Bangkok", json.GetProperty("timeZone").GetString());
    }
}
