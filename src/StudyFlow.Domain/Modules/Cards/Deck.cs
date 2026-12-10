using System.Text;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

public sealed class Deck : BaseEntity
{
    public const int NameMaxLength = 100;
    public const int DescriptionMaxLength = 500;
    public const short DefaultNewPerDay = 20;
    public const short MinNewPerDay = 0;
    public const short MaxNewPerDay = 1000;
    public const short DefaultReviewPerDay = 200;
    public const short MinReviewPerDay = 0;
    public const short MaxReviewPerDay = 10000;

    private Deck()
    {
    }

    public Deck(string name)
        : this(name, description: null, subjectId: null, DefaultNewPerDay, DefaultReviewPerDay)
    {
    }

    public Deck(
        string name,
        string? description,
        Guid? subjectId,
        short newPerDay = DefaultNewPerDay,
        short reviewPerDay = DefaultReviewPerDay)
    {
        Apply(name, description, subjectId, newPerDay, reviewPerDay);
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid? SubjectId { get; private set; }

    /// <summary>So the moi toi da moi ngay (R7).</summary>
    public short NewPerDay { get; private set; } = DefaultNewPerDay;

    /// <summary>So the on toi da moi ngay (R7).</summary>
    public short ReviewPerDay { get; private set; } = DefaultReviewPerDay;

    public void Update(string name, string? description, Guid? subjectId, short newPerDay, short reviewPerDay) =>
        Apply(name, description, subjectId, newPerDay, reviewPerDay);

    /// <summary>
    /// Chuan hoa ten bo the theo thu tu: Unicode NFC, gop moi day khoang trang thanh mot dau cach (cat hai dau),
    /// chan ky tu dieu khien va gioi han 100 ky tu. Tra loi tieng Viet neu khong hop le; null neu hop le.
    /// </summary>
    public static string? NormalizeName(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (input is null)
        {
            return "Tên bộ không được để trống.";
        }

        string composed;
        try
        {
            composed = input.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return "Tên bộ chứa ký tự không hợp lệ.";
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
            return "Tên bộ không được để trống.";
        }

        if (result.Any(char.IsControl))
        {
            return "Tên bộ chứa ký tự không hợp lệ.";
        }

        if (result.Length > NameMaxLength)
        {
            return $"Tên bộ tối đa {NameMaxLength} ký tự.";
        }

        normalized = result;
        return null;
    }

    /// <summary>
    /// Chuan hoa mo ta bo the: Unicode NFC, cat khoang trang hai dau (giu xuong dong ben trong),
    /// rong thanh null, toi da 500 ky tu.
    /// </summary>
    public static string? NormalizeDescription(string? input, out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        string composed;
        try
        {
            composed = input.Replace("\r\n", "\n", StringComparison.Ordinal).Trim().Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            return "Mô tả chứa ký tự không hợp lệ.";
        }

        if (composed.Length == 0)
        {
            return null;
        }

        if (composed.Any(ch => char.IsControl(ch) && ch is not ('\n' or '\t')))
        {
            return "Mô tả chứa ký tự không hợp lệ.";
        }

        if (composed.Length > DescriptionMaxLength)
        {
            return $"Mô tả tối đa {DescriptionMaxLength} ký tự.";
        }

        normalized = composed;
        return null;
    }

    public static string? ValidateNewPerDay(int value, out short normalized)
    {
        if (value is < MinNewPerDay or > MaxNewPerDay)
        {
            normalized = 0;
            return $"Số thẻ mới mỗi ngày phải từ {MinNewPerDay} đến {MaxNewPerDay}.";
        }

        normalized = (short)value;
        return null;
    }

    public static string? ValidateReviewPerDay(int value, out short normalized)
    {
        if (value is < MinReviewPerDay or > MaxReviewPerDay)
        {
            normalized = 0;
            return $"Số thẻ ôn mỗi ngày phải từ {MinReviewPerDay} đến {MaxReviewPerDay}.";
        }

        normalized = (short)value;
        return null;
    }

    private void Apply(string name, string? description, Guid? subjectId, short newPerDay, short reviewPerDay)
    {
        var nameError = NormalizeName(name, out var normalizedName);
        if (nameError is not null)
        {
            throw new ArgumentException(nameError, nameof(name));
        }

        var descError = NormalizeDescription(description, out var normalizedDesc);
        if (descError is not null)
        {
            throw new ArgumentException(descError, nameof(description));
        }

        var newLimitError = ValidateNewPerDay(newPerDay, out var validNew);
        if (newLimitError is not null)
        {
            throw new ArgumentOutOfRangeException(nameof(newPerDay), newPerDay, newLimitError);
        }

        var reviewLimitError = ValidateReviewPerDay(reviewPerDay, out var validReview);
        if (reviewLimitError is not null)
        {
            throw new ArgumentOutOfRangeException(nameof(reviewPerDay), reviewPerDay, reviewLimitError);
        }

        Name = normalizedName;
        Description = normalizedDesc;
        SubjectId = subjectId;
        NewPerDay = validNew;
        ReviewPerDay = validReview;
    }
}
