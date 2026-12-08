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
    public void MarkSeen(DateTime nowUtc) => LastSeenAt = nowUtc;

    /// <summary>Cat khoang trang; rong hoac null thi xoa ten. Toi da 50 ky tu, khong ky tu dieu khien.</summary>
    /// <exception cref="ArgumentException">Ten khong hop le.</exception>
    public void ChangeDisplayName(string? value)
    {
        var error = OwnerSettingsRules.ValidateDisplayName(value, out var normalized);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(value));
        }

        DisplayName = normalized;
    }

    /// <exception cref="ArgumentException">Khong phai ten mui gio hop le.</exception>
    public void ChangeTimeZone(string timeZone)
    {
        var error = OwnerSettingsRules.ValidateTimeZone(timeZone);
        if (error is not null)
        {
            throw new ArgumentException(error, nameof(timeZone));
        }

        TimeZone = timeZone;
    }

    /// <exception cref="ArgumentOutOfRangeException">Ngoai khoang 10 den 720.</exception>
    public void ChangeDailyGoal(int minutes)
    {
        var error = OwnerSettingsRules.ValidateDailyGoal(minutes);
        if (error is not null)
        {
            throw new ArgumentOutOfRangeException(nameof(minutes), minutes, error);
        }

        DailyGoalMin = (short)minutes;
    }

    /// <exception cref="ArgumentOutOfRangeException">Ngoai khoang 1 den 120.</exception>
    public void ChangeStreakThreshold(int minutes)
    {
        var error = OwnerSettingsRules.ValidateStreakThreshold(minutes);
        if (error is not null)
        {
            throw new ArgumentOutOfRangeException(nameof(minutes), minutes, error);
        }

        StreakThresholdMin = (short)minutes;
    }
}
