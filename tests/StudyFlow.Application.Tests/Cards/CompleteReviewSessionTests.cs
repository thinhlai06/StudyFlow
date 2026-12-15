using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Cards;

/// <summary>US-24b AC 8: ghi phien on loai Review qua IStudyLogService, gan mon cua bo hoac bo trong neu bo khong con.</summary>
public sealed class CompleteReviewSessionTests
{
    private static readonly DateTime NowUtc = new(2026, 12, 14, 9, 30, 0, DateTimeKind.Utc);
    private readonly FakeDeckRepository decks = new();
    private readonly FakeStudyLogService studyLogs = new();
    private readonly FakeCardsClock clock = new(NowUtc);

    [Fact]
    public async Task ValidSessionWithDeck_CallsStudyLogServiceWithReviewKindSubjectAndClock()
    {
        var subjectId = Guid.NewGuid();
        var deck = decks.Seed("IELTS", subjectId: subjectId);
        var useCase = new CompleteReviewSession(decks, studyLogs, clock);

        await useCase.HandleAsync(
            new CompleteReviewSessionInput("session-key-1234", 12, 18, deck.Id),
            CancellationToken.None);

        var sent = Assert.Single(studyLogs.Requests);
        Assert.Equal(StudyLogKind.Review, sent.Kind);
        Assert.Equal(12, sent.Minutes);
        Assert.Equal(NowUtc, sent.EndedAtUtc);
        Assert.Equal("session-key-1234", sent.SessionKey);
        Assert.Equal(subjectId, sent.SubjectId);
    }

    [Fact]
    public async Task MissingDeck_StillRecordsSessionWithoutSubject()
    {
        var useCase = new CompleteReviewSession(decks, studyLogs, clock);

        await useCase.HandleAsync(
            new CompleteReviewSessionInput("session-key-5678", 5, 4, Guid.NewGuid()),
            CancellationToken.None);

        var sent = Assert.Single(studyLogs.Requests);
        Assert.Equal(StudyLogKind.Review, sent.Kind);
        Assert.Null(sent.SubjectId);
    }

    [Fact]
    public async Task InvalidFields_ThrowsValidationFailed_AndDoesNotCallStudyLogService()
    {
        var useCase = new CompleteReviewSession(decks, studyLogs, clock);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() =>
            useCase.HandleAsync(new CompleteReviewSessionInput("short", 0, -1, null), CancellationToken.None));

        Assert.Equal(["cardsReviewed", "minutes", "sessionKey"], ex.Errors.Keys.Order());
        Assert.Empty(studyLogs.Requests);
    }
}
