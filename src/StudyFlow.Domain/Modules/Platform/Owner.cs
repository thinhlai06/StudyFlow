namespace StudyFlow.Domain.Modules.Platform;

/// <summary>Mot khong gian an danh (mot trinh duyet). Khong co OwnerId va khong chiu Global Query Filter.</summary>
public sealed class Owner
{
    public const string DefaultTimeZone = "Asia/Ho_Chi_Minh";

    private Owner()
    {
    }

    public Owner(Guid id, DateTime nowUtc, string timeZone = DefaultTimeZone)
    {
        Id = id;
        CreatedAt = nowUtc;
        LastSeenAt = nowUtc;
        TimeZone = timeZone;
    }

    /// <summary>Ma 128-bit do server sinh ngau nhien an toan, nam trong cookie (R1).</summary>
    public Guid Id { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime LastSeenAt { get; private set; }

    /// <summary>Ten mui gio IANA, dung cho LearningDay.From (R3).</summary>
    public string TimeZone { get; private set; } = DefaultTimeZone;

    public string? DisplayName { get; private set; }

    /// <summary>Muc tieu phut hoc moi ngay, 10 den 720 (US-05).</summary>
    public short DailyGoalMin { get; private set; } = 60;

    /// <summary>Nguong phut de tinh mot ngay vao streak (R5).</summary>
    public short StreakThresholdMin { get; private set; } = 10;

    /// <summary>Ghi nhan lan truy cap gan nhat.</summary>
    public void MarkSeen(DateTime nowUtc)
    {
        throw new NotImplementedException();
    }

    public void ChangeDisplayName(string? value)
    {
        throw new NotImplementedException();
    }

    public void ChangeTimeZone(string timeZone)
    {
        throw new NotImplementedException();
    }

    public void ChangeDailyGoal(int minutes)
    {
        throw new NotImplementedException();
    }

    public void ChangeStreakThreshold(int minutes)
    {
        throw new NotImplementedException();
    }
}
