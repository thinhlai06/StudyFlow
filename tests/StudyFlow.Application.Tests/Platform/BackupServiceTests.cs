using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Tests.Platform;

public sealed class BackupServiceTests
{
    private static readonly DateTime FixedNow = new(2026, 12, 16, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Preview_RejectsUnsupportedFormatVersion()
    {
        var service = CreateService(out _);
        var doc = CreateEmptyDocument(formatVersion: 2);

        var ex = Assert.Throws<ValidationFailedException>(() => BackupService.Preview(doc));
        Assert.True(ex.Errors.ContainsKey("formatVersion"));
    }

    [Fact]
    public void Preview_RejectsMissingExportedAt_NonExistentCardState_InvalidMusicId_AndDuplicateSubjectName()
    {
        var missingExportedAt = CreateEmptyDocument() with { ExportedAt = default };
        Assert.True(Assert.Throws<ValidationFailedException>(() => BackupService.Preview(missingExportedAt)).Errors.ContainsKey("exportedAt"));

        var deckId = Guid.CreateVersion7();
        var badCardState = CreateEmptyDocument() with
        {
            Data = CreateEmptyData() with
            {
                Decks = [new BackupDeckRecord(deckId, "Deck", null, null, 20, 200)],
                Cards = [new BackupCardRecord(Guid.CreateVersion7(), deckId, "Q", "A", "Relearning", 2.5m, 0, 0, 0, FixedNow)],
            },
        };
        Assert.True(Assert.Throws<ValidationFailedException>(() => BackupService.Preview(badCardState)).Errors.ContainsKey("data.cards"));

        var badMusic = CreateEmptyDocument() with
        {
            Data = CreateEmptyData() with
            {
                MusicItems = [new BackupMusicItemRecord(Guid.CreateVersion7(), "not-valid", "", "Song", null, 0)],
            },
        };
        Assert.True(Assert.Throws<ValidationFailedException>(() => BackupService.Preview(badMusic)).Errors.ContainsKey("data.musicItems"));

        var dupSubjectName = CreateEmptyDocument() with
        {
            Data = CreateEmptyData() with
            {
                Subjects =
                [
                    new BackupSubjectRecord(Guid.CreateVersion7(), "Toán", "#2563EB"),
                    new BackupSubjectRecord(Guid.CreateVersion7(), "Toán", "#DC2626"),
                ],
            },
        };
        Assert.True(Assert.Throws<ValidationFailedException>(() => BackupService.Preview(dupSubjectName)).Errors.ContainsKey("data.subjects"));
    }

    [Fact]
    public void Preview_RejectsBrokenForeignKey()
    {
        var service = CreateService(out _);
        var missingDeckId = Guid.CreateVersion7();
        var doc = CreateEmptyDocument() with
        {
            Data = CreateEmptyData() with
            {
                Cards =
                [
                    new BackupCardRecord(Guid.CreateVersion7(), missingDeckId, "Q", "A", "New", 2.5m, 0, 0, 0, FixedNow),
                ],
            },
        };

        var ex = Assert.Throws<ValidationFailedException>(() => BackupService.Preview(doc));
        Assert.True(ex.Errors.ContainsKey("data.cards"));
    }

    [Fact]
    public void Preview_RejectsDuplicateIdsWithinTable()
    {
        var service = CreateService(out _);
        var dupId = Guid.CreateVersion7();
        var doc = CreateEmptyDocument() with
        {
            Data = CreateEmptyData() with
            {
                Subjects =
                [
                    new BackupSubjectRecord(dupId, "Toán", "#2563EB"),
                    new BackupSubjectRecord(dupId, "Lý", "#DC2626"),
                ],
            },
        };

        var ex = Assert.Throws<ValidationFailedException>(() => BackupService.Preview(doc));
        Assert.True(ex.Errors.ContainsKey("data.subjects"));
    }

    [Fact]
    public void Preview_RejectsResourceLimitsR9()
    {
        var service = CreateService(out _);
        var tooManyMusic = Enumerable.Range(0, 51)
            .Select(i => new BackupMusicItemRecord(Guid.CreateVersion7(), "dQw4w9WgXcQ", null, $"Song {i}", null, i))
            .ToArray();
        var doc = CreateEmptyDocument() with
        {
            Data = CreateEmptyData() with { MusicItems = tooManyMusic },
        };

        Assert.Throws<LimitExceededException>(() => BackupService.Preview(doc));
    }

    [Fact]
    public async Task Restore_RemapsAllIdsAndForeignKeysPreservingRelationships()
    {
        var service = CreateService(out var store);
        var subjectId = Guid.CreateVersion7();
        var planId = Guid.CreateVersion7();
        var listId = Guid.CreateVersion7();
        var taskId = Guid.CreateVersion7();
        var eventId = Guid.CreateVersion7();
        var deckId = Guid.CreateVersion7();
        var cardId = Guid.CreateVersion7();
        var reviewId = Guid.CreateVersion7();
        var logId = Guid.CreateVersion7();
        var musicId = Guid.CreateVersion7();

        var doc = new BackupDocument(
            1,
            FixedNow,
            new BackupSettings("Minh", "Asia/Ho_Chi_Minh", 90, 15),
            new BackupData(
                Subjects: [new BackupSubjectRecord(subjectId, "Toán", "#2563EB")],
                Plans: [new BackupPlanRecord(planId, "Ôn thi", "Đạt 9+", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), "#2563EB", subjectId)],
                TaskLists: [new BackupTaskListRecord(listId, "Việc của tôi", "#2563EB", 0)],
                StudyTasks: [new BackupStudyTaskRecord(taskId, listId, "Làm đề 1", "Ghi chú", FixedNow.AddDays(1), "High", 45, subjectId, planId, null, 0)],
                CalendarEvents: [new BackupCalendarEventRecord(eventId, "Học Toán", FixedNow, FixedNow.AddHours(1), false, subjectId, planId, null, "Note")],
                Decks: [new BackupDeckRecord(deckId, "Từ vựng", "Mô tả", subjectId, 20, 200)],
                Cards: [new BackupCardRecord(cardId, deckId, "Hello", "Xin chào", "Review", 2.5m, 3, 2, 0, FixedNow.AddDays(3))],
                ReviewLogs: [new BackupReviewLogRecord(reviewId, cardId, "Good", FixedNow, 1, 3)],
                StudyLogs: [new BackupStudyLogRecord(logId, "Focus", 25, subjectId, taskId, FixedNow, "session-key-1234")],
                MusicItems: [new BackupMusicItemRecord(musicId, "dQw4w9WgXcQ", null, "Lofi", "https://i.ytimg.com/vi/dQw4w9WgXcQ/hqdefault.jpg", 0)]));

        var preview = await service.RestoreAsync(doc, CancellationToken.None);

        Assert.Equal(1, preview.FormatVersion);
        Assert.Equal(1, preview.Counts["subjects"]);
        Assert.Equal(1, preview.Counts["cards"]);
        Assert.NotNull(store.LastRestored);

        var restored = store.LastRestored!.Data;
        var newSubjectId = restored.Subjects[0].Id;
        var newPlanId = restored.Plans[0].Id;
        var newListId = restored.TaskLists[0].Id;
        var newTaskId = restored.StudyTasks[0].Id;
        var newDeckId = restored.Decks[0].Id;
        var newCardId = restored.Cards[0].Id;

        Assert.NotEqual(subjectId, newSubjectId);
        Assert.NotEqual(planId, newPlanId);
        Assert.NotEqual(listId, newListId);
        Assert.NotEqual(taskId, newTaskId);
        Assert.NotEqual(deckId, newDeckId);
        Assert.NotEqual(cardId, newCardId);

        Assert.Equal(newSubjectId, restored.Plans[0].SubjectId);
        Assert.Equal(newListId, restored.StudyTasks[0].ListId);
        Assert.Equal(newSubjectId, restored.StudyTasks[0].SubjectId);
        Assert.Equal(newPlanId, restored.StudyTasks[0].PlanId);
        Assert.Equal(newSubjectId, restored.CalendarEvents[0].SubjectId);
        Assert.Equal(newPlanId, restored.CalendarEvents[0].PlanId);
        Assert.Equal(newSubjectId, restored.Decks[0].SubjectId);
        Assert.Equal(newDeckId, restored.Cards[0].DeckId);
        Assert.Equal(newCardId, restored.ReviewLogs[0].CardId);
        Assert.Equal(newSubjectId, restored.StudyLogs[0].SubjectId);
        Assert.Equal(newTaskId, restored.StudyLogs[0].TaskId);
    }

    [Fact]
    public async Task Restore_AllowsNullSettingsWithoutFailing()
    {
        var service = CreateService(out var store);
        var doc = new BackupDocument(1, FixedNow, null, CreateEmptyData());

        var result = await service.RestoreAsync(doc, CancellationToken.None);

        Assert.Equal(1, result.FormatVersion);
        Assert.NotNull(store.LastRestored);
        Assert.Null(store.LastRestored!.Settings);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("xóa toàn bộ")]
    [InlineData("XOA TOAN BO")]
    public async Task Erase_RejectsWrongConfirmText(string? input)
    {
        var service = CreateService(out var store);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(() => service.EraseAsync(input, CancellationToken.None));
        Assert.True(ex.Errors.ContainsKey("confirmText"));
        Assert.False(store.Erased);
    }

    [Fact]
    public async Task Erase_AcceptsTrimmedExactVietnameseText()
    {
        var service = CreateService(out var store);

        await service.EraseAsync("  XÓA TOÀN BỘ  ", CancellationToken.None);

        Assert.True(store.Erased);
    }

    [Fact]
    public async Task GetStatus_ReturnsTotalAndPerCategoryCounts()
    {
        var service = CreateService(out var store);
        store.StatusResult = BackupStatusDto.Create(subjects: 2, events: 3, tasks: 4, decks: 1, cards: 8, studyLogs: 5);

        var status = await service.GetStatusAsync(CancellationToken.None);

        Assert.Equal(23, status.TotalRecords);
        Assert.Equal(2, status.Subjects);
        Assert.Equal(3, status.Events);
        Assert.Equal(4, status.Tasks);
        Assert.Equal(1, status.Decks);
        Assert.Equal(8, status.Cards);
        Assert.Equal(5, status.StudyLogs);
    }

    private static BackupService CreateService(out FakeBackupStore store)
    {
        store = new FakeBackupStore();
        return new BackupService(store, new FakeClock(FixedNow));
    }

    private static BackupDocument CreateEmptyDocument(int formatVersion = 1) =>
        new(formatVersion, FixedNow, new BackupSettings(null, "Asia/Ho_Chi_Minh", 60, 10), CreateEmptyData());

    private static BackupData CreateEmptyData() =>
        new([], [], [], [], [], [], [], [], [], []);

    private sealed class FakeClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow => utcNow;
    }

    private sealed class FakeBackupStore : IBackupStore
    {
        public BackupStatusDto StatusResult { get; set; } = BackupStatusDto.Create(0, 0, 0, 0, 0, 0);
        public BackupDocument? LastRestored { get; private set; }
        public bool Erased { get; private set; }

        public Task<BackupStatusDto> GetStatusAsync(CancellationToken ct) =>
            Task.FromResult(StatusResult);

        public Task<BackupDocument> ExportAsync(CancellationToken ct) =>
            Task.FromResult(CreateEmptyDocument());

        public Task ReplaceAllAsync(BackupDocument remapped, CancellationToken ct)
        {
            LastRestored = remapped;
            return Task.CompletedTask;
        }

        public Task EraseAllAsync(CancellationToken ct)
        {
            Erased = true;
            return Task.CompletedTask;
        }
    }
}
