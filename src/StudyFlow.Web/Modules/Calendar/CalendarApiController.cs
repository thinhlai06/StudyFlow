using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Calendar;

/// <summary>
/// /api/calendar/events (docs/api/paths/calendar.yaml). Mong: doc tham so ISO 8601 UTC, goi use case, tra mang ket qua.
/// Khong nhan ownerId o dau (R1); loi tham so la ValidationFailedException, ApiExceptionFilter chuyen thanh ProblemDetails 400.
/// </summary>
[ApiController]
[Route("api/calendar/events")]
public sealed class CalendarApiController(ListCalendarOccurrences listCalendarOccurrences) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EventOccurrenceDto>>> List(
        [FromQuery] string? start,
        [FromQuery] string? end,
        CancellationToken cancellationToken)
    {
        var (startUtc, endUtc) = ParseRange(start, end);
        return Ok(await listCalendarOccurrences.HandleAsync(startUtc, endUtc, cancellationToken));
    }

    private static (DateTime StartUtc, DateTime EndUtc) ParseRange(string? start, string? end)
    {
        var errors = new Dictionary<string, string[]>();

        DateTime? parsedStart = TryParseIsoUtc(start, "start", errors);
        DateTime? parsedEnd = TryParseIsoUtc(end, "end", errors);

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return (parsedStart!.Value, parsedEnd!.Value);
    }

    private static DateTime? TryParseIsoUtc(string? raw, string field, Dictionary<string, string[]> errors)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            errors[field] = [$"Thiếu tham số {field}."];
            return null;
        }

        if (!DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var value)
            || value.Kind != DateTimeKind.Utc)
        {
            errors[field] = [$"Tham số {field} phải là thời điểm ISO 8601 UTC (ví dụ 2026-12-01T00:00:00Z)."];
            return null;
        }

        return value;
    }
}
