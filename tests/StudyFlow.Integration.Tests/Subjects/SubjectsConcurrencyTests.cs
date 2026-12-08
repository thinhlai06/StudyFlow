using System.Net;

namespace StudyFlow.Integration.Tests.Subjects;

/// <summary>US-04: hai request cung ten cung luc, kiem Application bi qua mat thi chi muc UNIQUE chan; ket qua 201 va 409, khong bao gio 500.</summary>
public sealed class SubjectsConcurrencyTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task TwoSimultaneousCreatesOfTheSameName_GiveOne201AndOne409()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        for (var round = 0; round < 5; round++)
        {
            var name = $"Môn đua {round}";
            using var gate = new ManualResetEventSlim(false);
            var tasks = Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
            {
                gate.Wait();
                using var response = await TestSupport.SendAsync(
                    client, HttpMethod.Post, "/api/subjects", cookie, SubjectsTestSupport.Json(name, "#2563EB"));
                return response.StatusCode;
            })).ToList();
            gate.Set();

            var statuses = (await Task.WhenAll(tasks)).Order().ToList();

            Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], statuses);
        }

        var list = await SubjectsTestSupport.ListAsync(client, cookie);
        Assert.Equal(5, list.GetArrayLength());
    }
}
