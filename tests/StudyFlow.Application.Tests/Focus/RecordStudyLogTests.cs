using StudyFlow.Application.Modules.Focus;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Application.Tests.Focus;

public sealed class RecordStudyLogTests
{
    private static readonly DateTime Now = new(2026, 1, 5, 8, 0, 0, DateTimeKind.Utc);
    private static readonly Guid SubjectId = Guid.Parse("12345678-0000-0000-0000-000000000001");
    private static readonly RecordStudyLogRequest Session = new(StudyLogKind.Focus, 25, Now, "focus-session");

    private readonly FakeStudyLogRepository repository = new();

    [Fact]
    public async Task Ac01_RecordsAValidSessionWithItsSubjectAndType()
    {
        var request = Session with { Kind = StudyLogKind.Review, SubjectId = SubjectId };

        var result = await CreateService().RecordAsync(request, CancellationToken.None);

        var entry = Assert.Single(repository.Entries);
        Assert.True(result.Created);
        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(StudyLogType.Review, entry.Type);
        Assert.Equal(new StudyLogEntry(entry.Id, StudyLogKind.Review, 25, SubjectId, null, Now, Session.SessionKey),
            result.Entry);
    }

    [Fact]
    public async Task Ac02_ReusingTheSessionKeyReturnsTheOriginalEntry()
    {
        var service = CreateService();
        var original = await service.RecordAsync(Session, CancellationToken.None);

        var repeat = await service.RecordAsync(Session with { Minutes = 40, Kind = StudyLogKind.Review },
            CancellationToken.None);

        Assert.True(original.Created);
        Assert.False(repeat.Created);
        Assert.Equal(original.Entry, repeat.Entry);
        Assert.Equal(25, Assert.Single(repository.Entries).Minutes);
    }

    [Fact]
    public async Task Ac03_InvalidRetryIsRejectedBeforeTheRepositoryCanReturnTheExistingEntry()
    {
        var service = CreateService();
        var original = await service.RecordAsync(Session, CancellationToken.None);

        var error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            service.RecordAsync(Session with { Minutes = 0 }, CancellationToken.None));

        Assert.Equal("minutes", Assert.Single(error.Errors).Key);
        Assert.Equal(1, repository.AddAttempts);
        Assert.Equal(original.Entry.Id, Assert.Single(repository.Entries).Id);
    }

    [Fact]
    public async Task Ac03_RejectsAnEndTimeMoreThanFiveMinutesInTheFuture()
    {
        await AssertRejectedAsync(Session with { EndedAtUtc = Now.AddMinutes(5).AddSeconds(1) }, "endedAtUtc");
    }

    [Fact]
    public async Task Ac03_AcceptsAnEndTimeExactlyFiveMinutesInTheFuture()
    {
        var endedAt = Now.AddMinutes(5);
        var result = await CreateService().RecordAsync(Session with { EndedAtUtc = endedAt }, CancellationToken.None);

        Assert.True(result.Created);
        Assert.Equal(endedAt, result.Entry.EndedAtUtc);
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public async Task Ac03_RejectsEndTimesThatAreNotUtc(DateTimeKind kind)
    {
        await AssertRejectedAsync(Session with { EndedAtUtc = DateTime.SpecifyKind(Now, kind) }, "endedAtUtc");
    }

    [Fact]
    public async Task Ac04_RejectsAnUnknownSubjectBeforeWriting()
    {
        var missingSubject = Guid.Parse("12345678-0000-0000-0000-000000000002");

        await AssertRejectedAsync(Session with { SubjectId = missingSubject }, "subjectId");
    }

    [Fact]
    public async Task Ac04_RejectsAnUnknownTaskIdBeforeWriting()
    {
        await AssertRejectedAsync(Session with { TaskId = SubjectId }, "taskId");
    }

    private StudyLogService CreateService() =>
        new(repository, new FakeStudyLogSubjectLookup(SubjectId), new FakeStudyLogOwnerSettings("Asia/Ho_Chi_Minh"),
            new FakeStudyLogClock(Now), new FakeStudyLogTaskLookup());

    private async Task AssertRejectedAsync(RecordStudyLogRequest request, string field)
    {
        var error = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            CreateService().RecordAsync(request, CancellationToken.None));

        Assert.Equal(field, Assert.Single(error.Errors).Key);
        Assert.Equal(0, repository.AddAttempts);
        Assert.Empty(repository.Entries);
    }
}
