using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace StudyFlow.Integration.Tests.Subjects;

/// <summary>Chi dung de dung ViewComponent SubjectPicker nhu mot module khac se goi no (theo ten), khong can form that.</summary>
[Route("test-subject-picker")]
public sealed class SubjectPickerHostController : Controller
{
    [HttpGet("")]
    public IActionResult Render(string name = "subjectId", Guid? selected = null, string? label = null) =>
        label is null
            ? ViewComponent("SubjectPicker", new { name, selected })
            : ViewComponent("SubjectPicker", new { name, selected, label });
}

/// <summary>US-04 AC 6 (phan khung): ViewComponent goi theo ten ra dung markup; subject-picker.js va subjects.css duoc phuc vu. Hanh vi ban phim, tao nhanh kiem tay tren trinh duyet.</summary>
public sealed class SubjectPickerTests
{
    private static HttpClient NewClient(StudyFlowWebFactory factory) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddControllersWithViews().AddApplicationPart(typeof(SubjectPickerHostController).Assembly))).CreateClient();

    [Fact]
    public async Task Component_RendersHiddenInputComboboxAndLabel()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = NewClient(factory);
        var id = Guid.NewGuid();

        var html = await client.GetStringAsync($"/test-subject-picker?name=subjectId&selected={id}");

        Assert.Contains("data-sf-subject-picker", html, StringComparison.Ordinal);
        Assert.Contains($"<input type=\"hidden\" name=\"subjectId\" value=\"{id}\"", html, StringComparison.Ordinal);
        Assert.Contains("role=\"combobox\"", html, StringComparison.Ordinal);
        Assert.Contains("role=\"listbox\"", html, StringComparison.Ordinal);
        Assert.Contains("for=\"sf-subject-subjectId\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-subject-subjectId\"", html, StringComparison.Ordinal);
        Assert.Contains("Môn học", html, StringComparison.Ordinal);
        Assert.Contains("placeholder=\"Không gắn môn\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-subject-clear", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Component_WithoutSelection_HasAnEmptyValue()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = NewClient(factory);

        var html = await client.GetStringAsync("/test-subject-picker?name=subjectId");

        Assert.Contains("<input type=\"hidden\" name=\"subjectId\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("value=\"00000000", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Component_UsesTheGivenLabel_AndNeutralizesUnsafeCharactersInIds()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = NewClient(factory);

        var html = await client.GetStringAsync("/test-subject-picker?name=Event.Subject[0]&label=M%C3%B4n%20thi");

        Assert.Contains("Môn thi", html, StringComparison.Ordinal);
        Assert.Contains("name=\"Event.Subject[0]\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-subject-Event-Subject-0-\"", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Assets_AreServed_AndTheScriptNeverUsesInnerHtmlForUserData()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var css = await client.GetAsync("/subjects/subjects.css");
        using var scriptResponse = await client.GetAsync("/subjects/subject-picker.js");
        var js = await scriptResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, css.StatusCode);
        Assert.Equal(HttpStatusCode.OK, scriptResponse.StatusCode);
        Assert.Contains("sf:subject-change", js, StringComparison.Ordinal);
        Assert.Contains("/api/subjects", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        foreach (var color in new[] { "#2563EB", "#DB2777", "#059669", "#D97706", "#7C3AED", "#DC2626", "#0891B2", "#65A30D" })
        {
            Assert.Contains(color, js, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Stylesheet_MapsEveryLightPaletteColorToItsDarkColor()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/subjects/subjects.css");

        var pairs = new Dictionary<string, string>
        {
            ["#2563EB"] = "#60A5FA", ["#DB2777"] = "#F472B6", ["#059669"] = "#34D399", ["#D97706"] = "#FBBF24",
            ["#7C3AED"] = "#A78BFA", ["#DC2626"] = "#F87171", ["#0891B2"] = "#22D3EE", ["#65A30D"] = "#A3E635",
        };
        foreach (var (light, dark) in pairs)
        {
            Assert.Contains($"[data-subject-color=\"{light}\"] {{ --sf-subject: {light}; }}", css, StringComparison.Ordinal);
            Assert.Contains($"[data-bs-theme=\"dark\"] [data-subject-color=\"{light}\"] {{ --sf-subject: {dark}; }}", css, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task PickerAssets_AppendCacheBustingVersion()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync("/the");

        Assert.Matches(@"/subjects/subjects\.css\?v=[A-Za-z0-9_-]+", html);
        Assert.Matches(@"/subjects/subject-picker\.js\?v=[A-Za-z0-9_-]+", html);
    }

    [Fact]
    public async Task Stylesheet_Enforces44pxMinimumHeightOnPickerInput()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        var css = await client.GetStringAsync("/subjects/subjects.css");

        Assert.Matches(@"\.sf-subject-control\s*>\s*\.form-control\s*\{[^}]*min-height:\s*44px;", css);
    }
}
