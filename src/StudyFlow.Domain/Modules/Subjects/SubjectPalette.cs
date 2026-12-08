namespace StudyFlow.Domain.Modules.Subjects;

/// <summary>8 mau co dinh cua mon hoc (docs/ux/design-tokens.md, "Bang mau mon hoc"). DB luu mau sang viet hoa; che do Toi doi mau o client.</summary>
public static class SubjectPalette
{
    private static readonly string[] Palette =
        ["#2563EB", "#DB2777", "#059669", "#D97706", "#7C3AED", "#DC2626", "#0891B2", "#65A30D"];

    public static IReadOnlyList<string> Colors => Palette;

    public static bool IsValid(string? colorHex) => TryNormalize(colorHex, out _);

    /// <summary>Nhan chu thuong, tra ve dang viet hoa. Mau ngoai bang (hoac con khoang trang, thieu dau #) thi false.</summary>
    public static bool TryNormalize(string? colorHex, out string normalized)
    {
        normalized = string.Empty;
        if (colorHex is null)
        {
            return false;
        }

        var upper = colorHex.ToUpperInvariant();
        if (!Palette.Contains(upper, StringComparer.Ordinal))
        {
            return false;
        }

        normalized = upper;
        return true;
    }
}
