using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Focus;

/// <summary>Nguon duy nhat cho gio hoc, streak, bieu do (R4). Chi them, khong sua.</summary>
public sealed class StudyLog : BaseEntity
{
    private StudyLog()
    {
    }

    public StudyLog(StudyLogType type, short minutes, DateTime endedAtUtc, string sessionKey)
    {
        Type = type;
        Minutes = minutes;
        EndedAtUtc = endedAtUtc;
        SessionKey = sessionKey;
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
