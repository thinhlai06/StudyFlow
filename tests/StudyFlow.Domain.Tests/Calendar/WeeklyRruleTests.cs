using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Domain.Tests.Calendar;

/// <summary>US-14 AC 1, 2, 3, 4: parse/validate WeeklyRrule, mo rong qua DST/nhieu mui gio/ca ngay, trung gio theo tung occurrence.</summary>
public sealed class WeeklyRruleTests
{
    private static readonly TimeZoneInfo HcmZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
    private static readonly TimeZoneInfo NewYorkZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    private static readonly TimeZoneInfo LondonZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0, int sec = 0) =>
        new(y, m, d, h, min, sec, DateTimeKind.Utc);

    [Theory]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=1", "FREQ=WEEKLY;BYDAY=MO;COUNT=1")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO,WE,FR;COUNT=12", "FREQ=WEEKLY;BYDAY=MO,WE,FR;COUNT=12")]
    [InlineData("FREQ=WEEKLY;BYDAY=SU,MO,TU,WE,TH,FR,SA;COUNT=200", "FREQ=WEEKLY;BYDAY=MO,TU,WE,TH,FR,SA,SU;COUNT=200")]
    [InlineData("BYDAY=WE,MO;UNTIL=20270531T235959Z;FREQ=WEEKLY", "FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20270531T235959Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=TU;UNTIL=20270131T000000Z", "FREQ=WEEKLY;BYDAY=TU;UNTIL=20270131T000000Z")]
    public void Ac3_TryParse_ValidSubset_ReturnsCanonicalRule(string raw, string expectedCanonical)
    {
        var ok = WeeklyRrule.TryParse(raw, out var rule, out var error);

        Assert.True(ok, error);
        Assert.NotNull(rule);
        Assert.Null(error);
        Assert.Equal(expectedCanonical, rule!.ToRruleString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("FREQ=DAILY;BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=MONTHLY;BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=YEARLY;BYDAY=MO;COUNT=3")]
    [InlineData("BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=WEEKLY;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO,MO;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=XX;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=mo;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO, ;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=3;UNTIL=20270531T235959Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=0")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=-1")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=201")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=+5")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=abc")]
    [InlineData("FREQ=WEEKLY;INTERVAL=2;BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=3;WKST=MO")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=3;")]
    [InlineData(";FREQ=WEEKLY;BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=WEEKLY;;BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=WEEKLY;FREQ=WEEKLY;BYDAY=MO;COUNT=3")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20270131")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=2027-01-31T23:59:59Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20270131T235959")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20270230T235959Z")]
    [InlineData("NOT_A_KEY_VALUE")]
    public void Ac3_TryParse_InvalidRule_ReturnsFalseWithError(string? raw)
    {
        var ok = WeeklyRrule.TryParse(raw, out var rule, out var error);

        Assert.False(ok);
        Assert.Null(rule);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void Ac3_TryParse_ExceedingMaxLength200_ReturnsFalse()
    {
        var tooLong = "FREQ=WEEKLY;BYDAY=MO;COUNT=3;" + new string('X', WeeklyRrule.MaxLength);

        Assert.False(WeeklyRrule.TryParse(tooLong, out var rule, out var error));
        Assert.Null(rule);
        Assert.NotNull(error);
    }

    [Fact]
    public void Ac3_ValidateAgainstStart_EnforcesStartAnd730DayBoundaries()
    {
        var startUtc = Utc(2026, 12, 7, 1, 0); // 2026-12-07 08:00 HCM

        Assert.True(WeeklyRrule.TryParse("FREQ=WEEKLY;BYDAY=MO;UNTIL=20261206T235959Z", out var before, out _));
        Assert.NotNull(before!.ValidateAgainstStart(startUtc, false, HcmZone));

        Assert.True(WeeklyRrule.TryParse("FREQ=WEEKLY;BYDAY=MO;UNTIL=20261207T235959Z", out var sameDay, out _));
        Assert.Null(sameDay!.ValidateAgainstStart(startUtc, false, HcmZone));

        // 2026-12-07 + 730 days = 2028-12-06 (2028 is leap year)
        var maxDate = new DateOnly(2026, 12, 7).AddDays(730);
        var overDate = maxDate.AddDays(1);
        Assert.True(WeeklyRrule.TryParse($"FREQ=WEEKLY;BYDAY=MO;UNTIL={maxDate:yyyyMMdd}T235959Z", out var atMax, out _));
        Assert.Null(atMax!.ValidateAgainstStart(startUtc, false, HcmZone));

        Assert.True(WeeklyRrule.TryParse($"FREQ=WEEKLY;BYDAY=MO;UNTIL={overDate:yyyyMMdd}T235959Z", out var overMax, out _));
        Assert.NotNull(overMax!.ValidateAgainstStart(startUtc, false, HcmZone));
    }

    [Fact]
    public void Ac1_Expand_ByUntil_ProducesExactMatchingWeekdaysInHcm()
    {
        // Mon 2026-12-07 08:00-09:30 HCM = 01:00-02:30 UTC
        var ev = CalendarEvent.Create(
            "Toán",
            Utc(2026, 12, 7, 1, 0),
            Utc(2026, 12, 7, 2, 30),
            rrule: "FREQ=WEEKLY;BYDAY=MO,WE;UNTIL=20261216T235959Z",
            timeZone: HcmZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 12, 1), Utc(2027, 1, 1), HcmZone);

        Assert.Equal(4, occurrences.Count);
        Assert.All(occurrences, o => Assert.True(o.Recurring));
        Assert.Equal(
            [
                (Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 30)),
                (Utc(2026, 12, 9, 1, 0), Utc(2026, 12, 9, 2, 30)),
                (Utc(2026, 12, 14, 1, 0), Utc(2026, 12, 14, 2, 30)),
                (Utc(2026, 12, 16, 1, 0), Utc(2026, 12, 16, 2, 30)),
            ],
            occurrences.Select(o => (o.StartUtc, o.EndUtc)).ToArray());
    }

    [Fact]
    public void Ac1_Expand_ByCount_WhenStartNotInByDay_AndMidSeriesWindow_CountsFromStart()
    {
        // Anchor: Tue 2026-12-08 08:00 HCM (not in MO,WE). COUNT=4 -> Wed Dec 9, Mon Dec 14, Wed Dec 16, Mon Dec 21.
        var ev = CalendarEvent.Create(
            "Lý",
            Utc(2026, 12, 8, 1, 0),
            Utc(2026, 12, 8, 2, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO,WE;COUNT=4",
            timeZone: HcmZone);

        // Query window starts Dec 15 -> should return only Wed Dec 16 and Mon Dec 21 (NOT 4 occurrences starting from Dec 16).
        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 12, 15), Utc(2027, 1, 1), HcmZone);

        Assert.Equal(
            [Utc(2026, 12, 16, 1, 0), Utc(2026, 12, 21, 1, 0)],
            occurrences.Select(o => o.StartUtc).ToArray());
    }

    [Fact]
    public void Ac2_Expand_NewYorkSpringForward_KeepsLocal0900AndDuration()
    {
        // New York springs forward on Sun 2026-03-08 (EST -05:00 -> EDT -04:00).
        var ev = CalendarEvent.Create(
            "Math NY",
            Utc(2026, 3, 2, 14, 0), // Mon 2026-03-02 09:00 EST
            Utc(2026, 3, 2, 15, 30),
            rrule: "FREQ=WEEKLY;BYDAY=MO;COUNT=3",
            timeZone: NewYorkZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 3, 1), Utc(2026, 4, 1), NewYorkZone);

        Assert.Equal(3, occurrences.Count);
        Assert.Equal(Utc(2026, 3, 2, 14, 0), occurrences[0].StartUtc);
        Assert.Equal(Utc(2026, 3, 2, 15, 30), occurrences[0].EndUtc);
        Assert.Equal(Utc(2026, 3, 9, 13, 0), occurrences[1].StartUtc);
        Assert.Equal(Utc(2026, 3, 9, 14, 30), occurrences[1].EndUtc);
        Assert.Equal(Utc(2026, 3, 16, 13, 0), occurrences[2].StartUtc);
        Assert.Equal(Utc(2026, 3, 16, 14, 30), occurrences[2].EndUtc);

        Assert.All(occurrences, o =>
            Assert.Equal(new TimeOnly(9, 0), TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(o.StartUtc, NewYorkZone))));
    }

    [Fact]
    public void Ac2_Expand_NewYorkFallBack_KeepsLocal0900()
    {
        // New York falls back on Sun 2026-11-01 (EDT -04:00 -> EST -05:00).
        var ev = CalendarEvent.Create(
            "Math NY",
            Utc(2026, 10, 26, 13, 0), // Mon 2026-10-26 09:00 EDT
            Utc(2026, 10, 26, 14, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO;COUNT=2",
            timeZone: NewYorkZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 10, 1), Utc(2026, 12, 1), NewYorkZone);

        Assert.Equal([Utc(2026, 10, 26, 13, 0), Utc(2026, 11, 2, 14, 0)], occurrences.Select(o => o.StartUtc).ToArray());
    }

    [Fact]
    public void Ac2_Expand_NewYorkSpringForwardGap_ShiftsToFirstValidMinute()
    {
        // Sun 2026-03-01 02:30 EST = 07:30Z. On Sun 2026-03-08, 02:30 does not exist -> shifts to 03:00 EDT = 07:00Z.
        var ev = CalendarEvent.Create(
            "Gap NY",
            Utc(2026, 3, 1, 7, 30),
            Utc(2026, 3, 1, 8, 0),
            rrule: "FREQ=WEEKLY;BYDAY=SU;COUNT=2",
            timeZone: NewYorkZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 3, 1), Utc(2026, 3, 20), NewYorkZone);

        Assert.Equal(Utc(2026, 3, 1, 7, 30), occurrences[0].StartUtc);
        Assert.Equal(Utc(2026, 3, 8, 7, 0), occurrences[1].StartUtc);
        Assert.Equal(Utc(2026, 3, 8, 7, 30), occurrences[1].EndUtc);
    }

    [Fact]
    public void Ac2_Expand_NewYorkFallBackAmbiguous_PicksFirstOccurrence()
    {
        // Sun 2026-10-25 01:30 EDT = 05:30Z. On Sun 2026-11-01, 01:30 happens twice -> first is 01:30 EDT = 05:30Z (not 06:30Z).
        var ev = CalendarEvent.Create(
            "Ambiguous NY",
            Utc(2026, 10, 25, 5, 30),
            Utc(2026, 10, 25, 6, 0),
            rrule: "FREQ=WEEKLY;BYDAY=SU;COUNT=2",
            timeZone: NewYorkZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 10, 20), Utc(2026, 11, 10), NewYorkZone);

        Assert.Equal(Utc(2026, 10, 25, 5, 30), occurrences[0].StartUtc);
        Assert.Equal(Utc(2026, 11, 1, 5, 30), occurrences[1].StartUtc);
    }

    [Fact]
    public void Ac2_Expand_LondonSpringForwardAndFallBack_HandlesNormalGapAndAmbiguous()
    {
        // Spring forward: Sun 2026-03-29 (01:00 GMT -> 02:00 BST).
        var normalSpring = CalendarEvent.Create(
            "London 09:00",
            Utc(2026, 3, 23, 9, 0),
            Utc(2026, 3, 23, 10, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO;COUNT=2",
            timeZone: LondonZone);
        var springOccs = WeeklyRrule.Expand(normalSpring, Utc(2026, 3, 1), Utc(2026, 4, 15), LondonZone);
        Assert.Equal([Utc(2026, 3, 23, 9, 0), Utc(2026, 3, 30, 8, 0)], springOccs.Select(o => o.StartUtc).ToArray());

        // Gap: Sun 2026-03-29 01:30 -> 02:00 BST = 01:00Z.
        var gapLondon = CalendarEvent.Create(
            "London Gap",
            Utc(2026, 3, 22, 1, 30),
            Utc(2026, 3, 22, 2, 0),
            rrule: "FREQ=WEEKLY;BYDAY=SU;COUNT=2",
            timeZone: LondonZone);
        var gapOccs = WeeklyRrule.Expand(gapLondon, Utc(2026, 3, 1), Utc(2026, 4, 15), LondonZone);
        Assert.Equal(Utc(2026, 3, 29, 1, 0), gapOccs[1].StartUtc);

        // Fall back: Sun 2026-10-25 (02:00 BST -> 01:00 GMT).
        var normalFall = CalendarEvent.Create(
            "London Fall",
            Utc(2026, 10, 19, 8, 0), // 09:00 BST
            Utc(2026, 10, 19, 9, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO;COUNT=2",
            timeZone: LondonZone);
        var fallOccs = WeeklyRrule.Expand(normalFall, Utc(2026, 10, 1), Utc(2026, 11, 15), LondonZone);
        Assert.Equal([Utc(2026, 10, 19, 8, 0), Utc(2026, 10, 26, 9, 0)], fallOccs.Select(o => o.StartUtc).ToArray());

        // Ambiguous: Sun 2026-10-25 01:30 -> first is 01:30 BST = 00:30Z.
        var ambigLondon = CalendarEvent.Create(
            "London Ambig",
            Utc(2026, 10, 18, 0, 30), // 01:30 BST
            Utc(2026, 10, 18, 1, 0),
            rrule: "FREQ=WEEKLY;BYDAY=SU;COUNT=2",
            timeZone: LondonZone);
        var ambigOccs = WeeklyRrule.Expand(ambigLondon, Utc(2026, 10, 1), Utc(2026, 11, 15), LondonZone);
        Assert.Equal(Utc(2026, 10, 25, 0, 30), ambigOccs[1].StartUtc);
    }

    [Fact]
    public void Ac2_Expand_NegativeOffsetEveningEvent_IncludesLocalUntilDate()
    {
        // Mon 2026-12-07 22:00 EST = Tue 2026-12-08 03:00Z. UNTIL=20261214T235959Z should include Mon 2026-12-14 22:00 EST (Dec 15 03:00Z).
        var ev = CalendarEvent.Create(
            "Evening NY",
            Utc(2026, 12, 8, 3, 0),
            Utc(2026, 12, 8, 4, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO;UNTIL=20261214T235959Z",
            timeZone: NewYorkZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 12, 1), Utc(2026, 12, 31), NewYorkZone);

        Assert.Equal([Utc(2026, 12, 8, 3, 0), Utc(2026, 12, 15, 3, 0)], occurrences.Select(o => o.StartUtc).ToArray());
    }

    [Fact]
    public void Ac1_Expand_AllDayMultiDayRecurring_PreservesFloatingUtcMidnightAndSpan()
    {
        var ev = CalendarEvent.Create(
            "Ôn cuối tuần",
            Utc(2026, 12, 12, 0, 0),
            Utc(2026, 12, 14, 0, 0), // 2-day span
            allDay: true,
            rrule: "FREQ=WEEKLY;BYDAY=SA;COUNT=2",
            timeZone: NewYorkZone);

        var occurrences = WeeklyRrule.Expand(ev, Utc(2026, 12, 1), Utc(2027, 1, 1), NewYorkZone);

        Assert.Equal(
            [
                (Utc(2026, 12, 12, 0, 0), Utc(2026, 12, 14, 0, 0)),
                (Utc(2026, 12, 19, 0, 0), Utc(2026, 12, 21, 0, 0)),
            ],
            occurrences.Select(o => (o.StartUtc, o.EndUtc)).ToArray());
    }

    [Fact]
    public void Ac4_FindOverlappingIndices_MarksOnlyCollidingOccurrenceOfSeries()
    {
        var series = CalendarEvent.Create(
            "Toán lặp",
            Utc(2026, 12, 7, 1, 0),
            Utc(2026, 12, 7, 2, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO;COUNT=3",
            timeZone: HcmZone);
        var single = CalendarEvent.Create(
            "Họp tuần 2",
            Utc(2026, 12, 14, 1, 30),
            Utc(2026, 12, 14, 2, 30));
        var touching = CalendarEvent.Create(
            "Chạm mép tuần 1",
            Utc(2026, 12, 7, 2, 0),
            Utc(2026, 12, 7, 3, 0));
        var allDay = CalendarEvent.Create(
            "Cả ngày tuần 1",
            Utc(2026, 12, 7, 0, 0),
            Utc(2026, 12, 8, 0, 0),
            allDay: true);

        var expanded = new List<CalendarOccurrence>();
        expanded.AddRange(WeeklyRrule.Expand(series, Utc(2026, 12, 1), Utc(2027, 1, 1), HcmZone));
        expanded.Add(new CalendarOccurrence(single, single.StartUtc, single.EndUtc, false));
        expanded.Add(new CalendarOccurrence(touching, touching.StartUtc, touching.EndUtc, false));
        expanded.Add(new CalendarOccurrence(allDay, allDay.StartUtc, allDay.EndUtc, false));

        var overlapping = CalendarOccurrence.FindOverlappingIndices(expanded);

        Assert.Equal(2, overlapping.Count);
        Assert.DoesNotContain(0, overlapping); // Mon week 1
        Assert.Contains(1, overlapping);       // Mon week 2 (series)
        Assert.DoesNotContain(2, overlapping); // Mon week 3
        Assert.Contains(3, overlapping);       // single event week 2
        Assert.DoesNotContain(4, overlapping); // touching
        Assert.DoesNotContain(5, overlapping); // all-day
    }
}
