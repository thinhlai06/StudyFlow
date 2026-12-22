using System.Net;
using System.Text.RegularExpressions;

namespace StudyFlow.Integration.Tests.Platform;

/// <summary>US-05 AC 1, 5, 6, 7: bieu mau Ho so & Muc tieu tren /cai-dat, giu the Sao luu cho US-06 va settings.js an toan DOM.</summary>
public sealed partial class SettingsPageMarkupTests(StudyFlowWebFactory factory) : IClassFixture<StudyFlowWebFactory>
{
    [Fact]
    public async Task Page_RendersProfileGoalsFormAndBackupPlaceholder_WithoutInlineSvg()
    {
        using var client = TestSupport.NewClient(factory);
        using var response = await client.GetAsync("/cai-dat");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<h1 class=\"sf-page-title\">Cài đặt</h1>", html, StringComparison.Ordinal);
        Assert.Contains("sf-card", html, StringComparison.Ordinal);
        Assert.Contains("Hồ sơ &amp; Mục tiêu", html, StringComparison.Ordinal);
        Assert.Contains("Sao lưu &amp; Khôi phục", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Sắp có ở US-05", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Sắp có ở US-06", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-download\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-health\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-health-badge\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-health-records\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-health-last\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-file\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-preview-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-backup-restore-confirm\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-erase-input\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-erase-submit\"", html, StringComparison.Ordinal);
        Assert.Contains("XÓA TOÀN BỘ", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-loading\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-tz-feedback\"", html, StringComparison.Ordinal);
        Assert.Contains("sf-settings-stack", html, StringComparison.Ordinal);
        Assert.Matches(SettingsCssVersionRegex(), html);
        Assert.Matches(BackupJsVersionRegex(), html);

        var mainStart = html.IndexOf("<div class=\"sf-settings-stack\"", StringComparison.Ordinal);
        Assert.True(mainStart > 0);
        Assert.DoesNotContain("style=\"max-width", html[mainStart..], StringComparison.Ordinal);
        Assert.DoesNotContain("style=\"border-color", html[mainStart..], StringComparison.Ordinal);
        Assert.DoesNotContain("<svg", html, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("id=\"sf-settings-form\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-display-name\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-daily-goal\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-streak-threshold\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-timezone\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-detect-tz\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-save\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-settings-dirty\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-btn-icon", html, StringComparison.Ordinal);
        Assert.Contains("Tự nhận theo trình duyệt", html, StringComparison.Ordinal);
        Assert.Contains("Lưu cài đặt", html, StringComparison.Ordinal);
        Assert.Contains("10 đến 720 phút", html, StringComparison.Ordinal);
        Assert.Contains("1 đến 120 phút", html, StringComparison.Ordinal);
        Assert.Contains("Asia/Ho_Chi_Minh", html, StringComparison.Ordinal);
        Assert.Contains("class=\"alert alert-danger mt-4 mb-0\" id=\"sf-settings-load-error\"", html, StringComparison.Ordinal);
        Assert.Matches(SettingsJsVersionRegex(), html);
    }

    [Fact]
    public async Task SettingsScript_IsServed_UsesSafeDomOnly_AndTargetsSettingsApi()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/platform/settings.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/settings", js, StringComparison.Ordinal);
        Assert.Contains("PATCH", js, StringComparison.Ordinal);
        Assert.Contains("application/json", js, StringComparison.Ordinal);
        Assert.Contains("Intl.DateTimeFormat", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BackupScript_IsServed_UsesSafeDomOnly_AndTargetsBackupAndEraseApis()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/platform/backup.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/backup/status", js, StringComparison.Ordinal);
        Assert.Contains("/api/backup/preview", js, StringComparison.Ordinal);
        Assert.Contains("/api/backup/restore", js, StringComparison.Ordinal);
        Assert.Contains("/api/data/erase", js, StringComparison.Ordinal);
        Assert.Contains("studyflow.backup.lastAt", js, StringComparison.Ordinal);
        Assert.Contains("Đã sao lưu gần đây", js, StringComparison.Ordinal);
        Assert.Contains("Nên sao lưu", js, StringComparison.Ordinal);
        Assert.Contains("XÓA TOÀN BỘ", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TodayBackupNudge_MarkupAndScript_UseSafeDomOnly_And44pxActions()
    {
        using var client = TestSupport.NewClient(factory);

        using var todayRes = await client.GetAsync("/");
        var todayHtml = await todayRes.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, todayRes.StatusCode);
        Assert.Contains("id=\"sf-backup-nudge\"", todayHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-backup-nudge-download", todayHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-backup-nudge-dismiss", todayHtml, StringComparison.Ordinal);
        Assert.Contains("Nhắc lại sau 7 ngày", todayHtml, StringComparison.Ordinal);
        Assert.Contains("/platform/backup-nudge.js?v=", todayHtml, StringComparison.Ordinal);

        using var jsRes = await client.GetAsync("/platform/backup-nudge.js");
        Assert.Equal(HttpStatusCode.OK, jsRes.StatusCode);
        var js = await jsRes.Content.ReadAsStringAsync();
        Assert.Contains("/api/backup/status", js, StringComparison.Ordinal);
        Assert.Contains("studyflow.backup.lastAt", js, StringComparison.Ordinal);
        Assert.Contains("studyflow.backup.nudgeDismissedUntil", js, StringComparison.Ordinal);
        Assert.Contains("MIN_RECORDS = 15", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);

        using var cssRes = await client.GetAsync("/today/today.css");
        var css = await cssRes.Content.ReadAsStringAsync();
        Assert.Contains(".sf-backup-nudge", css, StringComparison.Ordinal);
        Assert.Contains(".sf-backup-nudge-btn", css, StringComparison.Ordinal);
        var nudgeIdx = css.IndexOf(".sf-backup-nudge-btn", StringComparison.Ordinal);
        Assert.True(nudgeIdx > 0 && css[nudgeIdx..].Contains("min-height: 44px;", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SubjectsAndPickerScripts_ExposeSetValueSpellcheckAndFocusDeepLink()
    {
        using var client = factory.CreateClient();

        var pickerJs = await client.GetStringAsync("/subjects/subject-picker.js");
        Assert.Contains("Picker.prototype.setValue", pickerJs, StringComparison.Ordinal);
        Assert.Contains("spellcheck", pickerJs, StringComparison.Ordinal);

        var subjectsJs = await client.GetStringAsync("/subjects/subjects.js");
        Assert.Contains("/tap-trung?subjectId=", subjectsJs, StringComparison.Ordinal);
        Assert.Contains("btn-icon-danger", await client.GetStringAsync("/mon-hoc"), StringComparison.Ordinal);
    }

    [GeneratedRegex(@"/platform/settings\.css\?v=[A-Za-z0-9_-]+")]
    private static partial Regex SettingsCssVersionRegex();

    [GeneratedRegex(@"/platform/settings\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex SettingsJsVersionRegex();

    [GeneratedRegex(@"/platform/backup\.js\?v=[A-Za-z0-9_-]+")]
    private static partial Regex BackupJsVersionRegex();
}
