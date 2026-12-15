using System.Net;
using System.Text.RegularExpressions;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Integration.Tests.Subjects;

/// <summary>
/// US-04 AC 1, 2, 3, 5, 7 (phan HTML do server sinh): trang /mon-hoc co du ba trang thai, modal them/sua/xoa, luoi 8 mau co nhan.
/// Logic JavaScript (goi API, ve danh sach, focus, toast) kiem tay tren trinh duyet.
/// </summary>
public sealed class SubjectsPageMarkupTests
{
    private static async Task<string> PageAsync()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = TestSupport.NewClient(factory);
        using var response = await client.GetAsync("/mon-hoc");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task Page_HasTitleAddButtonAndAssets()
    {
        var html = await PageAsync();

        Assert.Contains("<h1 class=\"sf-page-title\">Môn học</h1>", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-subject-add\"", html, StringComparison.Ordinal);
        Assert.Contains("Thêm môn", html, StringComparison.Ordinal);
        Assert.Contains("/subjects/subjects.css", html, StringComparison.Ordinal);
        Assert.Contains("/subjects/subjects.js", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_HasLoadingEmptyErrorAndListStates()
    {
        var html = await PageAsync();

        Assert.Contains("data-sf-state=\"loading\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-state=\"empty\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-state=\"error\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-state=\"list\"", html, StringComparison.Ordinal);
        Assert.Contains("Chưa có môn học", html, StringComparison.Ordinal);
        Assert.Contains("Thêm môn học đầu tiên để phân loại lịch, việc, thẻ và giờ học.", html, StringComparison.Ordinal);
        Assert.Contains("Không tải được danh sách môn.", html, StringComparison.Ordinal);
        Assert.Contains("Thử lại", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-subject-row\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task EditModal_HasNameFieldColorGridAndButtons()
    {
        var html = await PageAsync();

        Assert.Contains("id=\"sf-subject-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("modal-dialog-centered", html, StringComparison.Ordinal);
        Assert.Contains("Tên môn (bắt buộc)", html, StringComparison.Ordinal);
        Assert.Contains("maxlength=\"100\"", html, StringComparison.Ordinal);
        Assert.Contains("invalid-feedback", html, StringComparison.Ordinal);
        Assert.Contains("Lưu", html, StringComparison.Ordinal);
        Assert.Contains("Hủy", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ColorGrid_HasOneNamedRadioPerPaletteColor()
    {
        var html = await PageAsync();

        foreach (var color in SubjectPalette.Colors)
        {
            Assert.Contains($"type=\"radio\" name=\"colorHex\" value=\"{color}\"", html, StringComparison.Ordinal);
        }

        Assert.Equal(8, System.Text.RegularExpressions.Regex.Count(html, "name=\"colorHex\""));
        foreach (var name in new[] { "Xanh dương", "Hồng", "Lục", "Cam", "Tím", "Đỏ", "Xanh ngọc", "Lục nhạt" })
        {
            Assert.Contains(name, html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task DeleteModal_HasConfirmButtonsAndCancelFirst()
    {
        var html = await PageAsync();

        Assert.Contains("id=\"sf-subject-delete-modal\"", html, StringComparison.Ordinal);
        Assert.Contains("Xóa môn", html, StringComparison.Ordinal);
        var cancel = html.IndexOf("id=\"sf-subject-delete-cancel\"", StringComparison.Ordinal);
        var confirm = html.IndexOf("id=\"sf-subject-delete-confirm\"", StringComparison.Ordinal);
        Assert.True(cancel > 0 && confirm > cancel, "Nut Huy phai dung truoc nut Xoa de nhan focus truoc");
        Assert.Contains("btn btn-danger", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_HasAToastRegionForResults()
    {
        var html = await PageAsync();

        Assert.Contains("id=\"sf-subject-toasts\"", html, StringComparison.Ordinal);
        Assert.Contains("toast-container", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PageScript_IsServed_AndNeverUsesInnerHtmlForUserData()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/subjects/subjects.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/subjects", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Page_AppendsCacheBustingVersionToSubjectsAssets()
    {
        var html = await PageAsync();

        Assert.Matches(@"/subjects/subjects\.css\?v=[A-Za-z0-9_-]+", html);
        Assert.Matches(@"/subjects/subjects\.js\?v=[A-Za-z0-9_-]+", html);
    }

    [Fact]
    public async Task Page_UsesCardGridTemplateAndStatTiles()
    {
        var html = await PageAsync();
        Assert.Contains("sf-subject-grid", html, StringComparison.Ordinal);
        Assert.Contains("sf-subject-card", html, StringComparison.Ordinal);

        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();
        var css = await client.GetStringAsync("/subjects/subjects.css");

        Assert.Contains(".sf-subject-grid", css, StringComparison.Ordinal);
        Assert.Contains("grid-template-columns", css, StringComparison.Ordinal);
        Assert.Contains(".sf-subject-card", css, StringComparison.Ordinal);
    }
}
