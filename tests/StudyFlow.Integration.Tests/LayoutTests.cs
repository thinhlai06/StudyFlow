using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Integration.Tests;

/// <summary>S0-12: layout chung, menu tu cac module, Bootstrap Icons vendored, trang loi than thien.</summary>
public sealed partial class LayoutTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    public static TheoryData<string, string> Pages => new()
    {
        { "/", "Hôm nay" },
        { "/lich", "Lịch" },
        { "/plan", "Kế hoạch" },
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

        var labels = new[] { "Hôm nay", "Lịch", "Kế hoạch", "Việc", "Thẻ", "Tập trung", "Môn học", "Cài đặt" };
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

    [Fact]
    public async Task Sidebar_GroupsNavigationIntoStudyAndOrganizationSections()
    {
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/");
        var navStart = html.IndexOf("aria-label=\"Điều hướng chính\"", StringComparison.Ordinal);
        Assert.True(navStart >= 0);

        var studyHeading = html.IndexOf("Học tập", navStart, StringComparison.Ordinal);
        var todayLink = html.IndexOf("Hôm nay", navStart, StringComparison.Ordinal);
        var focusLink = html.IndexOf("Tập trung", navStart, StringComparison.Ordinal);
        var orgHeading = html.IndexOf("Tổ chức", navStart, StringComparison.Ordinal);
        var subjectsLink = html.IndexOf("Môn học", navStart, StringComparison.Ordinal);
        var settingsLink = html.IndexOf("Cài đặt", navStart, StringComparison.Ordinal);

        Assert.True(studyHeading > navStart && todayLink > studyHeading && focusLink > todayLink);
        Assert.True(orgHeading > focusLink && subjectsLink > orgHeading && settingsLink > subjectsLink);
        Assert.Contains("sf-sidebar-footer", html, StringComparison.Ordinal);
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
    [InlineData("/fonts/be-vietnam-pro-400-vietnamese.woff2")]
    [InlineData("/fonts/be-vietnam-pro-700-latin.woff2")]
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

        Assert.Contains("--sf-primary: #1967D2", css, StringComparison.Ordinal);
        Assert.Contains("[data-bs-theme=\"dark\"]", css, StringComparison.Ordinal);
        Assert.Contains("--sf-primary: #58A6FF", css, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Tokens_DefineStudioPaletteSurfaceAndGlowVariables()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/tokens.css");

        foreach (var expected in new[]
        {
            "--sf-bg: #F7F8FA",
            "--sf-sidebar-bg: #F1F3F6",
            "--sf-shadow-card:",
            "--sf-glow:",
            "--sf-glow-break:",
            "--sf-bg: #0D1117",
            "--sf-sidebar-bg: #090D12",
            "--sf-surface: #161B22",
        })
        {
            Assert.Contains(expected, css, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task SiteCss_DefinesSharedCardSegmentedChipAndSidebarClasses()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/site.css");

        foreach (var selector in new[]
        {
            ".sf-card",
            "var(--sf-shadow-card)",
            ".sf-segmented",
            ".sf-chip",
            ".sf-nav-group-label",
            ".sf-sidebar-footer",
        })
        {
            Assert.Contains(selector, css, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Tokens_DefineAccessibleSubtlePrimaryHoverAndSecondaryMappings()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/tokens.css");

        foreach (var expected in new[]
        {
            "--sf-subtle: #667085",
            "--sf-primary-hover: #79B8FF",
            "--bs-secondary-bg: var(--sf-surface-alt)",
            "--bs-secondary-rgb: 75, 85, 99",
            "--bs-secondary-rgb: 156, 163, 175",
        })
        {
            Assert.Contains(expected, css, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task SiteCss_PreventsBootstrapDarkModeLeakageOnCardsFormsAndDisabledButtons()
    {
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/css/site.css");

        foreach (var expected in new[]
        {
            ".sf-card,\n.card",
            ".form-control:disabled",
            ".form-check-input:checked",
            "--bs-btn-disabled-color: var(--sf-muted)",
            ".sf-nav-groups",
            "flex-shrink: 0",
        })
        {
            var normalizedCss = css.Replace("\r\n", "\n", StringComparison.Ordinal);
            Assert.Contains(expected, normalizedCss, StringComparison.Ordinal);
        }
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

    [Fact]
    public async Task FaviconSvg_IsServedWithSvgContentType()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/favicon.svg");
        var svg = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<svg", svg, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SharedLayout_HasVersionedFaviconAndAllInternalAssets()
    {
        using var newSpaceFactory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IOwnerResolver>();
                services.AddScoped<IOwnerResolver, NewOwnerResolver>();
            }));
        using var client = newSpaceFactory.CreateClient();

        var html = await client.GetStringAsync("/");

        Assert.Matches(@"<link\s+[^>]*rel=""icon""[^>]*href=""/favicon\.svg\?v=[A-Za-z0-9_-]+""", html);
        foreach (var asset in new[]
        {
            "/js/theme-init.js",
            "/lib/bootstrap/dist/css/bootstrap.min.css",
            "/lib/bootstrap-icons/font/bootstrap-icons.min.css",
            "/css/tokens.css",
            "/css/site.css",
            "/lib/bootstrap/dist/js/bootstrap.bundle.min.js",
            "/platform/space.js",
        })
        {
            Assert.Matches($@"{Regex.Escape(asset)}\?v=[A-Za-z0-9_-]+", html);
        }
    }

    [Fact]
    public async Task BareLayout_HasVersionedFaviconAndAllInternalAssets()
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
        Assert.Matches(@"<link\s+[^>]*rel=""icon""[^>]*href=""/favicon\.svg\?v=[A-Za-z0-9_-]+""", html);
        foreach (var asset in new[]
        {
            "/js/theme-init.js",
            "/lib/bootstrap/dist/css/bootstrap.min.css",
            "/lib/bootstrap-icons/font/bootstrap-icons.min.css",
            "/css/tokens.css",
            "/css/site.css",
        })
        {
            Assert.Matches($@"{Regex.Escape(asset)}\?v=[A-Za-z0-9_-]+", html);
        }
    }

    private sealed class NewOwnerResolver : IOwnerResolver
    {
        public Task<OwnerResolution?> ResolveAsync(string? cookieValue, bool allowCreate, CancellationToken cancellationToken) =>
            Task.FromResult<OwnerResolution?>(new OwnerResolution(StudyFlowWebFactory.FakeOwnerId, IsNew: true, ShouldRefreshCookie: true));
    }
}
