using System.Net;
using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>
/// US-21 AC 1, 2, 3, 4, 5, 6, 10 (phan HTML/JS/CSS do server phuc vu) va #70 (cache-busting): trang /the co trang thai trong/tai/loi/luoi,
/// modal tao/sua kem SubjectPicker va Tuy chon on tap, modal xac nhan xoa nut Huy truoc, an nut cua US-23/US-24b.
/// </summary>
public sealed partial class CardsPageMarkupTests
{
    private static async Task<string> PageAsync()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);
        using var response = await client.GetAsync("/the");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task Page_HasTitleAddButtonAssets_AndHidesOutOfScopeButtons()
    {
        var html = await PageAsync();

        Assert.Contains("<h1 class=\"sf-page-title\">Thẻ ghi nhớ</h1>", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-add\"", html, StringComparison.Ordinal);
        Assert.Contains("Tạo bộ thẻ", html, StringComparison.Ordinal);
        Assert.Contains("/cards/cards.css", html, StringComparison.Ordinal);
        Assert.Contains("/cards/decks.js", html, StringComparison.Ordinal);
        Assert.Contains("/subjects/subjects.css", html, StringComparison.Ordinal);
        Assert.Contains("/subjects/subject-picker.js", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Nhập hàng loạt", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-review", html, StringComparison.Ordinal);
        Assert.Contains("Ôn ngay", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-toolbar\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-search\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-due-only\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-open", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_HasLoadingEmptyErrorListStates_AndDeckCardTemplate()
    {
        var html = await PageAsync();

        Assert.Contains("data-sf-state=\"loading\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-state=\"empty\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-state=\"error\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-state=\"list\"", html, StringComparison.Ordinal);
        Assert.Contains("Chưa có bộ thẻ", html, StringComparison.Ordinal);
        Assert.Contains("Thử lại", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-card\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-dist-bar", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-new", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-learn", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-due", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-heatmap\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-heatmap-grid\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-heatmap-prev\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-heatmap-today-year\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-heatmap-next\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-heatmap-stats\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("role=\"grid\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-heatmap-grid\" role=\"group\"", html, StringComparison.Ordinal);
        var heatmapPos = html.IndexOf("id=\"sf-review-heatmap\"", StringComparison.Ordinal);
        var decksPos = html.IndexOf("id=\"sf-decks\"", StringComparison.Ordinal);
        Assert.True(heatmapPos > 0 && decksPos > heatmapPos, "Ban do nhiet phai nam phia tren danh sach bo the de khong bi troi xuong duoi khi co nhieu bo the");
        Assert.Contains("data-sf-edit", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-delete", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CreateEditModal_HasNameDescriptionSubjectPickerAndCollapsedOptions()
    {
        var html = await PageAsync();

        Assert.Contains("id=\"sf-deck-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("modal-dialog-centered", html, StringComparison.Ordinal);
        Assert.Contains("Tên bộ (bắt buộc)", html, StringComparison.Ordinal);
        Assert.Contains("Mô tả", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-subject-picker", html, StringComparison.Ordinal);
        Assert.Contains("name=\"subjectId\"", html, StringComparison.Ordinal);
        Assert.Contains("Tùy chọn ôn tập", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-new-per-day\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-review-per-day\"", html, StringComparison.Ordinal);
        Assert.Contains("invalid-feedback", html, StringComparison.Ordinal);
        Assert.Contains("Lưu", html, StringComparison.Ordinal);
        Assert.Contains("Hủy", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeleteModal_HasCancelFirstAndDangerConfirm_AndToastRegionExists()
    {
        var html = await PageAsync();

        Assert.Contains("id=\"sf-deck-delete-modal\"", html, StringComparison.Ordinal);
        var cancel = html.IndexOf("id=\"sf-deck-delete-cancel\"", StringComparison.Ordinal);
        var confirm = html.IndexOf("id=\"sf-deck-delete-confirm\"", StringComparison.Ordinal);
        Assert.True(cancel > 0 && confirm > cancel, "Nut Huy phai dung truoc nut Xoa de nhan focus truoc");
        Assert.Contains("btn btn-danger", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-deck-toasts\"", html, StringComparison.Ordinal);
        Assert.Contains("toast-container", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Assets_AreServed_AndDecksScriptNeverUsesInnerHtmlForUserData()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var cssResponse = await client.GetAsync("/cards/cards.css");
        using var jsResponse = await client.GetAsync("/cards/decks.js");
        using var heatmapJsResponse = await client.GetAsync("/cards/heatmap.js");
        var css = await cssResponse.Content.ReadAsStringAsync();
        var js = await jsResponse.Content.ReadAsStringAsync();
        var heatmapJs = await heatmapJsResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, cssResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, jsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, heatmapJsResponse.StatusCode);
        Assert.Contains("var(--sf-", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-radius-xl)", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-surface-hover)", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-success-tint)", css, StringComparison.Ordinal);
        Assert.Contains("var(--sf-warning-tint)", css, StringComparison.Ordinal);
        var cssNormalized = css.Replace("\r\n", "\n");
        Assert.Contains("var(--sf-danger-tint)", css, StringComparison.Ordinal);
        Assert.Contains("tabular-nums", css, StringComparison.Ordinal);
        Assert.Contains("min-height: 44px", css, StringComparison.Ordinal);
        Assert.Contains(".sf-dist-mature {\n  background: var(--sf-success);\n}", cssNormalized, StringComparison.Ordinal);
        Assert.Contains(".sf-dist-learning {\n  background: var(--sf-warning);\n}", cssNormalized, StringComparison.Ordinal);
        Assert.Contains(".sf-dist-new {\n  background: var(--sf-primary);\n}", cssNormalized, StringComparison.Ordinal);
        Assert.DoesNotContain("\n.btn-icon {", cssNormalized, StringComparison.Ordinal);
        Assert.Contains("overflow-wrap: break-word;", cssNormalized, StringComparison.Ordinal);
        Assert.Contains(".sf-review-inline-error[hidden]", cssNormalized, StringComparison.Ordinal);
        Assert.Contains(".sf-deck-queue", cssNormalized, StringComparison.Ordinal);
        Assert.Contains(".sf-heatmap-grid", cssNormalized, StringComparison.Ordinal);
        Assert.Contains(".sf-heatmap-cell[data-level=\"4\"]", cssNormalized, StringComparison.Ordinal);
        Assert.Contains("position: sticky;", cssNormalized, StringComparison.Ordinal);
        Assert.DoesNotMatch(HexColorRegex(), css);
        Assert.Contains("/api/decks", js, StringComparison.Ordinal);
        Assert.Contains("todayQueue", js, StringComparison.Ordinal);
        Assert.Contains("/api/review/heatmap", heatmapJs, StringComparison.Ordinal);
        Assert.Contains("AbortController", heatmapJs, StringComparison.Ordinal);
        Assert.Contains("ArrowRight", heatmapJs, StringComparison.Ordinal);
        Assert.Contains("scrollLeft", heatmapJs, StringComparison.Ordinal);
        Assert.DoesNotContain("role', 'gridcell'", heatmapJs, StringComparison.Ordinal);
        Assert.Contains("textContent", heatmapJs, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", heatmapJs, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", heatmapJs, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", heatmapJs, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", heatmapJs, StringComparison.Ordinal);
        Assert.Contains("/api/subjects", js, StringComparison.Ordinal);
        Assert.Contains("aria-busy", js, StringComparison.Ordinal);
        Assert.Contains("keypress", js, StringComparison.Ordinal);
        Assert.Contains("data-sf-deck-icon", js, StringComparison.Ordinal);
        Assert.Contains("sf-deck-subject-dot", js, StringComparison.Ordinal);
        Assert.Contains("colorHex", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_UsesBootstrapIconsWithoutInlineSvg_AndStyledDistLegend()
    {
        var html = await PageAsync();

        Assert.DoesNotContain("<svg", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("bi-card-text", html, StringComparison.Ordinal);
        Assert.Contains("sf-dist-dot", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-deck-icon", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-cards-guide\"", html, StringComparison.Ordinal);
        Assert.Contains("lặp lại ngắt quãng", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_AppendsCacheBustingVersionToCardsAssets()
    {
        var html = await PageAsync();

        Assert.Matches(CardsCssVersionRegex(), html);
        Assert.Matches(DecksJsVersionRegex(), html);
        Assert.Matches(HeatmapJsVersionRegex(), html);
    }

    [GeneratedRegex(@"#[0-9a-fA-F]{3,8}\b")]
    private static partial Regex HexColorRegex();

    [GeneratedRegex(@"/cards/cards\.css\?v=[A-Za-z0-9_-]+")]
    private static partial Regex CardsCssVersionRegex();

    [GeneratedRegex(@"/cards/decks\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex DecksJsVersionRegex();

    [GeneratedRegex(@"/cards/heatmap\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex HeatmapJsVersionRegex();
}
