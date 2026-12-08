using Microsoft.AspNetCore.Mvc;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Web.Modules.Subjects;

public sealed record SubjectColorOption(string Hex, string Name);

public sealed record SubjectsPageModel(IReadOnlyList<SubjectColorOption> Colors);

/// <summary>Trang /mon-hoc (US-04). Chi dung khung HTML; du lieu do subjects.js lay tu /api/subjects.</summary>
[Route("mon-hoc")]
public sealed class SubjectsController : Controller
{
    // Ten goi cua 8 mau theo dung thu tu SubjectPalette.Colors (docs/ux/design-tokens.md); dung lam nhan truy cap cho nut chon mau.
    private static readonly string[] ColorNames =
        ["Xanh dương", "Hồng", "Lục", "Cam", "Tím", "Đỏ", "Xanh ngọc", "Lục nhạt"];

    [HttpGet("")]
    public IActionResult Index()
    {
        var colors = SubjectPalette.Colors.Select((hex, i) => new SubjectColorOption(hex, ColorNames[i])).ToList();
        return View(new SubjectsPageModel(colors));
    }
}
