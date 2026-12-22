namespace StudyFlow.Application.Modules.Platform;

public sealed record BackupDocument(
    int FormatVersion,
    DateTime ExportedAt,
    BackupSettings? Settings,
    BackupData Data);

public sealed record BackupSettings(
    string? DisplayName,
    string TimeZone,
    int DailyGoalMin,
    int StreakThresholdMin);

public sealed record BackupData(
    IReadOnlyList<BackupSubjectRecord> Subjects,
    IReadOnlyList<BackupPlanRecord> Plans,
    IReadOnlyList<BackupTaskListRecord> TaskLists,
    IReadOnlyList<BackupStudyTaskRecord> StudyTasks,
    IReadOnlyList<BackupCalendarEventRecord> CalendarEvents,
    IReadOnlyList<BackupDeckRecord> Decks,
    IReadOnlyList<BackupCardRecord> Cards,
    IReadOnlyList<BackupReviewLogRecord> ReviewLogs,
    IReadOnlyList<BackupStudyLogRecord> StudyLogs,
    IReadOnlyList<BackupMusicItemRecord> MusicItems);

public sealed record BackupSubjectRecord(Guid Id, string Name, string ColorHex);

public sealed record BackupPlanRecord(
    Guid Id,
    string Name,
    string? Goal,
    DateOnly StartDate,
    DateOnly EndDate,
    string ColorHex,
    Guid? SubjectId);

public sealed record BackupTaskListRecord(Guid Id, string Name, string ColorHex, int SortOrder);

public sealed record BackupStudyTaskRecord(
    Guid Id,
    Guid ListId,
    string Title,
    string? Note,
    DateTime? DueAt,
    string Priority,
    int? EstimateMin,
    Guid? SubjectId,
    Guid? PlanId,
    DateTime? CompletedAt,
    int SortOrder);

public sealed record BackupCalendarEventRecord(
    Guid Id,
    string Title,
    DateTime StartUtc,
    DateTime EndUtc,
    bool AllDay,
    Guid? SubjectId,
    Guid? PlanId,
    string? Rrule,
    string? Note);

public sealed record BackupDeckRecord(
    Guid Id,
    string Name,
    string? Description,
    Guid? SubjectId,
    int NewPerDay,
    int ReviewPerDay);

public sealed record BackupCardRecord(
    Guid Id,
    Guid DeckId,
    string Front,
    string Back,
    string State,
    decimal Ease,
    int IntervalDays,
    int Reps,
    int Lapses,
    DateTime DueAt);

public sealed record BackupReviewLogRecord(
    Guid Id,
    Guid CardId,
    string Grade,
    DateTime ReviewedAt,
    int IntervalBefore,
    int IntervalAfter);

public sealed record BackupStudyLogRecord(
    Guid Id,
    string Type,
    int Minutes,
    Guid? SubjectId,
    Guid? TaskId,
    DateTime EndedAtUtc,
    string SessionKey);

public sealed record BackupMusicItemRecord(
    Guid Id,
    string? VideoId,
    string? PlaylistId,
    string Title,
    string? ThumbUrl,
    int SortOrder);

public sealed record RestorePreviewDto(
    int FormatVersion,
    IReadOnlyDictionary<string, int> Counts);

public sealed record BackupStatusDto(
    int TotalRecords,
    int Subjects,
    int Events,
    int Tasks,
    int Decks,
    int Cards,
    int StudyLogs)
{
    public static BackupStatusDto Create(
        int subjects,
        int events,
        int tasks,
        int decks,
        int cards,
        int studyLogs) =>
        new(subjects + events + tasks + decks + cards + studyLogs, subjects, events, tasks, decks, cards, studyLogs);
}
