using System.Net;

namespace StudyFlow.Integration.Tests.Platform;

/// <summary>UI shell cho trang /cai-dat (US-05 sẽ bổ sung biểu mẫu và sao lưu thật).</summary>
public sealed class SettingsPageMarkupTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Page_RendersGroupedCardShellAndUpcomingNotice()
    {
        using var client = TestSupport.NewClient(factory);
        using var response = await client.GetAsync("/cai-dat");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<h1 class=\"sf-page-title\">Cài đặt</h1>", html, StringComparison.Ordinal);
        Assert.Contains("sf-card", html, StringComparison.Ordinal);
        Assert.Contains("Hồ sơ &amp; Mục tiêu", html, StringComparison.Ordinal);
        Assert.Contains("Sao lưu &amp; Khôi phục", html, StringComparison.Ordinal);
        Assert.Contains("Sắp có ở US-05", html, StringComparison.Ordinal);
    }
}
