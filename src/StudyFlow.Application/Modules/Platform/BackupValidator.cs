using System.Text.RegularExpressions;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Modules.Platform;

public static partial class BackupValidator
{
    public const int SupportedFormatVersion = 1;
    public const int MaxCards = 5000;
    public const int MaxCalendarEvents = 2000;
    public const int MaxStudyTasks = 1000;
    public const int MaxMusicItems = 50;

    private static readonly HashSet<string> ValidPriorities = new(StringComparer.Ordinal) { "Low", "Normal", "High" };
    private static readonly HashSet<string> ValidCardStates = new(StringComparer.Ordinal) { "New", "Learning", "Review" };
    private static readonly HashSet<string> ValidReviewGrades = new(StringComparer.Ordinal) { "Again", "Hard", "Good", "Easy" };
    private static readonly HashSet<string> ValidStudyLogTypes = new(StringComparer.Ordinal) { "Focus", "Review" };

    public static void Validate(BackupDocument? doc)
    {
        if (doc is null)
        {
            throw new ValidationFailedException("file", "Tệp sao lưu không hợp lệ hoặc bị trống.");
        }

        var errors = new Dictionary<string, string[]>();
        if (doc.FormatVersion != SupportedFormatVersion)
        {
            errors["formatVersion"] = [$"Chỉ hỗ trợ phiên bản định dạng {SupportedFormatVersion}."];
        }

        if (doc.ExportedAt == default)
        {
            errors["exportedAt"] = ["Thiếu thời điểm xuất tệp sao lưu (exportedAt)."];
        }

        if (doc.Data is null)
        {
            errors["data"] = ["Thiếu trường data trong tệp sao lưu."];
            throw new ValidationFailedException(errors);
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        var data = doc.Data;
        var subjects = data.Subjects ?? [];
        var plans = data.Plans ?? [];
        var taskLists = data.TaskLists ?? [];
        var studyTasks = data.StudyTasks ?? [];
        var calendarEvents = data.CalendarEvents ?? [];
        var decks = data.Decks ?? [];
        var cards = data.Cards ?? [];
        var reviewLogs = data.ReviewLogs ?? [];
        var studyLogs = data.StudyLogs ?? [];
        var musicItems = data.MusicItems ?? [];

        if (cards.Count > MaxCards)
        {
            throw new LimitExceededException($"Tệp sao lưu vượt quá giới hạn tối đa {MaxCards:N0} thẻ.");
        }

        if (calendarEvents.Count > MaxCalendarEvents)
        {
            throw new LimitExceededException($"Tệp sao lưu vượt quá giới hạn tối đa {MaxCalendarEvents:N0} sự kiện lịch.");
        }

        if (studyTasks.Count > MaxStudyTasks)
        {
            throw new LimitExceededException($"Tệp sao lưu vượt quá giới hạn tối đa {MaxStudyTasks:N0} việc cần làm.");
        }

        if (musicItems.Count > MaxMusicItems)
        {
            throw new LimitExceededException($"Tệp sao lưu vượt quá giới hạn tối đa {MaxMusicItems} mục nhạc.");
        }

        if (doc.Settings is { } settings)
        {
            ValidateSettings(settings, errors);
        }

        var subjectIds = CollectUniqueIds(subjects.Select(x => x.Id), "data.subjects", errors);
        var planIds = CollectUniqueIds(plans.Select(x => x.Id), "data.plans", errors);
        var taskListIds = CollectUniqueIds(taskLists.Select(x => x.Id), "data.taskLists", errors);
        var taskIds = CollectUniqueIds(studyTasks.Select(x => x.Id), "data.studyTasks", errors);
        _ = CollectUniqueIds(calendarEvents.Select(x => x.Id), "data.calendarEvents", errors);
        var deckIds = CollectUniqueIds(decks.Select(x => x.Id), "data.decks", errors);
        var cardIds = CollectUniqueIds(cards.Select(x => x.Id), "data.cards", errors);
        _ = CollectUniqueIds(reviewLogs.Select(x => x.Id), "data.reviewLogs", errors);
        _ = CollectUniqueIds(studyLogs.Select(x => x.Id), "data.studyLogs", errors);
        _ = CollectUniqueIds(musicItems.Select(x => x.Id), "data.musicItems", errors);

        var subjectNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in subjects)
        {
            var trimmed = s.Name?.Trim();
            if (!IsValidText(trimmed, 1, 100) || !IsHexColor(s.ColorHex) || !subjectNames.Add(trimmed!))
            {
                AddError(errors, "data.subjects", "Môn học có tên trùng lặp/không hợp lệ hoặc mã màu không hợp lệ.");
                break;
            }
        }

        if (plans.Any(p => !IsValidText(p.Name?.Trim(), 1, 100)
            || (p.Goal is { Length: > 500 } || p.Goal?.Contains('\0') == true)
            || !IsHexColor(p.ColorHex)
            || p.EndDate < p.StartDate
            || (p.SubjectId is { } sid && !subjectIds.Contains(sid))))
        {
            AddError(errors, "data.plans", "Kế hoạch có dữ liệu hoặc khóa ngoại subjectId không hợp lệ.");
        }

        if (taskLists.Any(l => !IsValidText(l.Name?.Trim(), 1, 100) || !IsHexColor(l.ColorHex)))
        {
            AddError(errors, "data.taskLists", "Danh sách việc thiếu tên hoặc mã màu hợp lệ.");
        }

        if (studyTasks.Any(t => !IsValidText(t.Title?.Trim(), 1, 200)
            || (t.Note is { Length: > 2000 } || t.Note?.Contains('\0') == true)
            || !taskListIds.Contains(t.ListId)
            || !ValidPriorities.Contains(t.Priority ?? string.Empty)
            || (t.EstimateMin is < 1 or > 1440)
            || (t.SubjectId is { } sid && !subjectIds.Contains(sid))
            || (t.PlanId is { } pid && !planIds.Contains(pid))))
        {
            AddError(errors, "data.studyTasks", "Việc cần làm có dữ liệu hoặc khóa ngoại không hợp lệ.");
        }

        if (calendarEvents.Any(e => !IsValidText(e.Title?.Trim(), 1, 200)
            || (e.Note is { Length: > 2000 } || e.Note?.Contains('\0') == true)
            || (e.Rrule is { Length: > 200 } || e.Rrule?.Contains('\0') == true)
            || e.EndUtc <= e.StartUtc
            || (e.SubjectId is { } sid && !subjectIds.Contains(sid))
            || (e.PlanId is { } pid && !planIds.Contains(pid))))
        {
            AddError(errors, "data.calendarEvents", "Sự kiện lịch có dữ liệu hoặc khóa ngoại không hợp lệ.");
        }

        if (decks.Any(d => !IsValidText(d.Name?.Trim(), 1, 100)
            || (d.Description is { Length: > 500 } || d.Description?.Contains('\0') == true)
            || d.NewPerDay is < 0 or > 1000
            || d.ReviewPerDay is < 0 or > 10000
            || (d.SubjectId is { } sid && !subjectIds.Contains(sid))))
        {
            AddError(errors, "data.decks", "Bộ thẻ có dữ liệu hoặc khóa ngoại subjectId không hợp lệ.");
        }

        if (cards.Any(c => !deckIds.Contains(c.DeckId)
            || string.IsNullOrWhiteSpace(c.Front) || c.Front.Length > 2000 || c.Front.Contains('\0')
            || string.IsNullOrWhiteSpace(c.Back) || c.Back.Length > 2000 || c.Back.Contains('\0')
            || !ValidCardStates.Contains(c.State ?? string.Empty)
            || c.Ease < 1.30m || c.Ease > 99.99m
            || c.IntervalDays < 0 || c.Reps < 0 || c.Lapses < 0))
        {
            AddError(errors, "data.cards", "Thẻ ghi nhớ có dữ liệu hoặc khóa ngoại deckId không hợp lệ.");
        }

        if (reviewLogs.Any(r => !cardIds.Contains(r.CardId)
            || !ValidReviewGrades.Contains(r.Grade ?? string.Empty)
            || r.IntervalBefore < 0 || r.IntervalAfter < 0))
        {
            AddError(errors, "data.reviewLogs", "Lịch sử ôn có dữ liệu hoặc khóa ngoại cardId không hợp lệ.");
        }

        var sessionKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var log in studyLogs)
        {
            if (!ValidStudyLogTypes.Contains(log.Type ?? string.Empty)
                || log.Minutes is < 1 or > 240
                || string.IsNullOrWhiteSpace(log.SessionKey)
                || log.SessionKey.Length is < 8 or > 100
                || !sessionKeys.Add(log.SessionKey)
                || (log.SubjectId is { } sid && !subjectIds.Contains(sid))
                || (log.TaskId is { } tid && !taskIds.Contains(tid)))
            {
                AddError(errors, "data.studyLogs", "Nhật ký học có dữ liệu, khóa phiên trùng lặp hoặc khóa ngoại không hợp lệ.");
                break;
            }
        }

        if (musicItems.Any(m => !IsValidText(m.Title?.Trim(), 1, 200)
            || !IsValidYouTubeSource(m.VideoId, m.PlaylistId)))
        {
            AddError(errors, "data.musicItems", "Mục nhạc có dữ liệu hoặc nguồn YouTube không hợp lệ.");
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }
    }

    private static bool IsValidText(string? value, int minLen, int maxLen) =>
        value is not null && value.Length >= minLen && value.Length <= maxLen && !value.Any(char.IsControl);

    private static bool IsHexColor(string? value) =>
        value is not null && HexColorRegex().IsMatch(value);

    private static bool IsValidYouTubeSource(string? videoId, string? playlistId) =>
        playlistId is null
            ? videoId is not null && VideoIdRegex().IsMatch(videoId)
            : videoId is null && PlaylistIdRegex().IsMatch(playlistId);

    private static void ValidateSettings(BackupSettings settings, Dictionary<string, string[]> errors)
    {
        var nameError = OwnerSettingsRules.ValidateDisplayName(settings.DisplayName, out _);
        if (nameError is not null)
        {
            AddError(errors, "settings.displayName", nameError);
        }

        var tzError = OwnerSettingsRules.ValidateTimeZone(settings.TimeZone);
        if (tzError is not null)
        {
            AddError(errors, "settings.timeZone", tzError);
        }

        var goalError = OwnerSettingsRules.ValidateDailyGoal(settings.DailyGoalMin);
        if (goalError is not null)
        {
            AddError(errors, "settings.dailyGoalMin", goalError);
        }

        var streakError = OwnerSettingsRules.ValidateStreakThreshold(settings.StreakThresholdMin);
        if (streakError is not null)
        {
            AddError(errors, "settings.streakThresholdMin", streakError);
        }
    }

    private static HashSet<Guid> CollectUniqueIds(IEnumerable<Guid> ids, string key, Dictionary<string, string[]> errors)
    {
        var set = new HashSet<Guid>();
        foreach (var id in ids)
        {
            if (id == Guid.Empty || !set.Add(id))
            {
                AddError(errors, key, "Danh sách chứa mã định danh rỗng hoặc bị trùng lặp.");
                break;
            }
        }

        return set;
    }

    private static void AddError(Dictionary<string, string[]> errors, string key, string message)
    {
        if (!errors.ContainsKey(key))
        {
            errors[key] = [message];
        }
    }

    [GeneratedRegex(@"\A#[0-9A-Fa-f]{6}\z")]
    private static partial Regex HexColorRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{11}\z")]
    private static partial Regex VideoIdRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9_-]{10,64}\z")]
    private static partial Regex PlaylistIdRegex();
}
