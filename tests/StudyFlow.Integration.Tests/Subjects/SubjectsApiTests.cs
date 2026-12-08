using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Integration.Tests.Subjects;

/// <summary>US-04: hop dong API /api/subjects (docs/api/paths/subjects.yaml): ma trang thai, Location, ProblemDetails, so lieu.</summary>
public sealed class SubjectsApiTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task NewSpace_ListsNoSubjects()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        var list = await SubjectsTestSupport.ListAsync(client, cookie);

        Assert.Equal(0, list.GetArrayLength());
    }

    [Fact]
    public async Task Create_Returns201WithLocationAndTheSubject()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var response = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/subjects", cookie, SubjectsTestSupport.Json("  Vật   lý ", "#db2777"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await TestSupport.ReadJsonAsync(response);
        var id = json.GetProperty("id").GetGuid();
        Assert.Equal($"/api/subjects/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Vật lý", json.GetProperty("name").GetString());
        Assert.Equal("#DB2777", json.GetProperty("colorHex").GetString());
        Assert.Equal(0, json.GetProperty("taskCount").GetInt32());
        Assert.Equal(0, json.GetProperty("cardCount").GetInt32());
        Assert.Equal(0, json.GetProperty("studyMinutes").GetInt32());

        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, response.Headers.Location!.ToString(), cookie);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(id, (await TestSupport.ReadJsonAsync(get)).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task List_IsSortedByVietnameseName_AfterRoundTrippingThroughTheDatabase()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        foreach (var name in new[] { "Toán", "Hóa", "Địa lý", "Anh" })
        {
            await SubjectsTestSupport.CreateAsync(client, cookie, name);
        }

        var list = await SubjectsTestSupport.ListAsync(client, cookie);

        Assert.Equal(
            ["Anh", "Địa lý", "Hóa", "Toán"],
            list.EnumerateArray().Select(s => s.GetProperty("name").GetString()));
    }

    [Theory]
    [InlineData("", "#2563EB", "name")]
    [InlineData("   ", "#2563EB", "name")]
    [InlineData("Toán", "#000000", "colorHex")]
    [InlineData("Toán", "", "colorHex")]
    public async Task InvalidInput_Returns400WithTheFieldKey(string name, string color, string field)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var response = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/subjects", cookie, SubjectsTestSupport.Json(name, color));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var json = await TestSupport.ReadJsonAsync(response);
        Assert.True(json.GetProperty("errors").TryGetProperty(field, out _), $"thieu loi o '{field}'");
        Assert.Equal(0, (await SubjectsTestSupport.ListAsync(client, cookie)).GetArrayLength());
    }

    [Fact]
    public async Task NameOf101Characters_Returns400_And100IsAccepted()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var tooLong = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/subjects", cookie, SubjectsTestSupport.Json(new string('a', 101), "#2563EB"));
        using var exact = await TestSupport.SendAsync(
            client, HttpMethod.Post, "/api/subjects", cookie, SubjectsTestSupport.Json(new string('b', 100), "#2563EB"));

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(HttpStatusCode.Created, exact.StatusCode);
    }

    [Theory]
    [InlineData("toán")]
    [InlineData(" Toán ")]
    [InlineData("TOÁN")]
    public async Task DuplicateName_Returns409_ButAnUnaccentedNameIsAllowed(string duplicate)
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        await SubjectsTestSupport.CreateAsync(client, cookie, "Toán");

        using var conflict = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/subjects", cookie, SubjectsTestSupport.Json(duplicate, "#059669"));

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Equal("application/problem+json", conflict.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Môn này đã có.", (await TestSupport.ReadJsonAsync(conflict)).GetProperty("detail").GetString());

        await SubjectsTestSupport.CreateAsync(client, cookie, "Toan");
        Assert.Equal(2, (await SubjectsTestSupport.ListAsync(client, cookie)).GetArrayLength());
    }

    [Fact]
    public async Task Update_ChangesNameAndColor_AndKeepingItsOwnNameIsFine()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var toan = await SubjectsTestSupport.CreateAsync(client, cookie, "Toán");
        var id = toan.GetProperty("id").GetGuid();
        await SubjectsTestSupport.CreateAsync(client, cookie, "Văn", "#059669");

        using var sameName = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/subjects/{id}", cookie, SubjectsTestSupport.Json("Toán", "#7C3AED"));
        using var renamed = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/subjects/{id}", cookie, SubjectsTestSupport.Json("Đại số", "#7C3AED"));
        using var clash = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/subjects/{id}", cookie, SubjectsTestSupport.Json("văn", "#7C3AED"));

        Assert.Equal(HttpStatusCode.OK, sameName.StatusCode);
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        var json = await TestSupport.ReadJsonAsync(renamed);
        Assert.Equal("Đại số", json.GetProperty("name").GetString());
        Assert.Equal("#7C3AED", json.GetProperty("colorHex").GetString());
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
    }

    [Fact]
    public async Task Update_WithInvalidBody_Returns400_AndUnknownIdReturns404()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var id = (await SubjectsTestSupport.CreateAsync(client, cookie, "Toán")).GetProperty("id").GetGuid();

        using var invalid = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/subjects/{id}", cookie, SubjectsTestSupport.Json("", "#2563EB"));
        using var missing = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/subjects/{Guid.NewGuid()}", cookie, SubjectsTestSupport.Json("Văn", "#2563EB"));

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Delete_Returns204_ThenTheSubjectIsGone()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var id = (await SubjectsTestSupport.CreateAsync(client, cookie, "Toán")).GetProperty("id").GetGuid();

        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{id}", cookie);
        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/subjects/{id}", cookie);
        using var again = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{id}", cookie);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [Fact]
    public async Task OwnerIdInTheBody_IsIgnored()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);

        var body = $"{{\"name\":\"Toán\",\"colorHex\":\"#2563EB\",\"ownerId\":\"{SubjectsTestSupport.OwnerIdOf(b)}\"}}";
        using var created = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/subjects", a, body);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(1, (await SubjectsTestSupport.ListAsync(client, a)).GetArrayLength());
        Assert.Equal(0, (await SubjectsTestSupport.ListAsync(client, b)).GetArrayLength());
    }

    [Fact]
    public async Task WithoutACookie_TheApiAnswers401()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);

        using var response = await client.GetAsync("/api/subjects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Counts_ComeFromEverySubjectUsageSource()
    {
        using var baseFactory = new StudyFlowWebFactory(db.ConnectionString);
        var ids = new Dictionary<string, Guid>();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddScoped<ISubjectUsageSource>(_ => new StubUsageSource(SubjectUsageKind.Tasks, () => new Dictionary<Guid, int> { [ids["Toán"]] = 12 }));
            services.AddScoped<ISubjectUsageSource>(_ => new StubUsageSource(SubjectUsageKind.Cards, () => new Dictionary<Guid, int> { [ids["Toán"]] = 3, [ids["Văn"]] = 40 }));
            services.AddScoped<ISubjectUsageSource>(_ => new StubUsageSource(SubjectUsageKind.StudyMinutes, () => new Dictionary<Guid, int> { [ids["Văn"]] = 85 }));
        }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        ids["Toán"] = (await SubjectsTestSupport.CreateAsync(client, cookie, "Toán")).GetProperty("id").GetGuid();
        ids["Văn"] = (await SubjectsTestSupport.CreateAsync(client, cookie, "Văn")).GetProperty("id").GetGuid();

        var list = await SubjectsTestSupport.ListAsync(client, cookie);

        var toan = list.EnumerateArray().Single(s => s.GetProperty("name").GetString() == "Toán");
        var van = list.EnumerateArray().Single(s => s.GetProperty("name").GetString() == "Văn");
        Assert.Equal((12, 3, 0), (toan.GetProperty("taskCount").GetInt32(), toan.GetProperty("cardCount").GetInt32(), toan.GetProperty("studyMinutes").GetInt32()));
        Assert.Equal((0, 40, 85), (van.GetProperty("taskCount").GetInt32(), van.GetProperty("cardCount").GetInt32(), van.GetProperty("studyMinutes").GetInt32()));
    }
}
