using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Focus;

[ApiController]
[Route("api/studylogs")]
public sealed class StudyLogsApiController(IStudyLogService studyLogs) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Record([FromBody] JsonElement input, CancellationToken cancellationToken)
    {
        var result = await studyLogs.RecordAsync(ParseRequest(input), cancellationToken);
        var entry = result.Entry;
        var body = new
        {
            entry.Id,
            Type = entry.Kind.ToString(),
            entry.Minutes,
            entry.SubjectId,
            entry.TaskId,
            entry.EndedAtUtc,
            entry.SessionKey,
        };
        return result.Created ? StatusCode(StatusCodes.Status201Created, body) : Ok(body);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(
        [FromQuery] string? from,
        [FromQuery(Name = "to")] string? toDay,
        [FromQuery] string? groupBy,
        CancellationToken cancellationToken)
    {
        var start = ParseDate(from, "from");
        var end = ParseDate(toDay, "to");
        if (end.DayNumber - start.DayNumber >= 400)
        {
            throw new ValidationFailedException("to", "Khoảng tổng hợp tối đa 400 ngày.");
        }
        var group = groupBy switch
        {
            null or "day" => StudyGroupBy.Day,
            "week" => StudyGroupBy.Week,
            "subject" => StudyGroupBy.Subject,
            _ => throw new ValidationFailedException("groupBy", "Chỉ hỗ trợ day, week hoặc subject."),
        };
        var result = await studyLogs.GetSummaryAsync(start, end, group, cancellationToken);
        return Ok(new { GroupBy = result.GroupBy.ToString().ToLowerInvariant(), result.Items, result.TotalMinutes });
    }

    private static DateOnly ParseDate(string? raw, string field) =>
        DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new ValidationFailedException(field, "Ngày phải có định dạng YYYY-MM-DD.");

    private static RecordStudyLogRequest ParseRequest(JsonElement input)
    {
        if (input.ValueKind != JsonValueKind.Object)
        {
            throw new ValidationFailedException(string.Empty, "Yêu cầu phải là một đối tượng JSON.");
        }

        var kind = ReadString(input, "type") switch
        {
            "Focus" => StudyLogKind.Focus,
            "Review" => StudyLogKind.Review,
            _ => throw new ValidationFailedException("type", "Loại phiên học phải là Focus hoặc Review."),
        };
        if (!input.TryGetProperty("minutes", out var minutes) || minutes.ValueKind != JsonValueKind.Number
            || !minutes.TryGetInt32(out var count))
        {
            throw new ValidationFailedException("minutes", "Số phút phải là số nguyên.");
        }
        if (!input.TryGetProperty("endedAtUtc", out var endedAtUtc) || endedAtUtc.ValueKind != JsonValueKind.String
            || !endedAtUtc.TryGetDateTime(out var endedAt))
        {
            throw new ValidationFailedException("endedAtUtc", "Thời điểm kết thúc phải có định dạng ISO 8601 UTC.");
        }
        var sessionKey = ReadString(input, "sessionKey")
            ?? throw new ValidationFailedException("sessionKey", "Cần có khóa phiên học.");
        return new RecordStudyLogRequest(kind, count, endedAt, sessionKey, ReadId(input, "subjectId"), ReadId(input, "taskId"));
    }

    private static string? ReadString(JsonElement input, string field) =>
        input.TryGetProperty(field, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static Guid? ReadId(JsonElement input, string field)
    {
        if (!input.TryGetProperty(field, out var property) || property.ValueKind == JsonValueKind.Null)
        {
            return null;
        }
        return property.ValueKind == JsonValueKind.String && property.TryGetGuid(out var id)
            ? id
            : throw new ValidationFailedException(field, "Mã không hợp lệ.");
    }
}
