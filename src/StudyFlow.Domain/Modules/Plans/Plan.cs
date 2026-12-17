using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Plans;

public sealed record PlanMetrics(int Done, int Total, int Percent, int DaysLeft, bool Overdue);

public static class PlanPalette
{
    private static readonly string[] Palette =
        ["#2563EB", "#DB2777", "#059669", "#D97706", "#7C3AED", "#DC2626", "#0891B2", "#65A30D"];

    public static IReadOnlyList<string> Colors => Palette;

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

public sealed class Plan : BaseEntity
{
    public const int NameMaxLength = 100;
    public const int GoalMaxLength = 500;

    private Plan()
    {
    }

    public Plan(string name, DateOnly startDate, DateOnly endDate, string colorHex)
    {
        Update(name, null, startDate, endDate, colorHex, null);
    }

    public string Name { get; private set; } = string.Empty;

    public string? Goal { get; private set; }

    /// <summary>Ngay hoc theo mui gio cua chu so huu.</summary>
    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public string ColorHex { get; private set; } = string.Empty;

    public Guid? SubjectId { get; private set; }

    public static Plan Create(
        string name,
        string? goal,
        DateOnly startDate,
        DateOnly endDate,
        string colorHex,
        Guid? subjectId = null)
    {
        var plan = new Plan();
        plan.Update(name, goal, startDate, endDate, colorHex, subjectId);
        return plan;
    }

    public void Update(
        string name,
        string? goal,
        DateOnly startDate,
        DateOnly endDate,
        string colorHex,
        Guid? subjectId)
    {
        var nameError = NormalizeName(name, out var normalizedName);
        if (nameError is not null)
        {
            throw new ArgumentException(nameError, nameof(name));
        }

        var goalError = NormalizeGoal(goal, out var normalizedGoal);
        if (goalError is not null)
        {
            throw new ArgumentException(goalError, nameof(goal));
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("Ngày kết thúc phải cùng ngày hoặc sau ngày bắt đầu.", nameof(endDate));
        }

        var colorError = NormalizeColor(colorHex, out var normalizedColor);
        if (colorError is not null)
        {
            throw new ArgumentException(colorError, nameof(colorHex));
        }

        Name = normalizedName;
        Goal = normalizedGoal;
        StartDate = startDate;
        EndDate = endDate;
        ColorHex = normalizedColor;
        SubjectId = subjectId;
    }

    public PlanMetrics ComputeMetrics(DateOnly today, int doneTasks, int totalTasks)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(doneTasks);
        ArgumentOutOfRangeException.ThrowIfNegative(totalTasks);

        var daysLeft = EndDate.DayNumber - today.DayNumber;
        var percent = totalTasks == 0
            ? 0
            : (int)Math.Round(doneTasks * 100.0 / totalTasks, MidpointRounding.AwayFromZero);
        var overdue = EndDate < today && (totalTasks == 0 || doneTasks < totalTasks);
        return new PlanMetrics(doneTasks, totalTasks, percent, daysLeft, overdue);
    }

    public static string? NormalizeName(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return "Tên kế hoạch không được để trống.";
        }

        var trimmed = input.Trim();
        if (trimmed.Any(char.IsControl))
        {
            return "Tên kế hoạch chứa ký tự không hợp lệ.";
        }

        if (trimmed.Length > NameMaxLength)
        {
            return $"Tên kế hoạch tối đa {NameMaxLength} ký tự.";
        }

        normalized = trimmed;
        return null;
    }

    public static string? NormalizeGoal(string? input, out string? normalized)
    {
        normalized = null;
        if (input is null)
        {
            return null;
        }

        var trimmed = input.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.Any(ch => char.IsControl(ch) && ch is not ('\r' or '\n')))
        {
            return "Mục tiêu chứa ký tự không hợp lệ.";
        }

        if (trimmed.Length > GoalMaxLength)
        {
            return $"Mục tiêu tối đa {GoalMaxLength} ký tự.";
        }

        normalized = trimmed;
        return null;
    }

    public static string? NormalizeColor(string? input, out string normalized)
    {
        if (PlanPalette.TryNormalize(input, out normalized))
        {
            return null;
        }

        return "Chọn một trong 8 màu chuẩn.";
    }
}
