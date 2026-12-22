using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Platform;

public sealed class BackupService(IBackupStore store, IClock clock)
{
    public const string EraseConfirmPhrase = "XÓA TOÀN BỘ";

    public Task<BackupStatusDto> GetStatusAsync(CancellationToken ct) => store.GetStatusAsync(ct);

    public async Task<BackupDocument> ExportAsync(CancellationToken ct)
    {
        var exported = await store.ExportAsync(ct);
        return exported with
        {
            FormatVersion = BackupValidator.SupportedFormatVersion,
            ExportedAt = clock.UtcNow,
        };
    }

    public static RestorePreviewDto Preview(BackupDocument? doc)
    {
        BackupValidator.Validate(doc);
        return BuildPreview(doc!);
    }

    public async Task<RestorePreviewDto> RestoreAsync(BackupDocument? doc, CancellationToken ct)
    {
        BackupValidator.Validate(doc);
        var remapped = RemapIds(doc!);
        await store.ReplaceAllAsync(remapped, ct);
        return BuildPreview(remapped);
    }

    public async Task EraseAsync(string? confirmText, CancellationToken ct)
    {
        if (!string.Equals(confirmText?.Trim(), EraseConfirmPhrase, StringComparison.Ordinal))
        {
            throw new ValidationFailedException("confirmText", $"Hãy nhập chính xác \"{EraseConfirmPhrase}\" để xác nhận xóa.");
        }

        await store.EraseAllAsync(ct);
    }

    private static RestorePreviewDto BuildPreview(BackupDocument doc)
    {
        var data = doc.Data;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["subjects"] = data.Subjects?.Count ?? 0,
            ["plans"] = data.Plans?.Count ?? 0,
            ["taskLists"] = data.TaskLists?.Count ?? 0,
            ["studyTasks"] = data.StudyTasks?.Count ?? 0,
            ["calendarEvents"] = data.CalendarEvents?.Count ?? 0,
            ["decks"] = data.Decks?.Count ?? 0,
            ["cards"] = data.Cards?.Count ?? 0,
            ["reviewLogs"] = data.ReviewLogs?.Count ?? 0,
            ["studyLogs"] = data.StudyLogs?.Count ?? 0,
            ["musicItems"] = data.MusicItems?.Count ?? 0,
        };
        return new RestorePreviewDto(doc.FormatVersion, counts);
    }

    private static BackupDocument RemapIds(BackupDocument doc)
    {
        var data = doc.Data;
        var subjectMap = (data.Subjects ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var planMap = (data.Plans ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var listMap = (data.TaskLists ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var taskMap = (data.StudyTasks ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var eventMap = (data.CalendarEvents ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var deckMap = (data.Decks ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var cardMap = (data.Cards ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var reviewMap = (data.ReviewLogs ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var logMap = (data.StudyLogs ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());
        var musicMap = (data.MusicItems ?? []).ToDictionary(x => x.Id, _ => Guid.CreateVersion7());

        static Guid? MapOptional(Guid? id, Dictionary<Guid, Guid> map) => id is { } value ? map[value] : null;
        static DateTime AsUtc(DateTime value) => value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value.ToUniversalTime(), DateTimeKind.Utc);
        static DateTime? AsOptionalUtc(DateTime? value) => value is { } dt ? AsUtc(dt) : null;

        var remappedData = new BackupData(
            Subjects: (data.Subjects ?? []).Select(s => s with { Id = subjectMap[s.Id] }).ToArray(),
            Plans: (data.Plans ?? []).Select(p => p with { Id = planMap[p.Id], SubjectId = MapOptional(p.SubjectId, subjectMap) }).ToArray(),
            TaskLists: (data.TaskLists ?? []).Select(l => l with { Id = listMap[l.Id] }).ToArray(),
            StudyTasks: (data.StudyTasks ?? []).Select(t => t with
            {
                Id = taskMap[t.Id],
                ListId = listMap[t.ListId],
                SubjectId = MapOptional(t.SubjectId, subjectMap),
                PlanId = MapOptional(t.PlanId, planMap),
                DueAt = AsOptionalUtc(t.DueAt),
                CompletedAt = AsOptionalUtc(t.CompletedAt),
            }).ToArray(),
            CalendarEvents: (data.CalendarEvents ?? []).Select(e => e with
            {
                Id = eventMap[e.Id],
                StartUtc = AsUtc(e.StartUtc),
                EndUtc = AsUtc(e.EndUtc),
                SubjectId = MapOptional(e.SubjectId, subjectMap),
                PlanId = MapOptional(e.PlanId, planMap),
            }).ToArray(),
            Decks: (data.Decks ?? []).Select(d => d with { Id = deckMap[d.Id], SubjectId = MapOptional(d.SubjectId, subjectMap) }).ToArray(),
            Cards: (data.Cards ?? []).Select(c => c with { Id = cardMap[c.Id], DeckId = deckMap[c.DeckId], DueAt = AsUtc(c.DueAt) }).ToArray(),
            ReviewLogs: (data.ReviewLogs ?? []).Select(r => r with { Id = reviewMap[r.Id], CardId = cardMap[r.CardId], ReviewedAt = AsUtc(r.ReviewedAt) }).ToArray(),
            StudyLogs: (data.StudyLogs ?? []).Select(l => l with
            {
                Id = logMap[l.Id],
                SubjectId = MapOptional(l.SubjectId, subjectMap),
                TaskId = MapOptional(l.TaskId, taskMap),
                EndedAtUtc = AsUtc(l.EndedAtUtc),
            }).ToArray(),
            MusicItems: (data.MusicItems ?? []).Select(m => m with { Id = musicMap[m.Id] }).ToArray());

        return doc with { Data = remappedData };
    }
}
