using System.Text;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Subjects;

public sealed class Subject : BaseEntity
{
    private Subject()
    {
    }

    public Subject(string name, string colorHex)
    {
        Name = name;
        ColorHex = colorHex;
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Mau dang #RRGGBB lay tu bang mau mon hoc (docs/ux/design-tokens.md).</summary>
    public string ColorHex { get; private set; } = string.Empty;

    public const int NameMaxLength = 100;

    /// <summary>
    /// Chuan hoa ten mon theo thu tu: Unicode NFC, gop moi day khoang trang thanh mot dau cach (cat hai dau), roi kiem tra.
    /// Tra loi tieng Viet neu ten rong, dai tren 100 ky tu hoac con ky tu dieu khien (ke ca NUL); null neu hop le.
    /// </summary>
    public static string? NormalizeName(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (input is null)
        {
            return "Tên môn không được để trống.";
        }

        string composed;
        try
        {
            composed = input.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return "Tên môn chứa ký tự không hợp lệ.";
        }

        var builder = new StringBuilder(composed.Length);
        var pendingSpace = false;
        foreach (var ch in composed)
        {
            if (char.IsWhiteSpace(ch))
            {
                pendingSpace = builder.Length > 0;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(ch);
        }

        var result = builder.ToString();
        if (result.Length == 0)
        {
            return "Tên môn không được để trống.";
        }

        if (result.Any(char.IsControl))
        {
            return "Tên môn chứa ký tự không hợp lệ.";
        }

        if (result.Length > NameMaxLength)
        {
            return $"Tên môn tối đa {NameMaxLength} ký tự.";
        }

        normalized = result;
        return null;
    }

    public void Rename(string name)
    {
        var error = NormalizeName(name, out var normalized);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(name));
        }

        Name = normalized;
    }

    public void ChangeColor(string colorHex)
    {
        if (!SubjectPalette.TryNormalize(colorHex, out var normalized))
        {
            throw new ArgumentException("Màu không nằm trong bảng màu môn học.", nameof(colorHex));
        }

        ColorHex = normalized;
    }
}
