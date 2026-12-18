using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Calendar;

/// <summary>US-12a AC 2, 3, 4, 7, 8, 10, 13: tao su kien, chuan hoa +07:00 ve UTC, tran 2.000, mon la, planId/rrule.</summary>
public sealed class CreateEventTests
{
    [Fact]
    public async Task HandleAsync_ValidInputWithPlus07Offset_NormalizesToUtcAndSaves()
    {
        var subjectId = Guid.NewGuid();
        var repo = new FakeCalendarEventRepo();
        var lookup = new FakeCalendarSubjectLookup(subjectId);
        var useCase = new CreateEvent(repo, lookup, new FakeCalendarOwnerSettings());

        var startPlus7 = new DateTimeOffset(2026, 12, 7, 8, 0, 0, TimeSpan.FromHours(7));
        var endPlus7 = new DateTimeOffset(2026, 12, 7, 9, 30, 0, TimeSpan.FromHours(7));
        var input = new EventInput("  Ôn Toán  ", startPlus7, endPlus7, AllDay: false, SubjectId: subjectId, Note: "  Chương 3  ");

        var dto = await useCase.HandleAsync(input, CancellationToken.None);

        Assert.Equal("Ôn Toán", dto.Title);
        Assert.Equal(new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc), dto.StartUtc);
        Assert.Equal(DateTimeKind.Utc, dto.StartUtc.Kind);
        Assert.Equal(new DateTime(2026, 12, 7, 2, 30, 0, DateTimeKind.Utc), dto.EndUtc);
        Assert.Equal(DateTimeKind.Utc, dto.EndUtc.Kind);
        Assert.False(dto.AllDay);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Equal("Chương 3", dto.Note);
        Assert.Equal(1, repo.AddCalls);
    }

    [Fact]
    public async Task HandleAsync_UnknownSubjectId_ThrowsValidationFailedOnSubjectId()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var input = new EventInput(
            "Ôn Toán",
            new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero),
            SubjectId: Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("subjectId"));
        Assert.Equal(0, repo.AddCalls);
    }

    [Fact]
    public async Task HandleAsync_AtLimit2000_ThrowsLimitExceeded()
    {
        var repo = new FakeCalendarEventRepo { CountOverride = 2000 };
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var input = new EventInput(
            "Quá trần",
            new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero));

        var ex = await Assert.ThrowsAsync<LimitExceededException>(() => useCase.HandleAsync(input, CancellationToken.None));

        Assert.Contains("2.000", ex.Message);
        Assert.Equal(0, repo.AddCalls);
    }

    [Fact]
    public async Task HandleAsync_NonNullPlanIdOrRrule_ThrowsValidationFailedOnThoseFields()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var input = new EventInput(
            "Ôn Toán",
            new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero),
            PlanId: Guid.NewGuid(),
            Rrule: "FREQ=DAILY;BYDAY=MO;COUNT=3");

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("planId"));
        Assert.True(ex.Errors.ContainsKey("rrule"));
        Assert.Equal(0, repo.AddCalls);
    }

    [Fact]
    public async Task HandleAsync_InvalidTitleAndTimeOrder_ThrowsValidationFailedWithCamelCaseKeys()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var t = new DateTimeOffset(2026, 12, 7, 8, 0, 0, TimeSpan.Zero);
        var input = new EventInput("   ", t, t);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("title"));
        Assert.True(ex.Errors.ContainsKey("endUtc"));
        Assert.Equal(0, repo.AddCalls);
    }

    [Fact]
    public async Task HandleAsync_AllDayNotAtMidnightUtc_ThrowsValidationFailed()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var input = new EventInput(
            "Cả ngày sai",
            new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 8, 0, 0, 0, TimeSpan.Zero),
            AllDay: true);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("startUtc"));
        Assert.Equal(0, repo.AddCalls);
    }

    [Fact]
    public async Task Us14_Ac1_ValidRrule_StoresCanonicalRrule()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var input = new EventInput(
            "Toán tuần",
            new DateTimeOffset(2026, 12, 7, 8, 0, 0, TimeSpan.FromHours(7)),
            new DateTimeOffset(2026, 12, 7, 9, 30, 0, TimeSpan.FromHours(7)),
            Rrule: "BYDAY=WE,MO;FREQ=WEEKLY;COUNT=6");

        var dto = await useCase.HandleAsync(input, CancellationToken.None);

        Assert.Equal("FREQ=WEEKLY;BYDAY=MO,WE;COUNT=6", dto.Rrule);
        Assert.Equal(1, repo.AddCalls);
    }

    [Theory]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;COUNT=201")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20261206T235959Z")]
    [InlineData("FREQ=WEEKLY;BYDAY=MO;UNTIL=20290101T235959Z")]
    public async Task Us14_Ac3_InvalidRrule_ThrowsValidationFailedOnRrule(string rrule)
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new CreateEvent(repo, new FakeCalendarSubjectLookup(), new FakeCalendarOwnerSettings());
        var input = new EventInput(
            "Sai lặp",
            new DateTimeOffset(2026, 12, 7, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 7, 2, 0, 0, TimeSpan.Zero),
            Rrule: rrule);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("rrule"));
        Assert.Equal(0, repo.AddCalls);
    }
}
