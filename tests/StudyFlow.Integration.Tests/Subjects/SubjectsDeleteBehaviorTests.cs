using System.Net;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Integration.Tests.Subjects;

/// <summary>US-04 AC 8: xoa mon dua SubjectId ve NULL o cac bang khac; StudyLog khong bao gio bi xoa (R4).</summary>
public sealed class SubjectsDeleteBehaviorTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task DeletingASubject_KeepsDeckAndStudyLog_WithSubjectIdNull()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = SubjectsTestSupport.OwnerIdOf(cookie);
        var subjectId = (await SubjectsTestSupport.CreateAsync(client, cookie, "Toán")).GetProperty("id").GetGuid();

        Guid deckId;
        Guid logId;
        await using (var seed = db.CreateContext(owner))
        {
            var deck = new Deck("Công thức");
            var log = new StudyLog(StudyLogType.Focus, 25, DateTime.UtcNow, Guid.NewGuid().ToString("N"));
            seed.Set<Deck>().Add(deck);
            seed.Set<StudyLog>().Add(log);
            seed.Entry(deck).Property(d => d.SubjectId).CurrentValue = subjectId;
            seed.Entry(log).Property(l => l.SubjectId).CurrentValue = subjectId;
            await seed.SaveChangesAsync();
            deckId = deck.Id;
            logId = log.Id;
        }

        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{subjectId}", cookie);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        await using var check = db.CreateContext(owner);
        var deckAfter = await check.Set<Deck>().SingleAsync(d => d.Id == deckId);
        var logAfter = await check.Set<StudyLog>().SingleAsync(l => l.Id == logId);
        Assert.Null(deckAfter.SubjectId);
        Assert.Null(logAfter.SubjectId);
        Assert.Equal("Công thức", deckAfter.Name);
        Assert.Equal(25, logAfter.Minutes);
    }
}
