using System.Net;
using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Integration.Tests.Subjects;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-21 AC 5, 10: xoa bo keo theo Cards va ReviewLogs, giu nguyen StudyLogs; xoa mon giu bo voi SubjectId = NULL.</summary>
public sealed class DeckDeleteBehaviorTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task DeletingDeck_CascadesToCardsAndReviewLogs_AndKeepsStudyLogs()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);

        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS")).GetProperty("id").GetGuid();
        Guid cardId;
        Guid reviewLogId;
        Guid studyLogId;

        await using (var seed = db.CreateContext(owner))
        {
            var card = new Card(deckId, "ubiquitous", "khắp nơi", DateTime.UtcNow);
            seed.Set<Card>().Add(card);
            await seed.SaveChangesAsync();
            cardId = card.Id;

            var reviewLog = new ReviewLog(cardId, ReviewGrade.Good, DateTime.UtcNow, 0, 1);
            var studyLog = new StudyLog(StudyLogType.Review, 15, DateTime.UtcNow, Guid.NewGuid().ToString("N"));
            seed.Set<ReviewLog>().Add(reviewLog);
            seed.Set<StudyLog>().Add(studyLog);
            await seed.SaveChangesAsync();
            reviewLogId = reviewLog.Id;
            studyLogId = studyLog.Id;
        }

        using var delete = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/decks/{deckId}", cookie);
        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}", cookie);
        using var deleteAgain = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/decks/{deckId}", cookie);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);

        await using var check = db.CreateContext(owner);
        Assert.False(await check.Set<Deck>().AnyAsync(d => d.Id == deckId));
        Assert.False(await check.Set<Card>().AnyAsync(c => c.Id == cardId));
        Assert.False(await check.Set<ReviewLog>().AnyAsync(r => r.Id == reviewLogId));
        Assert.True(await check.Set<StudyLog>().AnyAsync(s => s.Id == studyLogId));
    }

    [Fact]
    public async Task DeletingSubject_KeepsDeckWithNullSubjectId()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var subjectId = (await SubjectsTestSupport.CreateAsync(client, cookie, "Vật lý")).GetProperty("id").GetGuid();
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Cơ học", subjectId: subjectId)).GetProperty("id").GetGuid();

        using var deleteSubject = await TestSupport.SendAsync(client, HttpMethod.Delete, $"/api/subjects/{subjectId}", cookie);
        Assert.Equal(HttpStatusCode.NoContent, deleteSubject.StatusCode);

        using var getDeck = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, getDeck.StatusCode);
        var deck = await TestSupport.ReadJsonAsync(getDeck);
        Assert.Equal("Cơ học", deck.GetProperty("name").GetString());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, deck.GetProperty("subjectId").ValueKind);
    }
}
