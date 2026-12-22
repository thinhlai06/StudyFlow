using System.Globalization;

namespace StudyFlow.Domain.Modules.Calendar;

/// <summary>
/// Tap con RRULE lap hang tuan theo R8 (US-14):
/// <c>FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=YYYYMMDDTHHMMSSZ</c> hoac <c>FREQ=WEEKLY;BYDAY=MO,WE;COUNT=N</c>.
/// </summary>
public sealed class WeeklyRrule
{
    public const int MaxLength = 200;

    public const int MinCount = 1;

    public const int MaxCount = 200;

    public const int MaxUntilDays = 730;

    private static readonly TimeSpan EndOfDayTime = new(23, 59, 59);

    private static readonly (string Code, DayOfWeek Day)[] OrderedDays =
    [
        ("MO", DayOfWeek.Monday),
        ("TU", DayOfWeek.Tuesday),
        ("WE", DayOfWeek.Wednesday),
        ("TH", DayOfWeek.Thursday),
        ("FR", DayOfWeek.Friday),
        ("SA", DayOfWeek.Saturday),
        ("SU", DayOfWeek.Sunday),
    ];

    private static readonly Dictionary<string, DayOfWeek> CodeToDay =
        OrderedDays.ToDictionary(x => x.Code, x => x.Day, StringComparer.Ordinal);

    private static readonly Dictionary<DayOfWeek, string> DayToCode =
        OrderedDays.ToDictionary(x => x.Day, x => x.Code);

    private readonly HashSet<DayOfWeek> daySet;

    private WeeklyRrule(IReadOnlyList<DayOfWeek> days, DateTime? untilUtc, int? count)
    {
        Days = days;
        daySet = [.. days];
        UntilUtc = untilUtc;
        Count = count;
    }

    public IReadOnlyList<DayOfWeek> Days { get; }

    public DateTime? UntilUtc { get; }

    public int? Count { get; }

    public bool Contains(DayOfWeek day) => daySet.Contains(day);

    public static bool TryParse(string? raw, out WeeklyRrule? rule, out string? error)
    {
        rule = null;
        error = null;

        if (string.IsNullOrWhiteSpace(raw))
        {
            error = "Quy tắc lặp không được để trống.";
            return false;
        }

        if (raw.Length > MaxLength)
        {
            error = $"Quy tắc lặp tối đa {MaxLength} ký tự.";
            return false;
        }

        if (raw.Any(char.IsWhiteSpace))
        {
            error = "Quy tắc lặp không được chứa khoảng trắng.";
            return false;
        }

        var segments = raw.Split(';');
        var parts = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var segment in segments)
        {
            if (segment.Length == 0)
            {
                error = "Quy tắc lặp chứa phần tử rỗng.";
                return false;
            }

            var eqIndex = segment.IndexOf('=');
            if (eqIndex <= 0 || eqIndex == segment.Length - 1 || segment.IndexOf('=', eqIndex + 1) >= 0)
            {
                error = "Quy tắc lặp sai định dạng KEY=VALUE.";
                return false;
            }

            var key = segment[..eqIndex];
            var value = segment[(eqIndex + 1)..];
            if (!parts.TryAdd(key, value))
            {
                error = $"Quy tắc lặp bị trùng khóa {key}.";
                return false;
            }
        }

        foreach (var key in parts.Keys)
        {
            if (key is not ("FREQ" or "BYDAY" or "UNTIL" or "COUNT"))
            {
                error = "Chỉ hỗ trợ lặp hàng tuần với FREQ, BYDAY và UNTIL hoặc COUNT.";
                return false;
            }
        }

        if (!parts.TryGetValue("FREQ", out var freq) || !string.Equals(freq, "WEEKLY", StringComparison.Ordinal))
        {
            error = "Chỉ hỗ trợ tần suất lặp hàng tuần (FREQ=WEEKLY).";
            return false;
        }

        if (!parts.TryGetValue("BYDAY", out var byDayRaw))
        {
            error = "Thiếu danh sách thứ lặp (BYDAY).";
            return false;
        }

        var dayCodes = byDayRaw.Split(',');
        if (dayCodes.Length is < 1 or > 7)
        {
            error = "Danh sách thứ lặp (BYDAY) phải gồm từ 1 đến 7 thứ.";
            return false;
        }

        var seenDays = new HashSet<DayOfWeek>();
        foreach (var code in dayCodes)
        {
            if (!CodeToDay.TryGetValue(code, out var day))
            {
                error = "Mã thứ trong BYDAY phải thuộc {MO,TU,WE,TH,FR,SA,SU}.";
                return false;
            }

            if (!seenDays.Add(day))
            {
                error = "Danh sách thứ lặp (BYDAY) không được trùng nhau.";
                return false;
            }
        }

        var hasUntil = parts.TryGetValue("UNTIL", out var untilRaw);
        var hasCount = parts.TryGetValue("COUNT", out var countRaw);
        if (hasUntil == hasCount)
        {
            error = "Quy tắc lặp phải có đúng một trong UNTIL hoặc COUNT.";
            return false;
        }

        DateTime? untilUtc = null;
        int? count = null;

        if (hasCount)
        {
            if (!int.TryParse(countRaw, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedCount)
                || parsedCount < MinCount
                || parsedCount > MaxCount)
            {
                error = $"Số buổi lặp (COUNT) phải từ {MinCount} đến {MaxCount}.";
                return false;
            }

            count = parsedCount;
        }

        if (hasUntil)
        {
            if (untilRaw!.Length != 16
                || !DateTime.TryParseExact(
                    untilRaw,
                    "yyyyMMdd'T'HHmmss'Z'",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var parsedUntil))
            {
                error = "Ngày kết thúc lặp (UNTIL) phải có dạng YYYYMMDDTHHMMSSZ (UTC).";
                return false;
            }

            untilUtc = DateTime.SpecifyKind(parsedUntil, DateTimeKind.Utc);
        }

        var canonicalDays = OrderedDays
            .Where(x => seenDays.Contains(x.Day))
            .Select(x => x.Day)
            .ToArray();

        rule = new WeeklyRrule(canonicalDays, untilUtc, count);
        return true;
    }

    public string? ValidateAgainstStart(DateTime startUtc, bool allDay, TimeZoneInfo? timeZone = null)
    {
        if (UntilUtc is null)
        {
            return null;
        }

        var startDate = allDay || timeZone is null
            ? DateOnly.FromDateTime(startUtc)
            : DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(startUtc, timeZone));
        var untilDate = DateOnly.FromDateTime(UntilUtc.Value);

        if (untilDate < startDate)
        {
            return "Ngày kết thúc lặp không được trước ngày bắt đầu sự kiện.";
        }

        if (untilDate > startDate.AddDays(MaxUntilDays))
        {
            return $"Chuỗi lặp tối đa {MaxUntilDays} ngày (2 năm) kể từ ngày bắt đầu.";
        }

        return null;
    }

    public static string? NormalizeAndValidate(
        string? raw,
        DateTime startUtc,
        bool allDay,
        TimeZoneInfo? timeZone,
        out string? normalized)
    {
        normalized = null;
        if (raw is null)
        {
            return null;
        }

        if (!TryParse(raw, out var parsed, out var parseError))
        {
            return parseError;
        }

        var rangeError = parsed!.ValidateAgainstStart(startUtc, allDay, timeZone);
        if (rangeError is not null)
        {
            return rangeError;
        }

        normalized = parsed.ToRruleString();
        return null;
    }

    public string ToRruleString()
    {
        var byDay = string.Join(',', Days.Select(d => DayToCode[d]));
        return Count is int n
            ? $"FREQ=WEEKLY;BYDAY={byDay};COUNT={n.ToString(CultureInfo.InvariantCulture)}"
            : $"FREQ=WEEKLY;BYDAY={byDay};UNTIL={UntilUtc!.Value.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture)}";
    }

    public static IReadOnlyList<CalendarOccurrence> Expand(
        CalendarEvent ev,
        DateTime rangeStartUtc,
        DateTime rangeEndUtc,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(ev);
        ArgumentNullException.ThrowIfNull(timeZone);

        if (rangeStartUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("rangeStartUtc must be UTC.", nameof(rangeStartUtc));
        }

        if (rangeEndUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("rangeEndUtc must be UTC.", nameof(rangeEndUtc));
        }

        if (rangeStartUtc >= rangeEndUtc)
        {
            throw new ArgumentException("rangeStartUtc must be earlier than rangeEndUtc.", nameof(rangeStartUtc));
        }

        if (ev.Rrule is null)
        {
            return ev.OverlapsRange(rangeStartUtc, rangeEndUtc)
                ? [new CalendarOccurrence(ev, ev.StartUtc, ev.EndUtc, false)]
                : [];
        }

        if (!TryParse(ev.Rrule, out var rule, out _))
        {
            return [];
        }

        var duration = ev.EndUtc - ev.StartUtc;
        var results = new List<CalendarOccurrence>();
        var emitted = 0;

        if (ev.AllDay)
        {
            var anchorDate = DateOnly.FromDateTime(ev.StartUtc);
            var untilDate = rule!.UntilUtc is DateTime u ? DateOnly.FromDateTime(u) : (DateOnly?)null;
            var maxDays = untilDate is not null ? MaxUntilDays + 1 : (MaxCount * 7) + 7;

            for (var offset = 0; offset <= maxDays; offset++)
            {
                var candidateDate = anchorDate.AddDays(offset);
                if (untilDate is not null && candidateDate > untilDate.Value)
                {
                    break;
                }

                if (!rule.Contains(candidateDate.DayOfWeek))
                {
                    continue;
                }

                var occStartUtc = DateTime.SpecifyKind(candidateDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
                if (occStartUtc >= rangeEndUtc)
                {
                    break;
                }

                var occEndUtc = occStartUtc + duration;
                emitted++;

                if (CalendarOccurrence.IntersectsRange(occStartUtc, occEndUtc, rangeStartUtc, rangeEndUtc))
                {
                    results.Add(new CalendarOccurrence(ev, occStartUtc, occEndUtc, true));
                }

                if (rule.Count is int maxCount && emitted >= maxCount)
                {
                    break;
                }
            }

            return results;
        }

        var localStart = TimeZoneInfo.ConvertTimeFromUtc(ev.StartUtc, timeZone);
        var timedAnchorDate = DateOnly.FromDateTime(localStart);
        var localTime = TimeOnly.FromDateTime(localStart);
        var isDateOnlyUntil = rule!.UntilUtc is DateTime untilVal && untilVal.TimeOfDay == EndOfDayTime;
        var timedUntilDate = rule.UntilUtc is DateTime untilVal2 ? DateOnly.FromDateTime(untilVal2) : (DateOnly?)null;
        var timedMaxDays = timedUntilDate is not null ? MaxUntilDays + 2 : (MaxCount * 7) + 7;

        for (var offset = 0; offset <= timedMaxDays; offset++)
        {
            var candidateDate = timedAnchorDate.AddDays(offset);
            if (timedUntilDate is not null)
            {
                var ceiling = isDateOnlyUntil ? timedUntilDate.Value : timedUntilDate.Value.AddDays(1);
                if (candidateDate > ceiling)
                {
                    break;
                }
            }

            if (!rule.Contains(candidateDate.DayOfWeek))
            {
                continue;
            }

            var occStartUtc = ConvertLocalToUtc(candidateDate, localTime, timeZone);
            if (!isDateOnlyUntil && rule.UntilUtc is DateTime exactUntil && occStartUtc > exactUntil)
            {
                break;
            }

            if (occStartUtc >= rangeEndUtc)
            {
                break;
            }

            var occEndUtc = occStartUtc + duration;
            emitted++;

            if (CalendarOccurrence.IntersectsRange(occStartUtc, occEndUtc, rangeStartUtc, rangeEndUtc))
            {
                results.Add(new CalendarOccurrence(ev, occStartUtc, occEndUtc, true));
            }

            if (rule.Count is int maxCount && emitted >= maxCount)
            {
                break;
            }
        }

        return results;
    }

    private static DateTime ConvertLocalToUtc(DateOnly date, TimeOnly time, TimeZoneInfo timeZone)
    {
        var local = DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Unspecified);
        while (timeZone.IsInvalidTime(local))
        {
            local = local.AddMinutes(1);
        }

        if (timeZone.IsAmbiguousTime(local))
        {
            var firstOffset = timeZone.GetAmbiguousTimeOffsets(local).Max();
            return DateTime.SpecifyKind(local - firstOffset, DateTimeKind.Utc);
        }

        return TimeZoneInfo.ConvertTimeToUtc(local, timeZone);
    }
}
