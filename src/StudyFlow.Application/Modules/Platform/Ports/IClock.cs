namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Thoi diem hien tai (UTC) de test duoc. Cam DateTime.Now va DateTime.UtcNow ngoai SystemClock (R2).</summary>
public interface IClock
{
    /// <summary>Luon co <see cref="DateTimeKind.Utc"/>.</summary>
    DateTime UtcNow { get; }
}
