using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Cards;

public sealed class Deck : BaseEntity
{
    private Deck()
    {
    }

    public Deck(string name)
    {
        Name = name;
    }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public Guid? SubjectId { get; private set; }

    /// <summary>So the moi toi da moi ngay (R7).</summary>
    public short NewPerDay { get; private set; } = 20;

    /// <summary>So the on toi da moi ngay (R7).</summary>
    public short ReviewPerDay { get; private set; } = 200;
}
