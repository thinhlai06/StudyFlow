using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace StudyFlow.Integration.Tests;

/// <summary>US-03 (P1) AC 3: header X-StudyFlow-Version co o moi response, theo APP_VERSION, mac dinh "dev".</summary>
public sealed class VersionHeaderTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private const string VersionHeader = "X-StudyFlow-Version";

    private (StudyFlowWebFactory Base, WebApplicationFactory<Program> App) CreateFactory(
        bool overrideVersion = false,
        string? appVersion = null)
    {
        var baseFactory = new StudyFlowWebFactory(db.ConnectionString);
        if (!overrideVersion)
        {
            return (baseFactory, baseFactory);
        }

        var customized = baseFactory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["APP_VERSION"] = appVersion,
                })));

        return (baseFactory, customized);
    }

    private static string GetSingleVersionHeader(HttpResponseMessage response)
    {
        Assert.True(
            response.Headers.TryGetValues(VersionHeader, out var values),
            $"Thieu header {VersionHeader} cho {response.RequestMessage?.RequestUri}");

        return Assert.Single(values);
    }

    [Fact]
    public async Task AC3_DefaultVersionIsDev_AcrossHealthHomeSettings401AndStaticFiles()
    {
        var (baseFactory, factory) = CreateFactory(overrideVersion: true, appVersion: null);
        using var _ = baseFactory;
        using var __ = ReferenceEquals(baseFactory, factory) ? null : factory;
        using var client = TestSupport.NewClient(factory);

        using (var health = await client.GetAsync("/health"))
        {
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            Assert.Equal("dev", GetSingleVersionHeader(health));
        }

        string cookie;
        using (var home = await client.GetAsync("/"))
        {
            Assert.Equal(HttpStatusCode.OK, home.StatusCode);
            Assert.Equal("dev", GetSingleVersionHeader(home));
            cookie = TestSupport.CookieValue(home)
                ?? throw new InvalidOperationException("Trang chu khong dat cookie.");
        }

        using (var settingsOk = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, settingsOk.StatusCode);
            Assert.Equal("dev", GetSingleVersionHeader(settingsOk));
        }

        using (var settingsUnauthorized = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie: null))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, settingsUnauthorized.StatusCode);
            Assert.Equal("dev", GetSingleVersionHeader(settingsUnauthorized));
        }

        using (var staticCss = await client.GetAsync("/css/site.css"))
        {
            Assert.Equal(HttpStatusCode.OK, staticCss.StatusCode);
            Assert.Equal("dev", GetSingleVersionHeader(staticCss));
        }
    }

    [Fact]
    public async Task AC3_ConfiguredAppVersion_IsReturnedOnAllResponsesIncluding401AndStaticFiles()
    {
        const string sha = "0123456789abcdef0123456789abcdef01234567";
        var (baseFactory, factory) = CreateFactory(overrideVersion: true, appVersion: sha);
        using var _ = baseFactory;
        using var __ = factory;
        using var client = TestSupport.NewClient(factory);

        using (var health = await client.GetAsync("/health"))
        {
            Assert.Equal(HttpStatusCode.OK, health.StatusCode);
            Assert.Equal(sha, GetSingleVersionHeader(health));
        }

        string cookie;
        using (var home = await client.GetAsync("/"))
        {
            Assert.Equal(HttpStatusCode.OK, home.StatusCode);
            Assert.Equal(sha, GetSingleVersionHeader(home));
            cookie = TestSupport.CookieValue(home)
                ?? throw new InvalidOperationException("Trang chu khong dat cookie.");
        }

        using (var settingsOk = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, settingsOk.StatusCode);
            Assert.Equal(sha, GetSingleVersionHeader(settingsOk));
        }

        using (var settingsUnauthorized = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/settings", cookie: null))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, settingsUnauthorized.StatusCode);
            Assert.Equal(sha, GetSingleVersionHeader(settingsUnauthorized));
        }

        using (var staticCss = await client.GetAsync("/css/site.css"))
        {
            Assert.Equal(HttpStatusCode.OK, staticCss.StatusCode);
            Assert.Equal(sha, GetSingleVersionHeader(staticCss));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AC3_BlankAppVersion_FallsBackToDev_WithoutLeakingOtherEnvironment(string blank)
    {
        var (baseFactory, factory) = CreateFactory(overrideVersion: true, appVersion: blank);
        using var _ = baseFactory;
        using var __ = factory;
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var value = GetSingleVersionHeader(response);
        Assert.Equal("dev", value);
        Assert.DoesNotContain("Host=", value, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Password", value, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AC3_DefaultUnsetEnvironment_ReturnsDev()
    {
        var (baseFactory, factory) = CreateFactory(overrideVersion: false);
        using var _ = baseFactory;
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var expected = Environment.GetEnvironmentVariable("APP_VERSION");
        expected = string.IsNullOrWhiteSpace(expected) ? "dev" : expected.Trim();
        Assert.Equal(expected, GetSingleVersionHeader(response));
    }
}
