using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Tasks;

public sealed class TaskList : BaseEntity
{
    private TaskList()
    {
    }

    public TaskList(string name, string colorHex, int sortOrder = 0)
    {
        Name = name;
        ColorHex = colorHex;
        SortOrder = sortOrder;
    }

    public string Name { get; private set; } = string.Empty;

    public string ColorHex { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }
}
