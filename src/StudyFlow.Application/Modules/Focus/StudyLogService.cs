using System.Globalization;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Focus;

public sealed class StudyLogService(
    IStudyLogRepository repository, ISubjectLookup subjects, IOwnerSettings settings, IClock clock, ITaskLookup tasks) : IStudyLogService
{
    public async Task<RecordStudyLogResult> RecordAsync(RecordStudyLogRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = new Dictionary<string, string[]>();
        if (!Enum.IsDefined(request.Kind))
        {
            errors["type"] = ["Loại phiên học phải là Focus hoặc Review."];
        }
        if (request.Minutes is < StudyLog.MinMinutes or > StudyLog.MaxMinutes)
        {
            errors["minutes"] = ["Số phút phải từ 1 đến 240."];
        }
        if (request.SessionKey is null or { Length: < StudyLog.MinSessionKeyLength or > StudyLog.MaxSessionKeyLength })
        {
            errors["sessionKey"] = ["Khóa phiên phải dài từ 8 đến 100 ký tự."];
        }
        if (request.EndedAtUtc.Kind != DateTimeKind.Utc || request.EndedAtUtc - clock.UtcNow > TimeSpan.FromMinutes(5))
        {
            errors["endedAtUtc"] = ["Thời điểm kết thúc phải là UTC và không được sau hiện tại quá 5 phút."];
        }
        if (request.TaskId is { } taskId && !await tasks.ExistsAsync(taskId, ct))
        {
            errors["taskId"] = ["Việc cần làm không hợp lệ."];
        }
        if (request.SubjectId is { } subjectId && !await subjects.ExistsAsync(subjectId, ct))
        {
            errors["subjectId"] = ["Môn học không hợp lệ."];
        }
        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        var type = request.Kind == StudyLogKind.Focus ? StudyLogType.Focus : StudyLogType.Review;
        var entry = new StudyLog(type, (short)request.Minutes, request.EndedAtUtc, request.SessionKey!, request.SubjectId, request.TaskId);
        var (saved, created) = await repository.AddOnceAsync(entry, ct);
        var kind = saved.Type == StudyLogType.Focus ? StudyLogKind.Focus : StudyLogKind.Review;
        return new RecordStudyLogResult(
            new StudyLogEntry(saved.Id, kind, saved.Minutes, saved.SubjectId, saved.TaskId, saved.EndedAtUtc, saved.SessionKey),
            created);
    }

    public async Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesByDayAsync(DateOnly from, DateOnly toDay, CancellationToken ct)
    {
        var (sessions, zone) = await ReadRangeAsync(from, toDay, ct);
        return StudyLogAggregator.SumByLearningDay(sessions, zone);
    }

    public async Task<StudySummaryResult> GetSummaryAsync(DateOnly from, DateOnly toDay, StudyGroupBy groupBy, CancellationToken ct)
    {
        if (!Enum.IsDefined(groupBy))
        {
            throw new ValidationFailedException("groupBy", "Chỉ hỗ trợ gom theo ngày, tuần hoặc môn học.");
        }

        var (sessions, zone) = await ReadRangeAsync(from, toDay, ct);
        if (groupBy == StudyGroupBy.Subject)
        {
            var subjectsByMinutes = StudyLogAggregator.SumBySubject(sessions)
                .OrderByDescending(group => group.Value)
                .ThenBy(group => group.Key, StringComparer.Ordinal)
                .Select(group => new StudyMinutes(group.Key, group.Value))
                .ToArray();
            return new StudySummaryResult(groupBy, subjectsByMinutes, subjectsByMinutes.Sum(item => item.Minutes));
        }

        var totals = StudyLogAggregator.SumByLearningDay(sessions, zone);
        if (groupBy == StudyGroupBy.Week)
        {
            totals = StudyLogAggregator.SumByWeek(totals);
        }
        var items = totals.OrderBy(day => day.Key)
            .Select(day => new StudyMinutes(day.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), day.Value))
            .ToArray();
        return new StudySummaryResult(groupBy, items, items.Sum(item => item.Minutes));
    }

    private async Task<(IReadOnlyList<StudyLogSample> Sessions, TimeZoneInfo Zone)> ReadRangeAsync(
        DateOnly from, DateOnly toDay, CancellationToken ct)
    {
        if (from > toDay)
        {
            throw new ValidationFailedException("to", "Ngày cuối phải từ ngày đầu trở đi.");
        }

        var owner = await settings.GetAsync(ct);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(owner.TimeZone);
        var startUtc = new LearningDay(from).StartUtc(zone);
        DateTime? endUtc = toDay == DateOnly.MaxValue ? null : new LearningDay(toDay.AddDays(1)).StartUtc(zone);
        return (await repository.ListAsync(startUtc, endUtc, ct), zone);
    }
}
