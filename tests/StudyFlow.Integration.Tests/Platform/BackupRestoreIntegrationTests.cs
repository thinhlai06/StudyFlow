using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using StudyFlow.Application.Modules.Platform;

namespace StudyFlow.Integration.Tests.Platform;

public sealed class BackupRestoreIntegrationTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly StudyFlowWebFactory factory = new(db.ConnectionString);

    public void Dispose() => factory.Dispose();

    private HttpClient CreateSpaceClient()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });
        using var init = client.GetAsync("/").GetAwaiter().GetResult();
        init.EnsureSuccessStatusCode();
        return client;
    }

    [Fact]
    public async Task Ac01_ExportBackup_ReturnsAttachmentJsonWithAllTenTablesAndNoOwnerId()
    {
        using var client = CreateSpaceClient();
        await client.PatchAsJsonAsync("/api/settings", new { displayName = "Minh", dailyGoalMin = 90, streakThresholdMin = 15 });
        var subject = await CreateSubjectAsync(client, "Toán", "#2563EB");
        await CreateEventAsync(client, "Ôn Toán", subject);
        var listId = await GetDefaultTaskListIdAsync(client);
        var taskId = await CreateTaskAsync(client, listId, "Làm bài 1", subject);
        var deckId = await CreateDeckAsync(client, "Từ vựng", subject);
        await CreateCardAsync(client, deckId, "Hello", "Xin chào");
        await CreateStudyLogAsync(client, subject, taskId, "backup-ac01-session-1");

        using var response = await client.GetAsync("/api/backup");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Contains("studyflow-backup-", response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName ?? string.Empty);

        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("ownerId", raw, StringComparison.OrdinalIgnoreCase);

        var doc = JsonSerializer.Deserialize<BackupDocument>(raw, JsonOptions);
        Assert.NotNull(doc);
        Assert.Equal(1, doc!.FormatVersion);
        Assert.Equal("Minh", doc.Settings?.DisplayName);
        Assert.Equal(90, doc.Settings?.DailyGoalMin);
        Assert.Single(doc.Data.Subjects);
        Assert.Single(doc.Data.CalendarEvents);
        Assert.Single(doc.Data.TaskLists);
        Assert.Single(doc.Data.StudyTasks);
        Assert.Single(doc.Data.Decks);
        Assert.Single(doc.Data.Cards);
        Assert.Single(doc.Data.StudyLogs);
    }

    [Fact]
    public async Task Ac02_PreviewBackup_ReturnsCountsWithoutMutatingDatabase()
    {
        using var ownerA = CreateSpaceClient();
        var subjectA = await CreateSubjectAsync(ownerA, "Vật lý", "#DC2626");
        await CreateEventAsync(ownerA, "Học Lý", subjectA);
        var backupJson = await ownerA.GetStringAsync("/api/backup");

        using var ownerB = CreateSpaceClient();
        await CreateSubjectAsync(ownerB, "Hóa học", "#059669");

        using var content = new StringContent(backupJson, Encoding.UTF8, "application/json");
        using var previewResponse = await ownerB.PostAsync("/api/backup/preview", content);

        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        var preview = await previewResponse.Content.ReadFromJsonAsync<RestorePreviewDto>(JsonOptions);
        Assert.NotNull(preview);
        Assert.Equal(1, preview!.FormatVersion);
        Assert.Equal(1, preview.Counts["subjects"]);
        Assert.Equal(1, preview.Counts["calendarEvents"]);

        var ownerBSubjects = await ownerB.GetStringAsync("/api/subjects");
        Assert.Contains("Hóa học", ownerBSubjects);
        Assert.DoesNotContain("Vật lý", ownerBSubjects);
    }

    [Fact]
    public async Task Ac03_Ac06_RestoreBackup_RemapsIdsIntoOwnerBWithoutAffectingOwnerA()
    {
        using var ownerA = CreateSpaceClient();
        await ownerA.PatchAsJsonAsync("/api/settings", new { displayName = "An", dailyGoalMin = 120, streakThresholdMin = 20 });
        var subjectA = await CreateSubjectAsync(ownerA, "Giải tích", "#2563EB");
        await CreateEventAsync(ownerA, "Lịch A", subjectA);
        var listA = await GetDefaultTaskListIdAsync(ownerA);
        var taskA = await CreateTaskAsync(ownerA, listA, "Việc A", subjectA);
        var deckA = await CreateDeckAsync(ownerA, "Bộ thẻ A", subjectA);
        await CreateCardAsync(ownerA, deckA, "Mặt trước A", "Mặt sau A");
        await CreateStudyLogAsync(ownerA, subjectA, taskA, "backup-ac03-session-1");

        var backupJsonA = await ownerA.GetStringAsync("/api/backup");
        var exportedA = JsonSerializer.Deserialize<BackupDocument>(backupJsonA, JsonOptions)!;

        using var ownerB = CreateSpaceClient();
        await CreateSubjectAsync(ownerB, "Dữ liệu cũ B", "#059669");

        using var restoreContent = new StringContent(backupJsonA, Encoding.UTF8, "application/json");
        using var restoreResponse = await ownerB.PostAsync("/api/backup/restore", restoreContent);

        Assert.Equal(HttpStatusCode.OK, restoreResponse.StatusCode);

        var backupJsonB = await ownerB.GetStringAsync("/api/backup");
        var exportedB = JsonSerializer.Deserialize<BackupDocument>(backupJsonB, JsonOptions)!;

        Assert.Equal("An", exportedB.Settings?.DisplayName);
        Assert.Equal(120, exportedB.Settings?.DailyGoalMin);
        Assert.Single(exportedB.Data.Subjects);
        Assert.Equal("Giải tích", exportedB.Data.Subjects[0].Name);
        Assert.NotEqual(exportedA.Data.Subjects[0].Id, exportedB.Data.Subjects[0].Id);
        Assert.Equal(exportedB.Data.Subjects[0].Id, exportedB.Data.CalendarEvents[0].SubjectId);
        Assert.Equal(exportedB.Data.Subjects[0].Id, exportedB.Data.StudyTasks[0].SubjectId);
        Assert.Equal(exportedB.Data.TaskLists[0].Id, exportedB.Data.StudyTasks[0].ListId);
        Assert.Equal(exportedB.Data.Decks[0].Id, exportedB.Data.Cards[0].DeckId);
        Assert.Equal(exportedB.Data.StudyTasks[0].Id, exportedB.Data.StudyLogs[0].TaskId);

        // Owner A remains completely untouched with its original IDs.
        var ownerAAfter = JsonSerializer.Deserialize<BackupDocument>(await ownerA.GetStringAsync("/api/backup"), JsonOptions)!;
        Assert.Equal(exportedA.Data.Subjects[0].Id, ownerAAfter.Data.Subjects[0].Id);
        Assert.Single(ownerAAfter.Data.StudyTasks);
    }

    [Fact]
    public async Task Ac04_InvalidJsonOrBrokenFk_Returns400AndKeepsExistingData()
    {
        using var client = CreateSpaceClient();
        await CreateSubjectAsync(client, "Môn hiện có", "#2563EB");

        using var badJson = new StringContent("{not valid json", Encoding.UTF8, "application/json");
        using var badJsonResponse = await client.PostAsync("/api/backup/restore", badJson);
        Assert.Equal(HttpStatusCode.BadRequest, badJsonResponse.StatusCode);

        var brokenDoc = new BackupDocument(
            1,
            DateTime.UtcNow,
            null,
            new BackupData([], [], [], [], [], [],
                [new BackupCardRecord(Guid.CreateVersion7(), Guid.CreateVersion7(), "Q", "A", "New", 2.5m, 0, 0, 0, DateTime.UtcNow)],
                [], [], []));
        using var brokenFkResponse = await client.PostAsJsonAsync("/api/backup/restore", brokenDoc);
        Assert.Equal(HttpStatusCode.BadRequest, brokenFkResponse.StatusCode);

        var subjectsAfter = await client.GetStringAsync("/api/subjects");
        Assert.Contains("Môn hiện có", subjectsAfter);
    }

    [Fact]
    public async Task Ac05_ExceedingLimits_Returns422AndKeepsExistingData()
    {
        using var client = CreateSpaceClient();
        await CreateSubjectAsync(client, "Giữ nguyên", "#2563EB");

        var tooManyMusic = Enumerable.Range(0, 51)
            .Select(i => new BackupMusicItemRecord(Guid.CreateVersion7(), "dQw4w9WgXcQ", null, $"Track {i}", null, i))
            .ToArray();
        var doc = new BackupDocument(1, DateTime.UtcNow, null, new BackupData([], [], [], [], [], [], [], [], [], tooManyMusic));

        using var response = await client.PostAsJsonAsync("/api/backup/preview", doc);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        using var restoreResponse = await client.PostAsJsonAsync("/api/backup/restore", doc);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, restoreResponse.StatusCode);

        var subjectsAfter = await client.GetStringAsync("/api/subjects");
        Assert.Contains("Giữ nguyên", subjectsAfter);
    }

    [Fact]
    public async Task Ac05_PayloadOver5Mb_Returns422()
    {
        using var client = CreateSpaceClient();
        var oversized = new string('a', (5 * 1024 * 1024) + 128);
        using var content = new StringContent(oversized, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync("/api/backup/preview", content);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Ac07_Ac08_EraseData_RejectsWrongTextAndErasesOnlyCurrentOwnerResettingSettings()
    {
        using var ownerA = CreateSpaceClient();
        await ownerA.PatchAsJsonAsync("/api/settings", new { displayName = "Lan", timeZone = "Asia/Tokyo", dailyGoalMin = 150, streakThresholdMin = 25 });
        await CreateSubjectAsync(ownerA, "Môn A", "#2563EB");

        using var ownerB = CreateSpaceClient();
        await CreateSubjectAsync(ownerB, "Môn B", "#059669");

        using var wrongResponse = await ownerA.PostAsJsonAsync("/api/data/erase", new { confirmText = "XOA TOAN BO" });
        Assert.Equal(HttpStatusCode.BadRequest, wrongResponse.StatusCode);
        Assert.Contains("Môn A", await ownerA.GetStringAsync("/api/subjects"));

        using var okResponse = await ownerA.PostAsJsonAsync("/api/data/erase", new { confirmText = "XÓA TOÀN BỘ" });
        Assert.Equal(HttpStatusCode.NoContent, okResponse.StatusCode);

        var afterEraseA = JsonSerializer.Deserialize<BackupDocument>(await ownerA.GetStringAsync("/api/backup"), JsonOptions)!;
        Assert.Empty(afterEraseA.Data.Subjects);
        Assert.Null(afterEraseA.Settings?.DisplayName);
        Assert.Equal(60, afterEraseA.Settings?.DailyGoalMin);
        Assert.Equal(10, afterEraseA.Settings?.StreakThresholdMin);
        Assert.Equal("Asia/Tokyo", afterEraseA.Settings?.TimeZone);

        Assert.Contains("Môn B", await ownerB.GetStringAsync("/api/subjects"));
    }

    [Fact]
    public async Task Ac09_BackupStatus_ReturnsCurrentOwnerCounts_AndIsolatesTwoSpaces()
    {
        using var ownerA = CreateSpaceClient();
        var subjectA = await CreateSubjectAsync(ownerA, "Toán 140", "#2563EB");
        await CreateEventAsync(ownerA, "Buổi học 140", subjectA);
        var listA = await GetDefaultTaskListIdAsync(ownerA);
        var taskA = await CreateTaskAsync(ownerA, listA, "Bài tập 140", subjectA);
        var deckA = await CreateDeckAsync(ownerA, "Từ vựng 140", subjectA);
        await CreateCardAsync(ownerA, deckA, "Q1", "A1");
        await CreateCardAsync(ownerA, deckA, "Q2", "A2");
        await CreateStudyLogAsync(ownerA, subjectA, taskA, "backup-status-session-140");

        using var ownerB = CreateSpaceClient();

        using var resA = await ownerA.GetAsync("/api/backup/status");
        Assert.Equal(HttpStatusCode.OK, resA.StatusCode);
        var statusA = await resA.Content.ReadFromJsonAsync<BackupStatusDto>(JsonOptions);
        Assert.NotNull(statusA);
        Assert.Equal(7, statusA!.TotalRecords);
        Assert.Equal(1, statusA.Subjects);
        Assert.Equal(1, statusA.Events);
        Assert.Equal(1, statusA.Tasks);
        Assert.Equal(1, statusA.Decks);
        Assert.Equal(2, statusA.Cards);
        Assert.Equal(1, statusA.StudyLogs);

        // R1: Space B sees zero records and never sees Space A's data.
        using var resB = await ownerB.GetAsync("/api/backup/status");
        Assert.Equal(HttpStatusCode.OK, resB.StatusCode);
        var statusB = await resB.Content.ReadFromJsonAsync<BackupStatusDto>(JsonOptions);
        Assert.NotNull(statusB);
        Assert.Equal(0, statusB!.TotalRecords);
        Assert.Equal(0, statusB.Cards);
    }

    [Fact]
    public async Task Ac09_BackupStatus_WithoutCookie_Returns401ProblemDetails()
    {
        using var anonymousClient = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false,
        });

        using var response = await anonymousClient.GetAsync("/api/backup/status");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private static async Task<Guid> CreateSubjectAsync(HttpClient client, string name, string colorHex)
    {
        using var res = await client.PostAsJsonAsync("/api/subjects", new { name, colorHex });
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task CreateEventAsync(HttpClient client, string title, Guid subjectId)
    {
        var start = new DateTime(2026, 12, 16, 9, 0, 0, DateTimeKind.Utc);
        using var res = await client.PostAsJsonAsync("/api/events", new
        {
            title,
            startUtc = start,
            endUtc = start.AddHours(1),
            allDay = false,
            subjectId,
            note = "Ghi chú",
        });
        res.EnsureSuccessStatusCode();
    }

    private static async Task<Guid> GetDefaultTaskListIdAsync(HttpClient client)
    {
        using var doc = JsonDocument.Parse(await client.GetStringAsync("/api/task-lists"));
        return doc.RootElement[0].GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateTaskAsync(HttpClient client, Guid listId, string title, Guid subjectId)
    {
        using var res = await client.PostAsJsonAsync("/api/tasks", new { listId, title, subjectId, priority = "High" });
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateDeckAsync(HttpClient client, string name, Guid subjectId)
    {
        using var res = await client.PostAsJsonAsync("/api/decks", new { name, subjectId });
        res.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task CreateCardAsync(HttpClient client, Guid deckId, string front, string back)
    {
        using var res = await client.PostAsJsonAsync($"/api/decks/{deckId}/cards", new { front, back });
        res.EnsureSuccessStatusCode();
    }

    private static async Task CreateStudyLogAsync(HttpClient client, Guid subjectId, Guid taskId, string sessionKey)
    {
        using var res = await client.PostAsJsonAsync("/api/studylogs", new
        {
            type = "Focus",
            minutes = 25,
            endedAtUtc = DateTime.UtcNow.AddMinutes(-5),
            sessionKey,
            subjectId,
            taskId,
        });
        res.EnsureSuccessStatusCode();
    }
}
