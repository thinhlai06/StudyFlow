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
}
