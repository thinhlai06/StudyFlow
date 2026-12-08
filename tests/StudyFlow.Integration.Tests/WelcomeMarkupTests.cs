using System.Net;

namespace StudyFlow.Integration.Tests;

/// <summary>US-02 AC 6 (gui mui gio), 7 (modal chao), 8 (banner): phan HTML do server sinh. Logic localStorage va Bootstrap kiem tay tren trinh duyet.</summary>
public sealed class WelcomeMarkupTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task NewSpace_RendersWelcomeModalBannerAndScript()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("data-new-space=\"true\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-welcome-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("modal-dialog-centered", html, StringComparison.Ordinal);
        Assert.Contains("Chào mừng đến StudyFlow", html, StringComparison.Ordinal);
        Assert.Contains("Không cần đăng ký. Dữ liệu lưu theo trình duyệt này; hãy sao lưu trong Cài đặt.", html, StringComparison.Ordinal);
        Assert.Contains("Tên hiển thị (tùy chọn)", html, StringComparison.Ordinal);
        Assert.Contains("maxlength=\"50\"", html, StringComparison.Ordinal);
        Assert.Contains("Bắt đầu", html, StringComparison.Ordinal);
        Assert.Contains("Bỏ qua", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-space-banner\"", html, StringComparison.Ordinal);
        Assert.Contains("alert alert-warning alert-dismissible", html, StringComparison.Ordinal);
        Assert.Contains("Không tìm thấy dữ liệu cũ của trình duyệt này, nên đã tạo không gian mới.", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/cai-dat\"", html, StringComparison.Ordinal);
        Assert.Contains("bi-exclamation-triangle", html, StringComparison.Ordinal);
        Assert.Contains("/platform/space.js", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExistingSpace_RendersNeitherModalNorBannerNorScript()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("data-new-space=\"false\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sf-welcome-modal", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sf-space-banner", html, StringComparison.Ordinal);
        Assert.DoesNotContain("/platform/space.js", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SpaceScript_IsServed_AndNeverUsesInnerHtmlForUserData()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/platform/space.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("studyflow.welcomed", js, StringComparison.Ordinal);
        Assert.Contains("/api/settings", js, StringComparison.Ordinal);
        Assert.Contains("resolvedOptions().timeZone", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PagesWithoutDatabase_StillRenderWithNoWelcomeMarkup()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);

        var html = await client.GetStringAsync("/lich");

        Assert.Contains("data-new-space=\"false\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sf-welcome-modal", html, StringComparison.Ordinal);
    }
}
