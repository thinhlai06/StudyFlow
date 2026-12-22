using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Domain.Tests.Calendar;

/// <summary>US-12a AC 3, 4, 7: bat bien cua CalendarEvent (tieu de, ghi chu, thu tu thoi gian, ca ngay dung 00:00 UTC).</summary>
public sealed class CalendarEventInvariantTests
{
    private static DateTime Utc(int y, int m, int d, int h = 0, int min = 0, int sec = 0) =>
        new(y, m, d, h, min, sec, DateTimeKind.Utc);

    [Fact]
    public void Create_ValidTimedEvent_TrimsTitleAndNote()
    {
        var subjectId = Guid.NewGuid();
        var start = Utc(2026, 12, 7, 1, 0);
        var end = Utc(2026, 12, 7, 2, 30);

        var ev = CalendarEvent.Create("  Ôn Toán  ", start, end, allDay: false, subjectId, "  Chương 3\nBài 1  ");

        Assert.Equal("Ôn Toán", ev.Title);
        Assert.Equal(start, ev.StartUtc);
        Assert.Equal(end, ev.EndUtc);
        Assert.False(ev.AllDay);
        Assert.Equal(subjectId, ev.SubjectId);
        Assert.Equal("Chương 3\nBài 1", ev.Note);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t  ")]
    public void Create_BlankNote_StoresNull(string? rawNote)
    {
        var ev = CalendarEvent.Create("Học", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0), note: rawNote);

        Assert.Null(ev.Note);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Create_EmptyOrWhitespaceTitle_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create(title, Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0)));
    }

    [Fact]
    public void Create_TitleLongerThan200Chars_Throws()
    {
        var tooLong = new string('a', CalendarEvent.TitleMaxLength + 1);

        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create(tooLong, Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0)));
    }

    [Fact]
    public void Create_TitleExactly200Chars_Succeeds()
    {
        var exact = new string('a', CalendarEvent.TitleMaxLength);

        var ev = CalendarEvent.Create($"  {exact}  ", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0));

        Assert.Equal(CalendarEvent.TitleMaxLength, ev.Title.Length);
    }

    [Theory]
    [InlineData("Toán\01")]
    [InlineData("Toán\n1")]
    [InlineData("Toán\u0007")]
    public void Create_TitleWithControlOrNulChar_Throws(string title)
    {
        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create(title, Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0)));
    }

    [Fact]
    public void Create_NoteLongerThan2000Chars_Throws()
    {
        var tooLong = new string('x', CalendarEvent.NoteMaxLength + 1);

        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create("Học", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0), note: tooLong));
    }

    [Theory]
    [InlineData("Ghi chú\0abc")]
    [InlineData("Ghi chú\u0007abc")]
    public void Create_NoteWithNulOrInvalidControlChar_Throws(string note)
    {
        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create("Học", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0), note: note));
    }

    [Fact]
    public void Create_NoteWithNewlines_Succeeds()
    {
        var ev = CalendarEvent.Create("Học", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0), note: "Dòng 1\r\nDòng 2\nDòng 3");

        Assert.Equal("Dòng 1\r\nDòng 2\nDòng 3", ev.Note);
    }

    [Fact]
    public void Create_EndEqualOrBeforeStart_Throws()
    {
        var t = Utc(2026, 12, 7, 8, 0);

        Assert.Throws<ArgumentException>(() => CalendarEvent.Create("Học", t, t));
        Assert.Throws<ArgumentException>(() => CalendarEvent.Create("Học", t, t.AddMinutes(-1)));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Create_NonUtcTimes_Throws(DateTimeKind kind)
    {
        var nonUtcStart = new DateTime(2026, 12, 7, 8, 0, 0, kind);
        var utcEnd = Utc(2026, 12, 7, 9, 0);

        Assert.Throws<ArgumentException>(() => CalendarEvent.Create("Học", nonUtcStart, utcEnd));
        Assert.Throws<ArgumentException>(() => CalendarEvent.Create("Học", Utc(2026, 12, 7, 7, 0), nonUtcStart));
    }

    [Fact]
    public void Create_ValidAllDayEvent_Succeeds()
    {
        var start = Utc(2026, 12, 7, 0, 0);
        var end = Utc(2026, 12, 8, 0, 0);

        var ev = CalendarEvent.Create("Thi cuối kỳ", start, end, allDay: true);

        Assert.True(ev.AllDay);
        Assert.Equal(start, ev.StartUtc);
        Assert.Equal(end, ev.EndUtc);
    }

    [Fact]
    public void Create_AllDayNotAtMidnightUtc_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create("Thi", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 8, 0, 0), allDay: true));
        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create("Thi", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 1), allDay: true));
    }

    [Fact]
    public void Create_AllDayZeroDaysOrNegative_Throws()
    {
        var day = Utc(2026, 12, 7, 0, 0);

        Assert.Throws<ArgumentException>(() => CalendarEvent.Create("Thi", day, day, allDay: true));
        Assert.Throws<ArgumentException>(() => CalendarEvent.Create("Thi", day, day.AddDays(-1), allDay: true));
    }

    [Fact]
    public void Update_ValidValues_ReplacesAllEditableFields()
    {
        var ev = CalendarEvent.Create("Cũ", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0), false, Guid.NewGuid(), "Ghi chú cũ");
        var newStart = Utc(2026, 12, 10, 0, 0);
        var newEnd = Utc(2026, 12, 12, 0, 0);

        ev.Update("  Mới  ", newStart, newEnd, allDay: true, subjectId: null, note: "   ");

        Assert.Equal("Mới", ev.Title);
        Assert.Equal(newStart, ev.StartUtc);
        Assert.Equal(newEnd, ev.EndUtc);
        Assert.True(ev.AllDay);
        Assert.Null(ev.SubjectId);
        Assert.Null(ev.Note);
    }

    [Fact]
    public void Update_InvalidTimeOrder_ThrowsAndDoesNotMutate()
    {
        var start = Utc(2026, 12, 7, 1, 0);
        var end = Utc(2026, 12, 7, 2, 0);
        var ev = CalendarEvent.Create("Cũ", start, end);

        Assert.Throws<ArgumentException>(() => ev.Update("Mới", end, start, false, null, null));

        Assert.Equal("Cũ", ev.Title);
        Assert.Equal(start, ev.StartUtc);
        Assert.Equal(end, ev.EndUtc);
    }

    [Fact]
    public void Create_AndUpdate_WithValidAndNullRrule_NormalizesAndStores()
    {
        var start = Utc(2026, 12, 7, 1, 0);
        var end = Utc(2026, 12, 7, 2, 0);

        var ev = CalendarEvent.Create("Lặp", start, end, rrule: "BYDAY=WE,MO;FREQ=WEEKLY;COUNT=5");
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE;COUNT=5", ev.Rrule);

        ev.Update("Bỏ lặp", start, end, false, null, null, rrule: null);
        Assert.Null(ev.Rrule);
    }

    [Fact]
    public void Create_WithInvalidRrule_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            CalendarEvent.Create("Sai", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0), rrule: "FREQ=DAILY;COUNT=2"));
    }
}
