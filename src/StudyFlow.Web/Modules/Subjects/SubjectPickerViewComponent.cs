using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace StudyFlow.Web.Modules.Subjects;

public sealed record SubjectPickerModel(string Name, Guid? Selected, string Label, string InputId, string ListId);

/// <summary>
/// O chon mon dung chung (ViewComponent cong khai cua module Subjects), goi theo ten trong Razor cua module khac:
/// <c>&lt;vc:subject-picker name="subjectId" selected="@Model.SubjectId" /&gt;</c>. Sinh mot o an <c>name</c> giu id mon
/// (rong la "Khong gan mon"); subject-picker.js lam phan con lai va ban su kien <c>sf:subject-change</c>.
/// </summary>
public sealed partial class SubjectPickerViewComponent : ViewComponent
{
    [GeneratedRegex("[^A-Za-z0-9_-]")]
    private static partial Regex UnsafeIdChars();

    public IViewComponentResult Invoke(string name, Guid? selected = null, string label = "Môn học")
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var key = UnsafeIdChars().Replace(name, "-");
        return View(new SubjectPickerModel(name, selected, label, $"sf-subject-{key}", $"sf-subject-{key}-list"));
    }
}
