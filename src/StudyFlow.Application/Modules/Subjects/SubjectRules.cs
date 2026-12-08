using System.Globalization;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>Kiem tra dau vao, trung ten va thu tu dung chung cho cac use case cua module.</summary>
internal static class SubjectRules
{
    private static readonly CompareInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN").CompareInfo;

    /// <summary>Thu tu danh sach: theo ten, khong phan biet hoa thuong, van hoa vi-VN (khong phu thuoc collation cua PostgreSQL).</summary>
    public static IComparer<string> NameOrder { get; } = Comparer<string>.Create(
        (a, b) => Vietnamese.Compare(a, b, CompareOptions.IgnoreCase));

    /// <summary>Chuan hoa ten, kiem mau; gom loi theo truong (camelCase) roi nem mot lan.</summary>
    public static (string Name, string ColorHex) Validate(SubjectInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string[]>();

        var nameError = Subject.NormalizeName(input.Name, out var name);
        if (nameError is not null)
        {
            errors["name"] = [nameError];
        }

        if (!SubjectPalette.TryNormalize(input.ColorHex, out var color))
        {
            errors["colorHex"] = ["Chọn một trong 8 màu có sẵn."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return (name, color);
    }

    /// <summary>Trung ten sau chuan hoa, khong phan biet hoa thuong; loai tru mon dang sua.</summary>
    public static void EnsureNameIsFree(IEnumerable<Subject> existing, string name, Guid? exceptId)
    {
        if (existing.Any(s => s.Id != exceptId && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ConflictException(ISubjectRepository.DuplicateNameMessage);
        }
    }
}
