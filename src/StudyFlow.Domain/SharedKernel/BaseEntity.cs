namespace StudyFlow.Domain.SharedKernel;

/// <summary>
/// Goc cua moi entity thuoc mot khong gian (moi bang tru Owners). <see cref="OwnerId"/>, <see cref="CreatedAt"/>,
/// <see cref="UpdatedAt"/> do AppDbContext gan khi luu; code nghiep vu khong set va khong nhan OwnerId tu client (R1).
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; protected init; } = Guid.CreateVersion7();

    public Guid OwnerId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }
}
