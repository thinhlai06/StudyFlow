using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Focus.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Integration.Tests.Subjects;

namespace StudyFlow.Integration.Tests.Focus;

public sealed class StudyLogAcceptanceTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private const string Logs = "/api/studylogs";
    private const string JanuarySummary = Logs + "/summary?from=2026-01-01&to=2026-01-31";
    private static readonly DateTime EndedAt = new(2026, 1, 4, 16, 59, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 4, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Ac01_ValidSessionReturnsCreatedAndPersistsOneRow()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var log = await RecordAsync(client, space, Payload());

        var row = Assert.Single(await RowsAsync(space));
        Assert.NotEqual(Guid.Empty, row.Id);
        Assert.Equal(row.Id, log.GetProperty("id").GetGuid());
        Assert.Equal("Focus", log.GetProperty("type").GetString());
        Assert.Equal(25, log.GetProperty("minutes").GetInt32());
        Assert.Equal(EndedAt, log.GetProperty("endedAtUtc").GetDateTime());
        Assert.Equal("focus-session", row.SessionKey);
    }

    [Fact]
    public async Task Ac02_ConcurrentAndRepeatedRequestsReturnTheSameUnchangedSession()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var requests = new[]
        {
            SendAsync(client, space, Payload(minutes: 25)),
            SendAsync(client, space, Payload(minutes: 40)),
        };
        var responses = await Task.WhenAll(requests);
        using var first = responses[0];
        using var second = responses[1];
        var created = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        var repeated = Assert.Single(responses, response => response.StatusCode == HttpStatusCode.OK);
        var original = await TestSupport.ReadJsonAsync(created);
        Assert.True(JsonElement.DeepEquals(original, await TestSupport.ReadJsonAsync(repeated)));

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var retry = await SendAsync(client, space, Payload(minutes: 55));
            Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
            Assert.True(JsonElement.DeepEquals(original, await TestSupport.ReadJsonAsync(retry)));
        }

        var row = Assert.Single(await RowsAsync(space));
        Assert.Equal(original.GetProperty("id").GetGuid(), row.Id);
        Assert.Equal(original.GetProperty("minutes").GetInt32(), row.Minutes);
    }

    [Fact]
    public async Task Ac02_ResponsesUseThePersistedTimestampWhenStorageReducesPrecision()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var payload = Payload(endedAt: EndedAt.AddTicks(123));
        var original = await RecordAsync(client, space, payload);

        using var retry = await SendAsync(client, space, payload);
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.True(JsonElement.DeepEquals(original, await TestSupport.ReadJsonAsync(retry)));
        Assert.Equal(Assert.Single(await RowsAsync(space)).EndedAtUtc, original.GetProperty("endedAtUtc").GetDateTime());
    }

    [Theory]
    [InlineData("minutes", "0")]
    [InlineData("minutes", "241")]
    [InlineData("minutes", "1.5")]
    [InlineData("type", "\"Other\"")]
    [InlineData("sessionKey", "\"short\"")]
    [InlineData("sessionKey", "\"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\"")]
    [InlineData("endedAtUtc", null)]
    [InlineData("endedAtUtc", "\"2026-04-01T12:05:01Z\"")]
    public async Task Ac03_InvalidFieldsReturnProblemDetailsAndCreateNoRow(string field, string? value)
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var payload = Payload();
        if (value is null)
        {
            payload.Remove(field);
        }
        else
        {
            payload[field] = JsonNode.Parse(value);
        }

        using var response = await SendAsync(client, space, payload);
        await AssertFieldErrorAsync(response, field);
        Assert.Empty(await RowsAsync(space));
    }

    [Fact]
    public async Task Ac03_InvalidRepeatReturnsBadRequestAndDoesNotChangeExistingRow()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var original = await RecordAsync(client, space, Payload());

        using var retry = await SendAsync(client, space, Payload(minutes: 0));
        await AssertFieldErrorAsync(retry, "minutes");

        var row = Assert.Single(await RowsAsync(space));
        Assert.Equal(original.GetProperty("id").GetGuid(), row.Id);
        Assert.Equal(25, row.Minutes);
    }

    [Fact]
    public async Task Ac04_ForeignAndMissingSubjectsGiveTheSameErrorAndTaskIdIsRejected()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var subject = (await SubjectsTestSupport.CreateAsync(client, a, "Toán")).GetProperty("id").GetGuid();

        using var foreign = await SendAsync(client, b, Payload(subjectId: subject));
        using var missing = await SendAsync(client, b, Payload(subjectId: Guid.NewGuid()));
        var foreignErrors = await AssertFieldErrorAsync(foreign, "subjectId");
        Assert.True(JsonElement.DeepEquals(foreignErrors, await AssertFieldErrorAsync(missing, "subjectId")));

        var task = Payload();
        task["taskId"] = Guid.NewGuid();
        using var rejectedTask = await SendAsync(client, b, task);
        await AssertFieldErrorAsync(rejectedTask, "taskId");
        Assert.Empty(await RowsAsync(b));
    }

    [Fact]
    public async Task Ac05_LocalMidnightAndCrossMidnightSessionsUseTheEndingDay()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        await RecordAsync(client, space, Payload("before-midnight", 5));
        await RecordAsync(client, space, Payload("at-midnight", 10, EndedAt.AddMinutes(1)));
        await RecordAsync(client, space, Payload("cross-midnight", 20, EndedAt.AddMinutes(11)));

        var summary = await SummaryAsync(client, space, JanuarySummary + "&groupBy=day");
        Assert.Equal(35, summary.GetProperty("totalMinutes").GetInt32());
        Assert.Equal([("2026-01-04", 5), ("2026-01-05", 30)], Items(summary));
    }

    [Fact]
    public async Task Ac05_OwnerTimeZoneChangesLearningDayAndHandlesDaylightSavingTime()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var utc = new DateTime(2026, 3, 8, 4, 59, 0, DateTimeKind.Utc);
        await RecordAsync(client, space, Payload("before-local-day", 5, utc));
        await RecordAsync(client, space, Payload("inside-short-day", 10, utc.AddMinutes(1)));
        await RecordAsync(client, space, Payload("after-short-day", 20, utc.AddHours(23).AddMinutes(1)));

        const string range = Logs + "/summary?from=2026-03-08&to=2026-03-08";
        Assert.Equal([("2026-03-08", 15)], Items(await SummaryAsync(client, space, range)));

        using var settings = await TestSupport.SendAsync(client, HttpMethod.Patch, "/api/settings", space,
            """{"timeZone":"America/New_York"}""");
        Assert.Equal(HttpStatusCode.OK, settings.StatusCode);
        Assert.Equal([("2026-03-08", 10)], Items(await SummaryAsync(client, space, range)));
    }

    [Fact]
    public async Task Ac06_WeekDayAndSubjectGroupsReturnOnlyKeysWithDataInOrder()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var math = (await SubjectsTestSupport.CreateAsync(client, space, "Toán")).GetProperty("id").GetGuid();
        var literature = (await SubjectsTestSupport.CreateAsync(client, space, "Văn")).GetProperty("id").GetGuid();
        await RecordAsync(client, space, Payload("later-session", 9, EndedAt.AddDays(8), literature));
        await RecordAsync(client, space, Payload("monday-session", 40, EndedAt.AddMinutes(1), math));
        await RecordAsync(client, space, Payload("sunday-session", 20));

        var byDay = await SummaryAsync(client, space, JanuarySummary);
        Assert.Equal("day", byDay.GetProperty("groupBy").GetString());
        Assert.Equal([("2026-01-04", 20), ("2026-01-05", 40), ("2026-01-12", 9)], Items(byDay));

        var byWeek = await SummaryAsync(client, space, JanuarySummary + "&groupBy=week");
        Assert.Equal([("2025-12-29", 20), ("2026-01-05", 40), ("2026-01-12", 9)], Items(byWeek));

        var bySubject = await SummaryAsync(client, space, JanuarySummary + "&groupBy=subject");
        Assert.Equal([(math.ToString("D"), 40), ("", 20), (literature.ToString("D"), 9)], Items(bySubject));
    }

    [Theory]
    [InlineData("from=2026-01-02&to=2026-01-01")]
    [InlineData("from=2025-01-01&to=2026-02-05")]
    [InlineData("from=2026-01-01")]
    [InlineData("to=2026-01-02")]
    [InlineData("from=01%2F02%2F2026&to=2026-01-03")]
    [InlineData("from=2026-01-01&to=2026-02-30")]
    public async Task Ac07_InvalidSummaryRangeReturnsBadRequest(string query)
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, $"{Logs}/summary?{query}", space);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Ac07_ExactlyFourHundredInclusiveDaysAreAllowed()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var summary = await SummaryAsync(client, space, Logs + "/summary?from=2025-01-01&to=2026-02-04");
        Assert.Empty(Items(summary));
    }

    [Fact]
    public async Task Ac08_SpacesCannotReadEachOtherAndCanReuseSessionKeys()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var first = await RecordAsync(client, a, Payload());

        var summary = await SummaryAsync(client, b, JanuarySummary);
        Assert.Empty(Items(summary));
        Assert.Equal(0, summary.GetProperty("totalMinutes").GetInt32());

        using var portFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddScoped<ICurrentOwner>(_ => new FixedOwner(SubjectsTestSupport.OwnerIdOf(b)))));
        using var scope = portFactory.Services.CreateScope();
        var port = scope.ServiceProvider.GetRequiredService<IStudyLogService>();
        var day = new DateOnly(2026, 1, 4);
        Assert.Empty(await port.GetMinutesByDayAsync(day, day, CancellationToken.None));
        Assert.Empty((await port.GetSummaryAsync(day, day, StudyGroupBy.Day, CancellationToken.None)).Items);

        var second = await RecordAsync(client, b, Payload(minutes: 35));
        Assert.NotEqual(first.GetProperty("id").GetGuid(), second.GetProperty("id").GetGuid());
        Assert.Equal(25, Assert.Single(await RowsAsync(a)).Minutes);
        Assert.Equal(35, Assert.Single(await RowsAsync(b)).Minutes);
    }

    [Fact]
    public async Task Ac09_DeletingSubjectKeepsTheSessionAndMovesItToTheUnassignedGroup()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var subject = (await SubjectsTestSupport.CreateAsync(client, space, "Toán")).GetProperty("id").GetGuid();
        var original = await RecordAsync(client, space, Payload(subjectId: subject));
        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{subject}", space);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var row = Assert.Single(await RowsAsync(space));
        Assert.Equal(original.GetProperty("id").GetGuid(), row.Id);
        Assert.Null(row.SubjectId);
        var summary = await SummaryAsync(client, space, JanuarySummary + "&groupBy=subject");
        Assert.Equal([("", 25)], Items(summary));
        Assert.Equal(25, summary.GetProperty("totalMinutes").GetInt32());
    }

    [Fact]
    public async Task Ac10_SubjectsPageReceivesMinutesFromRecordedSessions()
    {
        using var factory = CreateFactory();
        using var client = TestSupport.NewClient(factory);
        var space = await TestSupport.OpenNewSpaceAsync(client);
        var subject = (await SubjectsTestSupport.CreateAsync(client, space, "Toán")).GetProperty("id").GetGuid();
        await RecordAsync(client, space, Payload("focus-math", 25, subjectId: subject));
        var review = Payload("review-math", 60, subjectId: subject);
        review["type"] = "Review";
        await RecordAsync(client, space, review);
        await RecordAsync(client, space, Payload("unassigned", 10));

        var row = Assert.Single((await SubjectsTestSupport.ListAsync(client, space)).EnumerateArray());
        Assert.Equal(subject, row.GetProperty("id").GetGuid());
        Assert.Equal(85, row.GetProperty("studyMinutes").GetInt32());
        using var page = await TestSupport.SendAsync(client, HttpMethod.Get, "/mon-hoc", space);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains("data-sf-minutes", await page.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    private WebApplicationFactory<Program> CreateFactory() =>
        new StudyFlowWebFactory(db.ConnectionString).WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddSingleton<IClock, FixedClock>()));

    private static JsonObject Payload(string key = "focus-session", int minutes = 25, DateTime? endedAt = null, Guid? subjectId = null) =>
        new()
        {
            ["type"] = "Focus",
            ["minutes"] = minutes,
            ["endedAtUtc"] = endedAt ?? EndedAt,
            ["sessionKey"] = key,
            ["subjectId"] = subjectId,
        };

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string space, JsonObject payload) =>
        TestSupport.SendAsync(client, HttpMethod.Post, Logs, space, payload.ToJsonString());

    private static async Task<JsonElement> RecordAsync(HttpClient client, string space, JsonObject payload)
    {
        using var response = await SendAsync(client, space, payload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    private static async Task<JsonElement> SummaryAsync(HttpClient client, string space, string url)
    {
        using var response = await TestSupport.SendAsync(client, HttpMethod.Get, url, space);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await TestSupport.ReadJsonAsync(response);
    }

    private static async Task<JsonElement> AssertFieldErrorAsync(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await TestSupport.ReadJsonAsync(response)).GetProperty("errors");
        Assert.True(errors.TryGetProperty(field, out var messages), errors.GetRawText());
        return messages;
    }

    private static (string? Key, int Minutes)[] Items(JsonElement summary) =>
        [.. summary.GetProperty("items").EnumerateArray()
            .Select(item => (item.GetProperty("key").GetString(), item.GetProperty("minutes").GetInt32()))];

    private async Task<List<StudyLog>> RowsAsync(string space)
    {
        await using var context = db.CreateContext(SubjectsTestSupport.OwnerIdOf(space));
        return await context.Set<StudyLog>().AsNoTracking().ToListAsync();
    }

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => Now;
    }

    private sealed class FixedOwner(Guid id) : ICurrentOwner
    {
        public Guid OwnerId => id;
    }
}
