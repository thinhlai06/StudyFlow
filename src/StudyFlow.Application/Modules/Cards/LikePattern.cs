namespace StudyFlow.Application.Modules.Cards;

/// <summary>Thoat ky tu dac biet cua PostgreSQL ILIKE (\\, %, _) voi ky tu thoat '\\' (US-22 AC 10).</summary>
public static class LikePattern
{
    public static string Escape(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        return value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
    }

    public static string Contains(string value) => $"%{Escape(value)}%";
}
