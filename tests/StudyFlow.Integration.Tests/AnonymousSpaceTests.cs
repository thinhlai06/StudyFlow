using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Integration.Tests;

/// <summary>US-02 AC 1, 2, 3, 10: cookie an danh, so dong Owners, 401 cho API, khong tao khong gian cho /health, file tinh, trang loi.</summary>
public sealed partial class AnonymousSpaceTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [GeneratedRegex("^studyflow_owner=[0-9a-f]{32};", RegexOptions.IgnoreCase)]
    private static partial Regex OwnerCookie32Hex();

    private StudyFlowWebFactory Factory(string? environment = null) => new(db.ConnectionString, migrateOnStartup: false, environment);

    [Fact]
    public async Task AC1_NewBrowser_GetsOwnerAndCookieWithRequiredAttributes()
    {
        using var factory = Factory("Production");
        using var client = TestSupport.NewClient(factory);
        var before = await TestSupport.CountOwnersAsync(db);

        using var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var header = TestSupport.SetCookieHeader(response);
        Assert.NotNull(header);
        Assert.Matches(OwnerCookie32Hex(), header);
        Assert.Contains("max-age=31536000", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", header, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before + 1, await TestSupport.CountOwnersAsync(db));

        Assert.True(OwnerCookie.TryParse(TestSupport.CookieValue(response), out var id));
        await using var context = db.CreateContext(Guid.Empty);
        var owner = await context.Set<Owner>().SingleAsync(o => o.Id == id);
        Assert.Equal("Asia/Ho_Chi_Minh", owner.TimeZone);
    }

    [Fact]
    public async Task AC1_InDevelopment_CookieIsNotSecure()
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/");

        var header = TestSupport.SetCookieHeader(response);
        Assert.NotNull(header);
        Assert.DoesNotContain("secure", header, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", header, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AC2_KnownCookie_ReusesOwner_AndRefreshesOnlyAfterOneHour()
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var before = await TestSupport.CountOwnersAsync(db);

        using (var again = await TestSupport.SendAsync(client, HttpMethod.Get, "/cai-dat", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, again.StatusCode);
            Assert.Null(TestSupport.SetCookieHeader(again));
            Assert.Equal(before, await TestSupport.CountOwnersAsync(db));
        }

        Assert.True(OwnerCookie.TryParse(cookie, out var id));
        await using (var context = db.CreateContext(Guid.Empty))
        {
            var owner = await context.Set<Owner>().SingleAsync(o => o.Id == id);
            owner.MarkSeen(DateTime.UtcNow.AddHours(-2));
            await context.SaveChangesAsync();
        }

        using var refreshed = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);

        Assert.Equal(cookie, TestSupport.CookieValue(refreshed));
        Assert.Equal(before, await TestSupport.CountOwnersAsync(db));
        await using var check = db.CreateContext(Guid.Empty);
        var seen = (await check.Set<Owner>().AsNoTracking().SingleAsync(o => o.Id == id)).LastSeenAt;
        Assert.True(seen > DateTime.UtcNow.AddMinutes(-5), $"LastSeenAt chua duoc lam moi: {seen:o}");
    }

    [Fact]
    public async Task AC3_UnknownWellFormedCookie_CreatesOwnerWithServerGeneratedId()
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);
        var clientId = Guid.NewGuid();
        var before = await TestSupport.CountOwnersAsync(db);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/", OwnerCookie.Format(clientId));

        var newValue = TestSupport.CookieValue(response);
        Assert.NotNull(newValue);
        Assert.NotEqual(OwnerCookie.Format(clientId), newValue);
        Assert.Equal(before + 1, await TestSupport.CountOwnersAsync(db));
        await using var context = db.CreateContext(Guid.Empty);
        Assert.False(await context.Set<Owner>().AnyAsync(o => o.Id == clientId));
    }

    [Theory]
    [InlineData("rac")]
    [InlineData("00000000000000000000000000000000")]
    [InlineData("zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")]
    [InlineData("0123456789abcdef0123456789abcdef00")]
    public async Task AC3_GarbageCookie_CreatesNewOwnerAndSetsCookie(string garbage)
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);
        var before = await TestSupport.CountOwnersAsync(db);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/", garbage);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(OwnerCookie.TryParse(TestSupport.CookieValue(response), out _));
        Assert.Equal(before + 1, await TestSupport.CountOwnersAsync(db));
    }

    [Theory]
    [InlineData("/health", HttpStatusCode.OK)]
    [InlineData("/css/site.css", HttpStatusCode.OK)]
    [InlineData("/lib/bootstrap/dist/js/bootstrap.bundle.min.js", HttpStatusCode.OK)]
    [InlineData("/loi/404", HttpStatusCode.NotFound)]
    [InlineData("/loi/500", HttpStatusCode.InternalServerError)]
    [InlineData("/khong-co-trang-nay", HttpStatusCode.NotFound)]
    public async Task AC10_HealthStaticFilesAndErrorPages_NeverCreateAnOwner(string path, HttpStatusCode expected)
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);
        var before = await TestSupport.CountOwnersAsync(db);

        using var response = await client.GetAsync(path);

        Assert.Equal(expected, response.StatusCode);
        Assert.Null(TestSupport.SetCookieHeader(response));
        Assert.Equal(before, await TestSupport.CountOwnersAsync(db));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("rac")]
    [InlineData("0123456789abcdef0123456789abcdef")] // dung dinh dang nhung khong co trong DB
    public async Task AC10_ApiWithoutValidSpace_Returns401ProblemDetails_AndCreatesNothing(string? cookie)
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);
        var before = await TestSupport.CountOwnersAsync(db);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(TestSupport.SetCookieHeader(response));
        var problem = await TestSupport.ReadJsonAsync(response);
        Assert.Equal(401, problem.GetProperty("status").GetInt32());
        Assert.Equal("Chưa có không gian. Hãy mở trang chủ trước.", problem.GetProperty("detail").GetString());
        Assert.True(problem.TryGetProperty("traceId", out _));
        Assert.Equal(before, await TestSupport.CountOwnersAsync(db));
    }

    [Fact]
    public async Task AC10_PatchApiWithoutCookie_Returns401AndCreatesNothing()
    {
        using var factory = Factory();
        using var client = TestSupport.NewClient(factory);
        var before = await TestSupport.CountOwnersAsync(db);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", null, "{\"displayName\":\"x\"}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, await TestSupport.CountOwnersAsync(db));
    }
}
