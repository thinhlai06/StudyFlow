using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Tests.Calendar;

/// <summary>US-12a AC 5, 6: doc va xoa su kien, 404 khi khong ton tai.</summary>
public sealed class DeleteEventTests
{
    [Fact]
    public async Task DeleteEvent_Existing_RemovesEvent()
    {
        var existing = CalendarEvent.Create(
            "Học Lý",
            new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc));
        var repo = new FakeCalendarEventRepo();
        repo.Items.Add(existing);
        var useCase = new DeleteEvent(repo);

        await useCase.HandleAsync(existing.Id, CancellationToken.None);

        Assert.Equal(1, repo.DeleteCalls);
        Assert.Empty(repo.Items);
    }

    [Fact]
    public async Task DeleteEvent_Missing_ThrowsNotFound()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new DeleteEvent(repo);

        await Assert.ThrowsAsync<NotFoundException>(() => useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetEvent_Existing_ReturnsDto()
    {
        var subjectId = Guid.NewGuid();
        var existing = CalendarEvent.Create(
            "Học Lý",
            new DateTime(2026, 12, 7, 1, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 12, 7, 2, 0, 0, DateTimeKind.Utc),
            allDay: false,
            subjectId: subjectId,
            note: "Chương 1");
        var repo = new FakeCalendarEventRepo();
        repo.Items.Add(existing);
        var useCase = new GetEvent(repo);

        var dto = await useCase.HandleAsync(existing.Id, CancellationToken.None);

        Assert.Equal(existing.Id, dto.Id);
        Assert.Equal("Học Lý", dto.Title);
        Assert.Equal(subjectId, dto.SubjectId);
        Assert.Equal("Chương 1", dto.Note);
    }

    [Fact]
    public async Task GetEvent_Missing_ThrowsNotFound()
    {
        var repo = new FakeCalendarEventRepo();
        var useCase = new GetEvent(repo);

        await Assert.ThrowsAsync<NotFoundException>(() => useCase.HandleAsync(Guid.NewGuid(), CancellationToken.None));
    }
}
