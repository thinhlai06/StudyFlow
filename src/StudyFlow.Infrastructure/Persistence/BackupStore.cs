using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.Modules.Music;
using StudyFlow.Domain.Modules.Plans;
using StudyFlow.Domain.Modules.Platform;
using StudyFlow.Domain.Modules.Subjects;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Infrastructure.Persistence;

/// <summary>
/// Doc/ghi toan bo 10 bang so huu va Owners trong mot transaction cho US-06 (dat canh AppDbContext,
/// ngoai Modules.* de khong vi pham ModuleBoundaryRule). Global Query Filter dam bao chi dung OwnerId hien tai (R1).
/// </summary>
internal sealed class BackupStore(AppDbContext db, ICurrentOwner currentOwner, IClock clock) : IBackupStore
{
    public async Task<BackupStatusDto> GetStatusAsync(CancellationToken ct)
    {
        var subjects = await db.Set<Subject>().AsNoTracking().CountAsync(ct);
        var events = await db.Set<CalendarEvent>().AsNoTracking().CountAsync(ct);
        var tasks = await db.Set<StudyTask>().AsNoTracking().CountAsync(ct);
        var decks = await db.Set<Deck>().AsNoTracking().CountAsync(ct);
        var cards = await db.Set<Card>().AsNoTracking().CountAsync(ct);
        var studyLogs = await db.Set<StudyLog>().AsNoTracking().CountAsync(ct);

        return BackupStatusDto.Create(subjects, events, tasks, decks, cards, studyLogs);
    }

    public async Task<BackupDocument> ExportAsync(CancellationToken ct)
    {
        var owner = await db.Set<Owner>().AsNoTracking()
            .SingleAsync(o => o.Id == currentOwner.OwnerId, ct);

        var subjects = await db.Set<Subject>().AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new BackupSubjectRecord(x.Id, x.Name, x.ColorHex))
            .ToArrayAsync(ct);

        var plans = await db.Set<Plan>().AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new BackupPlanRecord(x.Id, x.Name, x.Goal, x.StartDate, x.EndDate, x.ColorHex, x.SubjectId))
            .ToArrayAsync(ct);

        var taskLists = await db.Set<TaskList>().AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new BackupTaskListRecord(x.Id, x.Name, x.ColorHex, x.SortOrder))
            .ToArrayAsync(ct);

        var studyTasks = await db.Set<StudyTask>().AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new BackupStudyTaskRecord(
                x.Id, x.ListId, x.Title, x.Note, x.DueAt, x.Priority.ToString(),
                x.EstimateMin, x.SubjectId, x.PlanId, x.CompletedAt, x.SortOrder))
            .ToArrayAsync(ct);

        var calendarEvents = await db.Set<CalendarEvent>().AsNoTracking()
            .OrderBy(x => x.StartUtc).ThenBy(x => x.Id)
            .Select(x => new BackupCalendarEventRecord(
                x.Id, x.Title, x.StartUtc, x.EndUtc, x.AllDay, x.SubjectId, x.PlanId, x.Rrule, x.Note))
            .ToArrayAsync(ct);

        var decks = await db.Set<Deck>().AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new BackupDeckRecord(x.Id, x.Name, x.Description, x.SubjectId, x.NewPerDay, x.ReviewPerDay))
            .ToArrayAsync(ct);

        var cards = await db.Set<Card>().AsNoTracking()
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new BackupCardRecord(
                x.Id, x.DeckId, x.Front, x.Back, x.State.ToString(),
                x.Ease, x.IntervalDays, x.Reps, x.Lapses, x.DueAt))
            .ToArrayAsync(ct);

        var reviewLogs = await db.Set<ReviewLog>().AsNoTracking()
            .OrderBy(x => x.ReviewedAt).ThenBy(x => x.Id)
            .Select(x => new BackupReviewLogRecord(
                x.Id, x.CardId, x.Grade.ToString(), x.ReviewedAt, x.IntervalBefore, x.IntervalAfter))
            .ToArrayAsync(ct);

        var studyLogs = await db.Set<StudyLog>().AsNoTracking()
            .OrderBy(x => x.EndedAtUtc).ThenBy(x => x.Id)
            .Select(x => new BackupStudyLogRecord(
                x.Id, x.Type.ToString(), x.Minutes, x.SubjectId, x.TaskId, x.EndedAtUtc, x.SessionKey))
            .ToArrayAsync(ct);

        var musicItems = await db.Set<MusicItem>().AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenBy(x => x.CreatedAt).ThenBy(x => x.Id)
            .Select(x => new BackupMusicItemRecord(x.Id, x.VideoId, x.PlaylistId, x.Title, x.ThumbUrl, x.SortOrder))
            .ToArrayAsync(ct);

        return new BackupDocument(
            BackupValidator.SupportedFormatVersion,
            clock.UtcNow,
            new BackupSettings(owner.DisplayName, owner.TimeZone, owner.DailyGoalMin, owner.StreakThresholdMin),
            new BackupData(subjects, plans, taskLists, studyTasks, calendarEvents, decks, cards, reviewLogs, studyLogs, musicItems));
    }

    public async Task ReplaceAllAsync(BackupDocument remapped, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await DeleteAllOwnedTablesAsync(ct);

        var data = remapped.Data;

        foreach (var item in data.Subjects)
        {
            var entity = new Subject(item.Name, item.ColorHex);
            db.Add(entity);
            db.Entry(entity).Property(e => e.Id).CurrentValue = item.Id;
        }

        foreach (var item in data.Plans)
        {
            var entity = new Plan(item.Name, item.StartDate, item.EndDate, item.ColorHex);
            db.Add(entity);
            var entry = db.Entry(entity);
            entry.Property(e => e.Id).CurrentValue = item.Id;
            entry.Property(e => e.Goal).CurrentValue = item.Goal;
            entry.Property(e => e.SubjectId).CurrentValue = item.SubjectId;
        }

        foreach (var item in data.TaskLists)
        {
            var entity = new TaskList(item.Name, item.ColorHex, item.SortOrder);
            db.Add(entity);
            db.Entry(entity).Property(e => e.Id).CurrentValue = item.Id;
        }

        foreach (var item in data.StudyTasks)
        {
            var entity = new StudyTask(item.ListId, item.Title);
            entity.Edit(
                item.ListId,
                item.Title,
                item.Note,
                item.DueAt,
                Enum.Parse<TaskPriority>(item.Priority),
                (short?)item.EstimateMin,
                item.SubjectId,
                item.SortOrder);
            if (item.CompletedAt is { } completedAt)
            {
                entity.Toggle(completedAt);
            }

            db.Add(entity);
            var entry = db.Entry(entity);
            entry.Property(e => e.Id).CurrentValue = item.Id;
            entry.Property(e => e.PlanId).CurrentValue = item.PlanId;
        }

        foreach (var item in data.CalendarEvents)
        {
            var entity = new CalendarEvent(item.Title, item.StartUtc, item.EndUtc, item.AllDay, item.SubjectId, item.Note);
            db.Add(entity);
            var entry = db.Entry(entity);
            entry.Property(e => e.Id).CurrentValue = item.Id;
            entry.Property(e => e.PlanId).CurrentValue = item.PlanId;
            entry.Property(e => e.Rrule).CurrentValue = item.Rrule;
        }

        foreach (var item in data.Decks)
        {
            var entity = new Deck(item.Name, item.Description, item.SubjectId, (short)item.NewPerDay, (short)item.ReviewPerDay);
            db.Add(entity);
            db.Entry(entity).Property(e => e.Id).CurrentValue = item.Id;
        }

        foreach (var item in data.Cards)
        {
            var entity = new Card(item.DeckId, item.Front, item.Back, item.DueAt);
            db.Add(entity);
            var entry = db.Entry(entity);
            entry.Property(e => e.Id).CurrentValue = item.Id;
            entry.Property(e => e.State).CurrentValue = Enum.Parse<CardState>(item.State);
            entry.Property(e => e.Ease).CurrentValue = item.Ease;
            entry.Property(e => e.IntervalDays).CurrentValue = item.IntervalDays;
            entry.Property(e => e.Reps).CurrentValue = item.Reps;
            entry.Property(e => e.Lapses).CurrentValue = item.Lapses;
        }

        foreach (var item in data.ReviewLogs)
        {
            var entity = new ReviewLog(item.CardId, Enum.Parse<ReviewGrade>(item.Grade), item.ReviewedAt, item.IntervalBefore, item.IntervalAfter);
            db.Add(entity);
            db.Entry(entity).Property(e => e.Id).CurrentValue = item.Id;
        }

        foreach (var item in data.StudyLogs)
        {
            var entity = new StudyLog(
                Enum.Parse<StudyLogType>(item.Type),
                (short)item.Minutes,
                item.EndedAtUtc,
                item.SessionKey,
                item.SubjectId,
                item.TaskId);
            db.Add(entity);
            db.Entry(entity).Property(e => e.Id).CurrentValue = item.Id;
        }

        foreach (var item in data.MusicItems)
        {
            var entity = new MusicItem(item.Title, item.VideoId, item.PlaylistId, item.ThumbUrl);
            entity.PlaceAt(item.SortOrder);
            db.Add(entity);
            db.Entry(entity).Property(e => e.Id).CurrentValue = item.Id;
        }

        if (remapped.Settings is { } settings)
        {
            var owner = await db.Set<Owner>().SingleAsync(o => o.Id == currentOwner.OwnerId, ct);
            owner.ChangeDisplayName(settings.DisplayName);
            owner.ChangeTimeZone(settings.TimeZone);
            owner.ChangeDailyGoal(settings.DailyGoalMin);
            owner.ChangeStreakThreshold(settings.StreakThresholdMin);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task EraseAllAsync(CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        await DeleteAllOwnedTablesAsync(ct);

        var owner = await db.Set<Owner>().SingleAsync(o => o.Id == currentOwner.OwnerId, ct);
        owner.ChangeDisplayName(null);
        owner.ChangeDailyGoal(60);
        owner.ChangeStreakThreshold(10);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task DeleteAllOwnedTablesAsync(CancellationToken ct)
    {
        // Xoa theo thu tu con truoc de khong vuong FK (Global Query Filter loc theo CurrentOwnerId).
        await db.Set<ReviewLog>().ExecuteDeleteAsync(ct);
        await db.Set<Card>().ExecuteDeleteAsync(ct);
        await db.Set<Deck>().ExecuteDeleteAsync(ct);
        await db.Set<StudyLog>().ExecuteDeleteAsync(ct);
        await db.Set<StudyTask>().ExecuteDeleteAsync(ct);
        await db.Set<TaskList>().ExecuteDeleteAsync(ct);
        await db.Set<CalendarEvent>().ExecuteDeleteAsync(ct);
        await db.Set<Plan>().ExecuteDeleteAsync(ct);
        await db.Set<Subject>().ExecuteDeleteAsync(ct);
        await db.Set<MusicItem>().ExecuteDeleteAsync(ct);
    }
}
