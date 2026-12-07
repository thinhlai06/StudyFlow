using System.Globalization;

namespace StudyFlow.Domain.SharedKernel;

/// <summary>
/// Ngay hoc (R3): ngay theo mui gio cua nguoi dung, ranh gioi 00:00. Phien vat qua nua dem tinh vao ngay ket thuc.
/// Moi phep tinh theo ngay (streak, thong ke, the den han) phai di qua <see cref="From(DateTime, string)"/> (R2).
/// </summary>
public readonly record struct LearningDay(DateOnly Date) : IComparable<LearningDay>
{
    /// <summary>Ngay hoc cua thoi diem <paramref name="utc"/> o mui gio IANA <paramref name="timeZoneId"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="utc"/> khong phai UTC, hoac mui gio khong ton tai.</exception>
    public static LearningDay From(DateTime utc, string timeZoneId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);

        TimeZoneInfo zone;
        try
        {
            zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new ArgumentException($"Mui gio khong hop le: {timeZoneId}.", nameof(timeZoneId), ex);
        }

        return From(utc, zone);
    }

    /// <inheritdoc cref="From(DateTime, string)"/>
    public static LearningDay From(DateTime utc, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        if (utc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Thoi diem phai la UTC (DateTimeKind.Utc).", nameof(utc));
        }

        var local = TimeZoneInfo.ConvertTimeFromUtc(utc, timeZone);
        return new LearningDay(DateOnly.FromDateTime(local));
    }

    public int CompareTo(LearningDay other) => Date.CompareTo(other.Date);

    public static bool operator <(LearningDay left, LearningDay right) => left.CompareTo(right) < 0;

    public static bool operator >(LearningDay left, LearningDay right) => left.CompareTo(right) > 0;

    public static bool operator <=(LearningDay left, LearningDay right) => left.CompareTo(right) <= 0;

    public static bool operator >=(LearningDay left, LearningDay right) => left.CompareTo(right) >= 0;

    public override string ToString() => Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
