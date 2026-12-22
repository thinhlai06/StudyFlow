using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Web.Modules.Platform;

[ApiController]
public sealed class BackupApiController(BackupService backup, IClock clock) : ControllerBase
{
    private const long MaxBackupBytes = 5 * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    [HttpGet("api/backup/status")]
    [ResponseCache(NoStore = true)]
    public Task<BackupStatusDto> Status(CancellationToken ct) => backup.GetStatusAsync(ct);

    [HttpGet("api/backup")]
    [ResponseCache(NoStore = true)]
    public async Task<IActionResult> Download(CancellationToken ct)
    {
        var doc = await backup.ExportAsync(ct);
        var timeZone = doc.Settings?.TimeZone ?? "Asia/Ho_Chi_Minh";
        var today = LearningDay.From(clock.UtcNow, timeZone).Date;
        var fileName = $"studyflow-backup-{today.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.json";
        var bytes = JsonSerializer.SerializeToUtf8Bytes(doc, JsonOptions);
        return File(bytes, "application/json; charset=utf-8", fileName);
    }

    [HttpPost("api/backup/preview")]
    [RequestSizeLimit(MaxBackupBytes)]
    public async Task<ActionResult<RestorePreviewDto>> Preview(CancellationToken ct)
    {
        var doc = await ReadDocumentAsync(ct);
        return Ok(BackupService.Preview(doc));
    }

    [HttpPost("api/backup/restore")]
    [RequestSizeLimit(MaxBackupBytes)]
    public async Task<ActionResult<RestorePreviewDto>> Restore(CancellationToken ct)
    {
        var doc = await ReadDocumentAsync(ct);
        return Ok(await backup.RestoreAsync(doc, ct));
    }

    [HttpPost("api/data/erase")]
    public async Task<IActionResult> Erase([FromBody] EraseDataRequest? request, CancellationToken ct)
    {
        await backup.EraseAsync(request?.ConfirmText, ct);
        return NoContent();
    }

    private async Task<BackupDocument?> ReadDocumentAsync(CancellationToken ct)
    {
        if (Request.ContentLength > MaxBackupBytes)
        {
            throw new LimitExceededException("Tệp sao lưu vượt quá giới hạn tối đa 5 MB.");
        }

        try
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[16 * 1024];
            long total = 0;
            int read;
            while ((read = await Request.Body.ReadAsync(chunk, ct)) > 0)
            {
                total += read;
                if (total > MaxBackupBytes)
                {
                    throw new LimitExceededException("Tệp sao lưu vượt quá giới hạn tối đa 5 MB.");
                }

                buffer.Write(chunk, 0, read);
            }

            buffer.Position = 0;
            return await JsonSerializer.DeserializeAsync<BackupDocument>(buffer, JsonOptions, ct);
        }
        catch (JsonException)
        {
            throw new ValidationFailedException("file", "Tệp JSON không hợp lệ hoặc bị hỏng.");
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            throw new LimitExceededException("Tệp sao lưu vượt quá giới hạn tối đa 5 MB.");
        }
    }

    public sealed record EraseDataRequest(string? ConfirmText);
}
