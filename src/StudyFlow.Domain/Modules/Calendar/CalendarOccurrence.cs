using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Calendar;

/// <summary>Mot lan xuat hien da mo rong cua <see cref="CalendarEvent"/> (US-14).</summary>
public sealed record CalendarOccurrence(
    CalendarEvent Source,
    DateTime StartUtc,
    DateTime EndUtc,
    bool Recurring)
{
    public bool OverlapsRange(DateTime rangeStartUtc, DateTime rangeEndUtc) =>
        IntersectsRange(StartUtc, EndUtc, rangeStartUtc, rangeEndUtc);

    internal static bool IntersectsRange(DateTime startUtc, DateTime endUtc, DateTime rangeStartUtc, DateTime rangeEndUtc) =>
        startUtc < rangeEndUtc
        && (endUtc > rangeStartUtc || (startUtc == endUtc && startUtc >= rangeStartUtc));

    public bool IsOnLearningDay(LearningDay day, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        if (Source.AllDay)
        {
            var startDate = DateOnly.FromDateTime(StartUtc);
            var endDate = DateOnly.FromDateTime(EndUtc);
            return startDate <= day.Date && (day.Date < endDate || (startDate == endDate && startDate == day.Date));
        }

        var dayStartUtc = day.StartUtc(timeZone);
        var dayEndUtc = new LearningDay(day.Date.AddDays(1)).StartUtc(timeZone);
        return OverlapsRange(dayStartUtc, dayEndUtc);
    }

    /// <summary>
    /// Tra tap chi so cac lan xuat hien co gio bi trung voi it nhat mot lan xuat hien co gio khac trong danh sach (US-12b, US-14 AC 4).
    /// Cham mep va su kien ca ngay khong tinh la trung.
    /// </summary>
    public static IReadOnlySet<int> FindOverlappingIndices(IReadOnlyList<CalendarOccurrence> occurrences)
    {
        ArgumentNullException.ThrowIfNull(occurrences);

        var timed = new List<(int Index, CalendarOccurrence Occ)>(occurrences.Count);
        for (var i = 0; i < occurrences.Count; i++)
        {
            var occ = occurrences[i];
            if (!occ.Source.AllDay)
            {
                timed.Add((i, occ));
            }
        }

        timed.Sort(static (a, b) =>
        {
            var cmp = a.Occ.StartUtc.CompareTo(b.Occ.StartUtc);
            if (cmp != 0)
            {
                return cmp;
            }

            cmp = b.Occ.EndUtc.CompareTo(a.Occ.EndUtc);
            return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
        });

        var overlapping = new HashSet<int>();
        (int Index, CalendarOccurrence Occ)? maxEndEntry = null;

        foreach (var current in timed)
        {
            if (maxEndEntry is not null && current.Occ.StartUtc < maxEndEntry.Value.Occ.EndUtc)
            {
                overlapping.Add(maxEndEntry.Value.Index);
                overlapping.Add(current.Index);
            }

            if (maxEndEntry is null || current.Occ.EndUtc > maxEndEntry.Value.Occ.EndUtc)
            {
                maxEndEntry = current;
            }
        }

        return overlapping;
    }

    /// <summary>Loc cac lan xuat hien thuoc ngay hoc va sap xep (ca ngay truoc, con lai theo gio bat dau).</summary>
    public static IReadOnlyList<CalendarOccurrence> SelectForLearningDay(
        IEnumerable<CalendarOccurrence> occurrences,
        LearningDay day,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(occurrences);
        ArgumentNullException.ThrowIfNull(timeZone);

        return occurrences
            .Where(o => o.IsOnLearningDay(day, timeZone))
            .OrderByDescending(o => o.Source.AllDay)
            .ThenBy(o => o.StartUtc)
            .ThenBy(o => o.EndUtc)
            .ThenBy(o => o.Source.Id)
            .ToList();
    }
}
