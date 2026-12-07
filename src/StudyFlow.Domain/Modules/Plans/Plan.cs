using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Plans;

public sealed class Plan : BaseEntity
{
    private Plan()
    {
    }

    public Plan(string name, DateOnly startDate, DateOnly endDate, string colorHex)
    {
        Name = name;
        StartDate = startDate;
        EndDate = endDate;
        ColorHex = colorHex;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Goal { get; private set; }

    /// <summary>Ngay hoc theo mui gio cua chu so huu.</summary>
    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public string ColorHex { get; private set; } = string.Empty;

    public Guid? SubjectId { get; private set; }
}
