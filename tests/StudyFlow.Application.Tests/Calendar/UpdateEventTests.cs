using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Tests.Calendar;

/// <summary>US-12a AC 5, 7, 10, 13: sua su kien (PUT thay toan bo), 404 khi khong co, mon la, planId/rrule.</summary>
public sealed class UpdateEventTests
{
    [Fact]
    public async Task HandleAsync_ExistingEvent_ReplacesFieldsAndNormalizesOffsetToUtc()
    {
        var subjectId = Guid.NewGuid();
        var existing = CalendarEvent.Create(
            "Cũ",
            new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc),
            note: "Ghi chú cũ");

        var repo = new FakeCalendarEventRepo();
        repo.Items.Add(existing);
        var useCase = new UpdateEvent(repo, new FakeCalendarSubjectLookup(subjectId));

        var input = new EventInput(
            "  Mới  ",
            new DateTimeOffset(2026, 12, 8, 8, 0, 0, TimeSpan.FromHours(7)),
            new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.FromHours(7)),
            AllDay: false,
            SubjectId: subjectId,
            Note: null);

        var dto = await useCase.HandleAsync(existing.Id, input, CancellationToken.None);

        Assert.Equal(existing.Id, dto.Id);
        Assert.Equal("Mới", dto.Title);
        Assert.Equal(new DateTime(2026, 12, 8, 1, 0, 0, DateTimeKind.Utc), dto.StartUtc);
        Assert.Equal(new DateTime(2026, 12, 8, 3, 0, 0, DateTimeKind.Utc), dto.EndUtc);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Null(dto.Note);
        Assert.Equal(1, repo.UpdateCalls);
    }

    [Fact]
    public async Task HandleAsync_MissingEvent_ThrowsNotFound()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new UpdateEvent(repo, new FakeCalendarSubjectLookup());
        var input = new EventInput(
            "Mới",
            new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 8, 2, 0, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<NotFoundException>(() => useCase.HandleAsync(Guid.NewGuid(), input, CancellationToken.None));
    }

    [Fact]
    public async Task HandleAsync_UnknownSubjectId_ThrowsValidationFailed()
    {
        var existing = CalendarEvent.Create(
            "Cũ",
            new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc));
        var repo = new FakeCalendarEventRepo();
        repo.Items.Add(existing);
        var useCase = new UpdateEvent(repo, new FakeCalendarSubjectLookup());

        var input = new EventInput(
            "Mới",
            new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 8, 2, 0, 0, TimeSpan.Zero),
            SubjectId: Guid.NewGuid());

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(existing.Id, input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("subjectId"));
        Assert.Equal(0, repo.UpdateCalls);
    }

    [Fact]
    public async Task HandleAsync_NonNullPlanIdOrRrule_ThrowsValidationFailed()
    {
        var existing = CalendarEvent.Create(
            "Cũ",
            new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc));
        var repo = new FakeCalendarEventRepo();
        repo.Items.Add(existing);
        var useCase = new UpdateEvent(repo, new FakeCalendarSubjectLookup());

        var input = new EventInput(
            "Mới",
            new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 8, 2, 0, 0, TimeSpan.Zero),
            PlanId: Guid.NewGuid(),
            Rrule: "FREQ=WEEKLY;BYDAY=TU;COUNT=2");

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => useCase.HandleAsync(existing.Id, input, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("planId"));
        Assert.True(ex.Errors.ContainsKey("rrule"));
        Assert.Equal(0, repo.UpdateCalls);
    }
}
