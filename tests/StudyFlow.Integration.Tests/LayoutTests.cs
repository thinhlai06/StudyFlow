using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace StudyFlow.Integration.Tests;

/// <summary>S0-12: layout chung, menu tu cac module, Bootstrap Icons vendored, trang loi than thien.</summary>
public sealed partial class LayoutTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    public static TheoryData<string, string> Pages => new()
    {
        { "/", "Hôm nay" },
        { "/lich", "Lịch" },
        { "/plan", "Plan" },
        { "/viec", "Việc" },
        { "/the", "Thẻ" },
        { "/tap-trung", "Tập trung" },
        { "/mon-hoc", "Môn học" },
        { "/cai-dat", "Cài đặt" },
    };

    [GeneratedRegex(@"<h1[\s>]")]
    private static partial Regex H1();

    [GeneratedRegex(@"(?:href|src)\s*=\s*""(?:https?:)?//", RegexOptions.IgnoreCase)]
    private static partial Regex ExternalUrl();

    [Theory]
    [MemberData(nameof(Pages))]
    public async Task EveryModulePage_RendersSharedLayoutWithOneH1(string path, string title)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<html lang=\"vi\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Điều hướng chính\"", html, StringComparison.Ordinal);
        Assert.Single(H1().Matches(html));
        Assert.Contains($"<h1", html, StringComparison.Ordinal);
        Assert.Contains(title, html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Sidebar_ListsAllEightItemsInOrderWithIconsFromEachModule()
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        var labels = new[] { "Hôm nay", "Lịch", "Plan", "Việc", "Thẻ", "Tập trung", "Môn học", "Cài đặt" };
        var icons = new[] { "bi-house", "bi-calendar3", "bi-flag", "bi-check2-square", "bi-card-text", "bi-stopwatch", "bi-journal-text", "bi-gear" };
        var navStart = html.IndexOf("aria-label=\"Điều hướng chính\"", StringComparison.Ordinal);
        var cursor = navStart;
        for (var i = 0; i < labels.Length; i++)
        {
            var next = html.IndexOf(icons[i], cursor, StringComparison.Ordinal);
            Assert.True(next > cursor, $"Thieu icon {icons[i]} cho muc {labels[i]} (hoac sai thu tu)");
            cursor = html.IndexOf(labels[i], next, StringComparison.Ordinal);
            Assert.True(cursor > next, $"Thieu muc menu {labels[i]}");
        }
    }

    [Theory]
    [InlineData("/", "Hôm nay")]
    [InlineData("/viec", "Việc")]
    public async Task Sidebar_MarksOnlyTheCurrentPage(string path, string label)
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(path);

        Assert.Single(Regex.Matches(html, "aria-current=\"page\""));
        Assert.Matches($"aria-current=\"page\"[^>]*>(?s:.*?){label}", html);
    }

    [Fact]
    public async Task Pages_DoNotDependOnAnyExternalHost()
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");

        Assert.DoesNotMatch(ExternalUrl(), html);
    }

    [Theory]
    [InlineData("/css/tokens.css")]
    [InlineData("/css/site.css")]
    [InlineData("/lib/bootstrap/dist/css/bootstrap.min.css")]
    [InlineData("/lib/bootstrap/dist/js/bootstrap.bundle.min.js")]
    [InlineData("/lib/bootstrap-icons/font/bootstrap-icons.min.css")]
    [InlineData("/lib/bootstrap-icons/font/fonts/bootstrap-icons.woff2")]
    public async Task StaticAssets_AreServedFromThisApp(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Tokens_DefineLightAndDarkThemes()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/tokens.css");

        Assert.Contains("--sf-primary: #4F46E5", css, StringComparison.Ordinal);
        Assert.Contains("[data-bs-theme=\"dark\"]", css, StringComparison.Ordinal);
        Assert.Contains("--sf-primary: #818CF8", css, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnknownUrl_ShowsFriendlyNotFoundPageWith404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/khong-co-trang-nay");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Không tìm thấy", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/\"", html, StringComparison.Ordinal);
        Assert.Single(H1().Matches(html));
    }

    [Fact]
    public async Task UnhandledException_ShowsFriendlyErrorPageWithoutStackTrace()
    {
        using var production = factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services => services.AddControllers().AddApplicationPart(typeof(ThrowingController).Assembly));
        });
        using var client = production.CreateClient();

        using var response = await client.GetAsync("/test-throw");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Đã có lỗi xảy ra", html, StringComparison.Ordinal);
        Assert.Contains("Mã tra cứu", html, StringComparison.Ordinal);
        Assert.Contains("Thử lại", html, StringComparison.Ordinal);
        Assert.DoesNotContain("boom-secret-detail", html, StringComparison.Ordinal);
        Assert.DoesNotContain("   at ", html, StringComparison.Ordinal);
    }
}
