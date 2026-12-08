using System.Net;
using Microsoft.Extensions.DependencyInjection;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Integration.Tests.Subjects;

/// <summary>US-04 AC 9 (R1): hai khong gian an danh tach biet hoan toan, ke ca qua port ISubjectLookup.</summary>
public sealed class SubjectsTwoSpacesTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task SpaceB_CannotSeeReadUpdateOrDeleteSpaceAsSubject()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var id = (await SubjectsTestSupport.CreateAsync(client, a, "Toán")).GetProperty("id").GetGuid();

        Assert.Equal(0, (await SubjectsTestSupport.ListAsync(client, b)).GetArrayLength());
        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/subjects/{id}", b);
        using var put = await TestSupport.SendAsync(client, HttpMethod.Put, $"/api/subjects/{id}", b, SubjectsTestSupport.Json("Hack", "#DC2626"));
        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{id}", b);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

        // Cua A van nguyen ven.
        var aList = await SubjectsTestSupport.ListAsync(client, a);
        var only = Assert.Single(aList.EnumerateArray());
        Assert.Equal("Toán", only.GetProperty("name").GetString());
        Assert.Equal("#2563EB", only.GetProperty("colorHex").GetString());
    }

    [Fact]
    public async Task SpaceB_CanCreateTheSameNameAsSpaceA()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        await SubjectsTestSupport.CreateAsync(client, a, "Toán", "#2563EB");

        var inB = await SubjectsTestSupport.CreateAsync(client, b, "Toán", "#059669");

        Assert.Equal("#059669", inB.GetProperty("colorHex").GetString());
        Assert.Equal(1, (await SubjectsTestSupport.ListAsync(client, a)).GetArrayLength());
        Assert.Equal(1, (await SubjectsTestSupport.ListAsync(client, b)).GetArrayLength());
    }

    [Fact]
    public async Task SubjectLookup_ExistsAsync_IsFalseForAnotherSpacesSubject()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var a = await TestSupport.OpenNewSpaceAsync(client);
        var b = await TestSupport.OpenNewSpaceAsync(client);
        var idInA = (await SubjectsTestSupport.CreateAsync(client, a, "Toán")).GetProperty("id").GetGuid();

        // Host thu hai chi de goi port truc tiep: ICurrentOwner do test dat, khong qua cookie.
        var current = new MutableOwner();
        using var lookupFactory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddScoped<ICurrentOwner>(_ => current)));

        current.OwnerId = SubjectsTestSupport.OwnerIdOf(a);
        using (var scope = lookupFactory.Services.CreateScope())
        {
            var lookup = scope.ServiceProvider.GetRequiredService<ISubjectLookup>();
            Assert.True(await lookup.ExistsAsync(idInA, CancellationToken.None));
            var many = await lookup.GetManyAsync([idInA, Guid.NewGuid()], CancellationToken.None);
            var found = Assert.Single(many);
            Assert.Equal(new SubjectRef(idInA, "Toán", "#2563EB"), found.Value);
        }

        current.OwnerId = SubjectsTestSupport.OwnerIdOf(b);
        using (var scope = lookupFactory.Services.CreateScope())
        {
            var lookup = scope.ServiceProvider.GetRequiredService<ISubjectLookup>();
            Assert.False(await lookup.ExistsAsync(idInA, CancellationToken.None));
            Assert.Empty(await lookup.GetManyAsync([idInA], CancellationToken.None));
        }
    }

    [Fact]
    public async Task SubjectLookup_GetManyAsync_WithNoIds_ReturnsEmpty()
    {
        var current = new MutableOwner { OwnerId = Guid.NewGuid() };
        using var lookupFactory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services => services.AddScoped<ICurrentOwner>(_ => current)));

        using var scope = lookupFactory.Services.CreateScope();
        var lookup = scope.ServiceProvider.GetRequiredService<ISubjectLookup>();

        Assert.Empty(await lookup.GetManyAsync([], CancellationToken.None));
    }

    private sealed class MutableOwner : ICurrentOwner
    {
        public Guid OwnerId { get; set; }
    }
}
