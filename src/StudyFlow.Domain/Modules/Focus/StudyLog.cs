using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Focus;

/// <summary>Nguon duy nhat cho gio hoc, streak, bieu do (R4). Chi them, khong sua.</summary>
public sealed class StudyLog : BaseEntity
{
    public const short MinMinutes = 1;
    public const short MaxMinutes = 240;
    public const int MinSessionKeyLength = 8;
    public const int MaxSessionKeyLength = 100;

    private StudyLog()
    {
    }

    public StudyLog(StudyLogType type, short minutes, DateTime endedAtUtc, string sessionKey)
        : this(type, minutes, endedAtUtc, sessionKey, null)
    {
    }

    public StudyLog(StudyLogType type, short minutes, DateTime endedAtUtc, string sessionKey, Guid? subjectId, Guid? taskId = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minutes, MinMinutes);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minutes, MaxMinutes);
        ArgumentNullException.ThrowIfNull(sessionKey);
        if (sessionKey.Length is < MinSessionKeyLength or > MaxSessionKeyLength)
        {
            throw new ArgumentException("Session key length must be between 8 and 100.", nameof(sessionKey));
        }

        Type = type;
        Minutes = minutes;
        EndedAtUtc = endedAtUtc;
        SessionKey = sessionKey;
        SubjectId = subjectId;
        TaskId = taskId;
    }

    public StudyLogType Type { get; private set; }

    /// <summary>1 den 240 (US-27).</summary>
    public short Minutes { get; private set; }

    public Guid? SubjectId { get; private set; }

    public Guid? TaskId { get; private set; }

    /// <summary>Ngay hoc suy ra bang LearningDay.From(EndedAtUtc, tz) (R3).</summary>
    public DateTime EndedAtUtc { get; private set; }

    /// <summary>Khoa phien do client sinh de chong ghi trung (R4).</summary>
    public string SessionKey { get; private set; } = string.Empty;
}
