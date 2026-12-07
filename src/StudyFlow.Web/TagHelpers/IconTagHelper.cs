using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace StudyFlow.Web.TagHelpers;

/// <summary>
/// <c>&lt;icon name="house" /&gt;</c> sinh ra Bootstrap Icons (<c>&lt;i class="bi bi-house"&gt;</c>). Cach DUY NHAT chen icon:
/// khong viet &lt;i class="bi ..."&gt; rai rac, khong dung emoji. Co <c>label</c> thi la anh co nhan (nut chi co icon),
/// khong co thi la trang tri va bi an khoi trinh doc man hinh.
/// </summary>
[HtmlTargetElement("icon", TagStructure = TagStructure.NormalOrSelfClosing)]
public sealed partial class IconTagHelper : TagHelper
{
    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex ValidName();

    /// <summary>Ten Bootstrap Icons khong co tien to "bi-", chu thuong va gach noi.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Kich thuoc px (tuy chon). Mac dinh theo co chu xung quanh.</summary>
    public int? Size { get; set; }

    /// <summary>Nhan tieng Viet cho icon dung mot minh.</summary>
    public string? Label { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (!ValidName().IsMatch(Name))
        {
            throw new ArgumentException($"Ten icon khong hop le: '{Name}'. Dung ten Bootstrap Icons, chu thuong, vi du 'calendar3'.");
        }

        var existingClass = output.Attributes.TryGetAttribute("class", out var attribute) ? attribute.Value?.ToString() : null;

        output.TagName = "i";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(existingClass) ? $"bi bi-{Name}" : $"bi bi-{Name} {existingClass}");

        if (Size is > 0)
        {
            output.Attributes.SetAttribute("style", $"font-size:{Size}px");
        }

        if (string.IsNullOrWhiteSpace(Label))
        {
            output.Attributes.SetAttribute("aria-hidden", "true");
        }
        else
        {
            output.Attributes.SetAttribute("role", "img");
            output.Attributes.SetAttribute("aria-label", Label);
        }

        output.Content.SetContent(string.Empty);
    }
}
