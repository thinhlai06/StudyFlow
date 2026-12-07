using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Infrastructure.Modules.Platform;

/// <summary>Noi DUY NHAT duoc goi DateTime.UtcNow (R2).</summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
