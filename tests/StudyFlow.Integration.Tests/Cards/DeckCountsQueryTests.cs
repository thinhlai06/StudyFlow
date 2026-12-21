using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.SharedKernel;
using StudyFlow.Integration.Tests.Subjects;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-21 AC 6, 7, 10, 11: so lieu SQL gom nhom khop voi DeckCounts.From, bien ngay hoc Asia/Ho_Chi_Minh, va dem the theo mon.</summary>
public sealed class DeckCountsQueryTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task GroupedCountsQuery_MatchesDomainDeckCountsFrom_IncludingBoundariesAndTimezone()
    {
        // 2026-12-09T10:00:00Z = 17:00 gio VN ngay 09/12; moc ngay ke tiep = 2026-12-09T17:00:00Z (00:00 ngay 10/12 VN).
        var fixedNowUtc = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var nextDayStartUtc = new LearningDay(LearningDay.From(fixedNowUtc, zone).Date.AddDays(1)).StartUtc(zone);

        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);

        var ac6Id = (await CardsTestSupport.CreateDeckAsync(client, cookie, "AC6 Bộ thẻ")).GetProperty("id").GetGuid();
        var ac7Id = (await CardsTestSupport.CreateDeckAsync(client, cookie, "AC7 Biên ngày")).GetProperty("id").GetGuid();
        var emptyId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Bộ trống")).GetProperty("id").GetGuid();

        var ac6Snapshots = new List<CardCountSnapshot>();
        var ac7Snapshots = new List<CardCountSnapshot>();

        await using (var seed = db.CreateContext(owner, fixedNowUtc))
        {
            void AddCard(Guid deckId, CardState state, int intervalDays, DateTime dueAt, List<CardCountSnapshot> log)
            {
                var card = new Card(deckId, $"Q{log.Count}", $"A{log.Count}", dueAt);
                seed.Set<Card>().Add(card);
                seed.Entry(card).Property(c => c.State).CurrentValue = state;
                seed.Entry(card).Property(c => c.IntervalDays).CurrentValue = intervalDays;
                log.Add(new CardCountSnapshot(state, intervalDays, dueAt));
            }

            // AC 6: 10 Moi, 5 khoang hen 6 ngay (2 den han), 3 khoang hen 30 ngay (1 den han).
            for (var i = 0; i < 10; i++)
            {
                AddCard(ac6Id, CardState.New, 0, nextDayStartUtc.AddDays(-2), ac6Snapshots);
            }

            AddCard(ac6Id, CardState.Learning, 6, nextDayStartUtc.AddHours(-3), ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 6, nextDayStartUtc.AddMinutes(-1), ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 6, nextDayStartUtc, ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 6, nextDayStartUtc.AddDays(3), ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 6, nextDayStartUtc.AddDays(6), ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 30, nextDayStartUtc.AddDays(-1), ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 30, nextDayStartUtc.AddDays(10), ac6Snapshots);
            AddCard(ac6Id, CardState.Review, 30, nextDayStartUtc.AddDays(29), ac6Snapshots);

            // AC 7 + bien 20/21 ngay: 23:30 va 23:59:59 VN hom nay den han; 00:00:00 va 00:30:00 VN ngay mai khong den han.
            AddCard(ac7Id, CardState.Review, 20, new DateTime(2026, 12, 9, 16, 30, 0, DateTimeKind.Utc), ac7Snapshots);
            AddCard(ac7Id, CardState.Learning, 5, new DateTime(2026, 12, 9, 16, 59, 59, DateTimeKind.Utc), ac7Snapshots);
            AddCard(ac7Id, CardState.Review, 21, new DateTime(2026, 12, 9, 17, 0, 0, DateTimeKind.Utc), ac7Snapshots);
            AddCard(ac7Id, CardState.Review, 21, new DateTime(2026, 12, 9, 17, 30, 0, DateTimeKind.Utc), ac7Snapshots);

            await seed.SaveChangesAsync();
        }

        var list = await CardsTestSupport.ListDecksAsync(client, cookie);
        var byId = list.EnumerateArray().ToDictionary(d => d.GetProperty("id").GetGuid());

        var expectedAc6 = DeckCounts.From(ac6Snapshots, nextDayStartUtc);
        Assert.Equal((10, 5, 3, 3), (expectedAc6.New, expectedAc6.Learning, expectedAc6.Mature, expectedAc6.Due));
        AssertCountsMatch(expectedAc6, byId[ac6Id].GetProperty("counts"));
        AssertTodayQueueMatch(new DeckTodayCounts(10, 1, 2), byId[ac6Id].GetProperty("todayQueue"));

        var expectedAc7 = DeckCounts.From(ac7Snapshots, nextDayStartUtc);
        Assert.Equal((0, 2, 2, 2), (expectedAc7.New, expectedAc7.Learning, expectedAc7.Mature, expectedAc7.Due));
        AssertCountsMatch(expectedAc7, byId[ac7Id].GetProperty("counts"));
        AssertTodayQueueMatch(new DeckTodayCounts(0, 1, 1), byId[ac7Id].GetProperty("todayQueue"));

        AssertCountsMatch(DeckCounts.Empty, byId[emptyId].GetProperty("counts"));
        AssertTodayQueueMatch(DeckTodayCounts.Empty, byId[emptyId].GetProperty("todayQueue"));
    }

    [Fact]
    public async Task TodayQueue_RespectsDailyLimitsAfterTodayReviews()
    {
        var fixedNowUtc = new DateTime(2026, 12, 9, 10, 0, 0, DateTimeKind.Utc);
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        var nextDayStartUtc = new LearningDay(LearningDay.From(fixedNowUtc, zone).Date.AddDays(1)).StartUtc(zone);

        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            {
                services.RemoveAll<IClock>();
                services.AddSingleton<IClock>(new FixedClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);

        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Han muc hom nay", newPerDay: 2, reviewPerDay: 2))
            .GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(owner, fixedNowUtc))
        {
            var studiedNew = new Card(deckId, "StudiedNew", "A", nextDayStartUtc.AddDays(1));
            var newCard1 = new Card(deckId, "New1", "A", fixedNowUtc);
            var newCard2 = new Card(deckId, "New2", "A", fixedNowUtc);
            var learnDue = new Card(deckId, "LearnDue", "A", nextDayStartUtc.AddHours(-1));
            var reviewDue1 = new Card(deckId, "RevDue1", "A", nextDayStartUtc.AddHours(-2));
            var reviewDue2 = new Card(deckId, "RevDue2", "A", nextDayStartUtc.AddHours(-3));
            seed.Set<Card>().AddRange(studiedNew, newCard1, newCard2, learnDue, reviewDue1, reviewDue2);

            seed.Entry(studiedNew).Property(c => c.State).CurrentValue = CardState.Review;
            seed.Entry(studiedNew).Property(c => c.IntervalDays).CurrentValue = 1;
            seed.Entry(learnDue).Property(c => c.State).CurrentValue = CardState.Learning;
            seed.Entry(learnDue).Property(c => c.IntervalDays).CurrentValue = 1;
            seed.Entry(reviewDue1).Property(c => c.State).CurrentValue = CardState.Review;
            seed.Entry(reviewDue1).Property(c => c.IntervalDays).CurrentValue = 6;
            seed.Entry(reviewDue2).Property(c => c.State).CurrentValue = CardState.Review;
            seed.Entry(reviewDue2).Property(c => c.IntervalDays).CurrentValue = 15;

            // Da hoc 1 the moi hom nay -> con 1 New; 0 review hom nay -> con 2 review (1 Learn + 1 Due).
            seed.Set<ReviewLog>().Add(new ReviewLog(studiedNew.Id, ReviewGrade.Good, fixedNowUtc.AddMinutes(-10), 0, 1));
            await seed.SaveChangesAsync();
        }

        var list = await CardsTestSupport.ListDecksAsync(client, cookie);
        var deck = Assert.Single(list.EnumerateArray());
        AssertTodayQueueMatch(new DeckTodayCounts(New: 1, Learn: 1, Due: 1), deck.GetProperty("todayQueue"));

        // Hang doi thuc te khi reviewPerDay bi cat van uu tien Learning truoc Review cu hon (khop todayQueue).
        using var queueRes = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        var queueJson = await TestSupport.ReadJsonAsync(queueRes);
        var firstCard = queueJson.GetProperty("cards").EnumerateArray().First();
        Assert.Equal("LearnDue", firstCard.GetProperty("front").GetString());
    }

    [Fact]
    public async Task SubjectsApi_SumsCardsAcrossAllDecksOfEachSubject()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);

        var mathId = (await SubjectsTestSupport.CreateAsync(client, cookie, "Toán")).GetProperty("id").GetGuid();
        var bioId = (await SubjectsTestSupport.CreateAsync(client, cookie, "Sinh")).GetProperty("id").GetGuid();
        var deckMath1 = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Đại số", subjectId: mathId)).GetProperty("id").GetGuid();
        var deckMath2 = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Hình học", subjectId: mathId)).GetProperty("id").GetGuid();
        var deckNone = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Chung")).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(owner))
        {
            seed.Set<Card>().AddRange(
                new Card(deckMath1, "M1", "1", DateTime.UtcNow),
                new Card(deckMath1, "M2", "2", DateTime.UtcNow),
                new Card(deckMath2, "G1", "1", DateTime.UtcNow),
                new Card(deckMath2, "G2", "2", DateTime.UtcNow),
                new Card(deckMath2, "G3", "3", DateTime.UtcNow),
                new Card(deckNone, "N1", "1", DateTime.UtcNow));
            await seed.SaveChangesAsync();
        }

        var subjects = await SubjectsTestSupport.ListAsync(client, cookie);
        var byName = subjects.EnumerateArray().ToDictionary(s => s.GetProperty("name").GetString()!);

        Assert.Equal(5, byName["Toán"].GetProperty("cardCount").GetInt32());
        Assert.Equal(0, byName["Sinh"].GetProperty("cardCount").GetInt32());
    }

    private static void AssertCountsMatch(DeckCounts expected, System.Text.Json.JsonElement actual)
    {
        Assert.Equal(expected.New, actual.GetProperty("new").GetInt32());
        Assert.Equal(expected.Learning, actual.GetProperty("learning").GetInt32());
        Assert.Equal(expected.Mature, actual.GetProperty("mature").GetInt32());
        Assert.Equal(expected.Due, actual.GetProperty("due").GetInt32());
    }

    private static void AssertTodayQueueMatch(DeckTodayCounts expected, System.Text.Json.JsonElement actual)
    {
        Assert.Equal(expected.New, actual.GetProperty("new").GetInt32());
        Assert.Equal(expected.Learn, actual.GetProperty("learn").GetInt32());
        Assert.Equal(expected.Due, actual.GetProperty("due").GetInt32());
    }

    private sealed class FixedClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow => utcNow;
    }
}
