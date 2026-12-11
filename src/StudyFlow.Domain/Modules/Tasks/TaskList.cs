using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Tasks;

public sealed partial class TaskList : BaseEntity
{
    private TaskList()
    {
    }

    public TaskList(string name, string colorHex, int sortOrder = 0)
    {
        ChangeDetails(name, colorHex, sortOrder);
    }

    public string Name { get; private set; } = string.Empty;

    public string ColorHex { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }

    public static TaskList CreateDefault(Guid ownerId) =>
        new("Việc của tôi", "#2563EB")
        {
            Id = new Guid(SHA256.HashData(Encoding.UTF8.GetBytes($"task-list:{ownerId:D}")).AsSpan(0, 16)),
        };

    public void ChangeDetails(string name, string colorHex, int? sortOrder)
    {
        var normalizedName = NormalizeName(name) ?? throw new ArgumentException("Tên danh sách không hợp lệ.", nameof(name));
        var normalizedColor = NormalizeColor(colorHex) ?? throw new ArgumentException("Màu không hợp lệ.", nameof(colorHex));
        Name = normalizedName;
        ColorHex = normalizedColor;
        SortOrder = sortOrder ?? SortOrder;
    }

    public static string? NormalizeName(string? value)
    {
        try
        {
            var name = WhiteSpace().Replace(value?.Normalize() ?? string.Empty, " ").Trim();
            return name.Length is >= 1 and <= 100 && !name.Any(char.IsControl) ? name : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    public static string? NormalizeColor(string? value) =>
        value is not null && ColorHexPattern().IsMatch(value) ? value.ToUpperInvariant() : null;

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();

    [GeneratedRegex(@"\A#[0-9A-Fa-f]{6}\z")]
    private static partial Regex ColorHexPattern();
}
