using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>
/// US-24b AC 1, 5, 6, 8, 10, 11, 12: hop dong API /api/review/*, trang /the/{id}/on, /the/on,
/// widget DueCards tren /, han muc qua ngay qua IClock, StudyLog khong ghi doi va co lap hai khong gian (R1).
/// </summary>
public sealed class ReviewSessionTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    private static string AnswerJson(Guid cardId, int grade) =>
        JsonSerializer.Serialize(new { cardId, grade });

    private static string SessionJson(string sessionKey, int minutes, int cardsReviewed, Guid? deckId) =>
        JsonSerializer.Serialize(new { sessionKey, minutes, cardsReviewed, deckId });

    [Fact]
    public async Task QueueRequiresDeckId_AndReviewPageHidesSidebar_AndJsUsesSafeDomOnly()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS")).GetProperty("id").GetGuid();

        using var missingDeckId = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/review/queue", cookie);
        Assert.Equal(HttpStatusCode.BadRequest, missingDeckId.StatusCode);

        using var page = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}/on", cookie);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<aside", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<svg", html, StringComparison.OrdinalIgnoreCase);

        var headEnd = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
        var cssPos = html.IndexOf("/cards/cards.css?v=", StringComparison.Ordinal);
        Assert.True(cssPos > 0 && cssPos < headEnd, "cards.css phai duoc nap trong <head>");

        Assert.Contains("id=\"sf-review\"", html, StringComparison.Ordinal);
        Assert.Contains("Thoát phiên ôn", html, StringComparison.Ordinal);
        Assert.Contains("role=\"progressbar\"", html, StringComparison.Ordinal);
        Assert.Contains("data-sf-card-surface", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-sf-card-surface aria-live=\"polite\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-live\"", html, StringComparison.Ordinal);
        Assert.Contains("Mặt trước · Bấm thẻ hoặc nhấn Space", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-requeue-badge\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-undo\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-undo-btn\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-done-stats\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-next-deck\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-action-error\"", html, StringComparison.Ordinal);
        Assert.Contains("id=\"sf-review-session-error\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("d-flex align-items-center justify-content-between gap-3 sf-review-inline-error", html, StringComparison.Ordinal);
        Assert.DoesNotContain("d-flex align-items-center justify-content-between gap-3 text-start sf-review-inline-error", html, StringComparison.Ordinal);
        Assert.Contains("Học lại", html, StringComparison.Ordinal);
        Assert.Contains("Khó", html, StringComparison.Ordinal);
        Assert.Contains("Tốt", html, StringComparison.Ordinal);
        Assert.Contains("Dễ", html, StringComparison.Ordinal);
        Assert.DoesNotContain("sf-grade-en", html, StringComparison.Ordinal);
        Assert.Contains("/cards/card-text.js", html, StringComparison.Ordinal);
        Assert.Contains("/cards/review.js", html, StringComparison.Ordinal);

        using var jsResponse = await client.GetAsync("/cards/review.js");
        Assert.Equal(HttpStatusCode.OK, jsResponse.StatusCode);
        var js = await jsResponse.Content.ReadAsStringAsync();
        Assert.Contains("renderCardText", js, StringComparison.Ordinal);
        Assert.Contains("data-sf-state-kind", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.Contains("keepalive", js, StringComparison.Ordinal);
        Assert.Contains("sendBeacon", js, StringComparison.Ordinal);
        Assert.Contains("window.location.assign", js, StringComparison.Ordinal);
        Assert.Contains("sf-review-undo", js, StringComparison.Ordinal);
        Assert.Contains("Sẽ hỏi lại ở cuối phiên", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnswerCard_UpdatesSm2ColumnsAndWritesOneReviewLog()
    {
        var fixedNowUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new MutableClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Vocab")).GetProperty("id").GetGuid();
        var cardId = (await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "**apple**", "quả táo")).GetProperty("id").GetGuid();

        using var answerRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/review/answers",
            cookie,
            AnswerJson(cardId, (int)ReviewGrade.Easy));
        Assert.Equal(HttpStatusCode.OK, answerRes.StatusCode);

        var answer = await TestSupport.ReadJsonAsync(answerRes);
        Assert.False(answer.GetProperty("requeue").GetBoolean());
        var updatedCard = answer.GetProperty("card");
        Assert.Equal("Review", updatedCard.GetProperty("state").GetString());
        Assert.Equal(2.65m, updatedCard.GetProperty("ease").GetDecimal());
        Assert.Equal(4, updatedCard.GetProperty("intervalDays").GetInt32());
        Assert.Equal(1, updatedCard.GetProperty("reps").GetInt32());
        Assert.Equal(0, updatedCard.GetProperty("lapses").GetInt32());

        using var getCard = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardId}", cookie);
        var fetched = await TestSupport.ReadJsonAsync(getCard);
        Assert.Equal(4, fetched.GetProperty("intervalDays").GetInt32());

        await using var ctx = db.CreateContext(owner);
        var log = await ctx.Set<ReviewLog>().SingleAsync(l => l.CardId == cardId);
        Assert.Equal(ReviewGrade.Easy, log.Grade);
        Assert.Equal(0, log.IntervalBefore);
        Assert.Equal(4, log.IntervalAfter);
        Assert.Equal(fixedNowUtc, log.ReviewedAt);
    }

    [Fact]
    public async Task DailyLimits_HoldAcrossReloads_AdvanceAcrossLearningDays_AndApplyDeckLimitEditsImmediately()
    {
        var clock = new MutableClock(new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc));
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(clock);
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "30 New", newPerDay: 20, reviewPerDay: 1)).GetProperty("id").GetGuid();

        await using (var seed = db.CreateContext(owner, clock.UtcNow))
        {
            var newCards = Enumerable.Range(1, 30)
                .Select(i => Card.CreateNew(deckId, $"Word {i:00}", $"Meaning {i:00}", clock.UtcNow))
                .ToList();
            var due1 = Card.CreateNew(deckId, "Due 1", "B1", clock.UtcNow.AddDays(-3));
            due1.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 1, 1, 0, clock.UtcNow.AddHours(-2), false));
            var due2 = Card.CreateNew(deckId, "Due 2", "B2", clock.UtcNow.AddDays(-3));
            due2.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 1, 1, 0, clock.UtcNow.AddHours(-1), false));
            seed.Set<Card>().AddRange(newCards);
            seed.Set<Card>().AddRange(due1, due2);
            await seed.SaveChangesAsync();
        }

        using var q1Res = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, q1Res.StatusCode);
        var q1 = await TestSupport.ReadJsonAsync(q1Res);
        var cards1 = q1.GetProperty("cards");
        Assert.Equal(21, cards1.GetArrayLength());
        Assert.Equal("Due 1", cards1[0].GetProperty("front").GetString());

        for (var i = 0; i < cards1.GetArrayLength(); i++)
        {
            var id = cards1[i].GetProperty("cardId").GetGuid();
            using var ans = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/review/answers", cookie, AnswerJson(id, (int)ReviewGrade.Good));
            Assert.Equal(HttpStatusCode.OK, ans.StatusCode);
        }

        using var q2Res = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        var q2 = await TestSupport.ReadJsonAsync(q2Res);
        Assert.True(q2.GetProperty("doneToday").GetBoolean());
        Assert.Equal(0, q2.GetProperty("cards").GetArrayLength());

        using var raiseLimit = await TestSupport.SendAsync(
            client,
            HttpMethod.Put,
            $"/api/decks/{deckId}",
            cookie,
            CardsTestSupport.Json("30 New", newPerDay: 22, reviewPerDay: 2));
        Assert.Equal(HttpStatusCode.OK, raiseLimit.StatusCode);

        using var q3Res = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        var q3 = await TestSupport.ReadJsonAsync(q3Res);
        Assert.False(q3.GetProperty("doneToday").GetBoolean());
        Assert.Equal(3, q3.GetProperty("cards").GetArrayLength());
        Assert.Equal("Due 2", q3.GetProperty("cards")[0].GetProperty("front").GetString());

        clock.UtcNow = clock.UtcNow.AddDays(1);
        using var nextDayRes = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        var nextDay = await TestSupport.ReadJsonAsync(nextDayRes);
        Assert.False(nextDay.GetProperty("doneToday").GetBoolean());
        var nextDayCards = nextDay.GetProperty("cards");
        Assert.Equal(12, nextDayCards.GetArrayLength());
        var nextDayStates = Enumerable.Range(0, nextDayCards.GetArrayLength())
            .Select(i => nextDayCards[i].GetProperty("state").GetString())
            .ToList();
        Assert.Equal(2, nextDayStates.Count(s => s != "New"));
        Assert.Equal(10, nextDayStates.Count(s => s == "New"));
    }

    [Fact]
    public async Task CompleteSession_WritesIdempotentReviewStudyLogWithDeckSubject()
    {
        var fixedNowUtc = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new MutableClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);

        Guid subjectId;
        await using (var seed = db.CreateContext(owner))
        {
            var subject = new Subject("Tiếng Anh", "#2563EB");
            seed.Set<Subject>().Add(subject);
            await seed.SaveChangesAsync();
            subjectId = subject.Id;
        }

        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "IELTS", subjectId: subjectId)).GetProperty("id").GetGuid();
        var sessionKey = $"review-{Guid.NewGuid():N}";

        using var first = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/review/sessions", cookie, SessionJson(sessionKey, 8, 12, deckId));
        using var duplicate = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/review/sessions", cookie, SessionJson(sessionKey, 8, 12, deckId));
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, duplicate.StatusCode);

        await using var verify = db.CreateContext(owner);
        var logs = await verify.Set<StudyLog>().Where(s => s.SessionKey == sessionKey).ToListAsync();
        var log = Assert.Single(logs);
        Assert.Equal(StudyLogType.Review, log.Type);
        Assert.Equal(8, log.Minutes);
        Assert.Equal(subjectId, log.SubjectId);
        Assert.Equal(fixedNowUtc, log.EndedAtUtc);
    }

    [Fact]
    public async Task TwoAnonymousSpaces_SpaceBCannotAccessSpaceADeckQueueAnswerOrReviewPage()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookieA = await TestSupport.OpenNewSpaceAsync(client);
        var cookieB = await TestSupport.OpenNewSpaceAsync(client);

        var deckA = (await CardsTestSupport.CreateDeckAsync(client, cookieA, "Deck A")).GetProperty("id").GetGuid();
        var cardA = (await CardsTestSupport.CreateCardAsync(client, cookieA, deckA, "Secret Front", "Secret Back")).GetProperty("id").GetGuid();

        using var queueB = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckA}", cookieB);
        using var answerB = await TestSupport.SendAsync(client, HttpMethod.Post, "/api/review/answers", cookieB, AnswerJson(cardA, (int)ReviewGrade.Good));
        using var pageB = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckA}/on", cookieB);

        Assert.Equal(HttpStatusCode.NotFound, queueB.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, answerB.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, pageB.StatusCode);

        using var getCardA = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardA}", cookieA);
        var cardAfter = await TestSupport.ReadJsonAsync(getCardA);
        Assert.Equal("New", cardAfter.GetProperty("state").GetString());
        Assert.Equal(0, cardAfter.GetProperty("reps").GetInt32());
    }

    [Fact]
    public async Task TodayWidget_AndReviewEntryRoute_ReflectDeckCountsAndEmptyStates()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);

        using var emptyToday = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        var emptyHtml = await emptyToday.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, emptyToday.StatusCode);
        Assert.Contains("Thẻ cần ôn", emptyHtml, StringComparison.Ordinal);
        Assert.Contains("Tạo bộ thẻ", emptyHtml, StringComparison.Ordinal);

        using var entryEmpty = await TestSupport.SendAsync(client, HttpMethod.Get, "/the/on", cookie);
        Assert.Equal(HttpStatusCode.Redirect, entryEmpty.StatusCode);
        Assert.Equal("/the", entryEmpty.Headers.Location?.OriginalString);

        var deckSmall = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Toán")).GetProperty("id").GetGuid();
        var deckBig = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Anh")).GetProperty("id").GetGuid();

        using var clearToday = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        var clearHtml = await clearToday.Content.ReadAsStringAsync();
        Assert.Contains("Không còn thẻ cần ôn hôm nay", clearHtml, StringComparison.Ordinal);

        await CardsTestSupport.CreateCardAsync(client, cookie, deckSmall, "f1", "b1");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckBig, "f2", "b2");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckBig, "f3", "b3");

        using var activeToday = await TestSupport.SendAsync(client, HttpMethod.Get, "/", cookie);
        var activeHtml = await activeToday.Content.ReadAsStringAsync();
        Assert.Contains("Anh", activeHtml, StringComparison.Ordinal);
        Assert.Contains("0 đến hạn, 2 mới", activeHtml, StringComparison.Ordinal);
        Assert.Contains($"/the/{deckBig}/on", activeHtml, StringComparison.Ordinal);

        using var entryTop = await TestSupport.SendAsync(client, HttpMethod.Get, "/the/on", cookie);
        Assert.Equal(HttpStatusCode.Redirect, entryTop.StatusCode);
        Assert.Equal($"/the/{deckBig}/on", entryTop.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task DeckDetailPage_HasSearchClearButton_FriendlyImportHint_AndNoInlineSvg()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Sinh học")).GetProperty("id").GetGuid();

        using var page = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = await page.Content.ReadAsStringAsync();

        Assert.DoesNotContain("<svg", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("id=\"sf-card-search-clear\"", html, StringComparison.Ordinal);
        Assert.Contains("sf-deck-action-btn", html, StringComparison.Ordinal);
        Assert.Contains("Mặt trước [Tab, dấu phẩy hoặc", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Notes in Plain Text", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AgainCard_RemainsInTodayLearnQueueAndReviewQueueAfterReload_UntilPassed()
    {
        var fixedNowUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new MutableClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var owner = CardsTestSupport.OwnerIdOf(cookie);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Lịch sử")).GetProperty("id").GetGuid();
        var newCardId = (await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "1945", "Cách mạng tháng Tám")).GetProperty("id").GetGuid();

        Guid reviewCardId;
        await using (var seed = db.CreateContext(owner, fixedNowUtc))
        {
            var reviewCard = Card.CreateNew(deckId, "1954", "Điện Biên Phủ", fixedNowUtc.AddDays(-7));
            reviewCard.ApplyReview(new Sm2Result(CardState.Review, 2.50m, 6, 2, 0, fixedNowUtc.AddHours(-2), false));
            seed.Set<Card>().Add(reviewCard);
            await seed.SaveChangesAsync();
            reviewCardId = reviewCard.Id;
        }

        using var againNewRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/review/answers",
            cookie,
            AnswerJson(newCardId, (int)ReviewGrade.Again));
        Assert.Equal(HttpStatusCode.OK, againNewRes.StatusCode);

        using var againReviewRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/review/answers",
            cookie,
            AnswerJson(reviewCardId, (int)ReviewGrade.Again));
        Assert.Equal(HttpStatusCode.OK, againReviewRes.StatusCode);

        using var decksRes = await TestSupport.SendAsync(client, HttpMethod.Get, "/api/decks", cookie);
        Assert.Equal(HttpStatusCode.OK, decksRes.StatusCode);
        var decks = await TestSupport.ReadJsonAsync(decksRes);
        var deckItem = decks.EnumerateArray().Single(d => d.GetProperty("id").GetGuid() == deckId);
        var todayQueue = deckItem.GetProperty("todayQueue");
        Assert.Equal(0, todayQueue.GetProperty("new").GetInt32());
        Assert.Equal(2, todayQueue.GetProperty("learn").GetInt32());
        Assert.Equal(0, todayQueue.GetProperty("due").GetInt32());

        using var queueAfterAgainRes = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, queueAfterAgainRes.StatusCode);
        var queueAfterAgain = await TestSupport.ReadJsonAsync(queueAfterAgainRes);
        Assert.False(queueAfterAgain.GetProperty("doneToday").GetBoolean());
        var reloadedCards = queueAfterAgain.GetProperty("cards");
        Assert.Equal(2, reloadedCards.GetArrayLength());
        var reloadedIds = Enumerable.Range(0, reloadedCards.GetArrayLength())
            .Select(i => reloadedCards[i].GetProperty("cardId").GetGuid())
            .ToHashSet();
        Assert.Contains(newCardId, reloadedIds);
        Assert.Contains(reviewCardId, reloadedIds);
        Assert.All(Enumerable.Range(0, reloadedCards.GetArrayLength()), i =>
            Assert.Equal("Learning", reloadedCards[i].GetProperty("state").GetString()));

        foreach (var id in new[] { newCardId, reviewCardId })
        {
            using var goodRes = await TestSupport.SendAsync(
                client,
                HttpMethod.Post,
                "/api/review/answers",
                cookie,
                AnswerJson(id, (int)ReviewGrade.Good));
            Assert.Equal(HttpStatusCode.OK, goodRes.StatusCode);
        }

        using var deckAfterGoodRes = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/decks/{deckId}", cookie);
        var deckAfterGood = await TestSupport.ReadJsonAsync(deckAfterGoodRes);
        var queueAfterGood = deckAfterGood.GetProperty("todayQueue");
        Assert.Equal(0, queueAfterGood.GetProperty("new").GetInt32());
        Assert.Equal(0, queueAfterGood.GetProperty("learn").GetInt32());
        Assert.Equal(0, queueAfterGood.GetProperty("due").GetInt32());

        using var emptyQueueRes = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/review/queue?deckId={deckId}", cookie);
        var emptyQueue = await TestSupport.ReadJsonAsync(emptyQueueRes);
        Assert.True(emptyQueue.GetProperty("doneToday").GetBoolean());
        Assert.Equal(0, emptyQueue.GetProperty("cards").GetArrayLength());
    }

    [Fact]
    public async Task DeckDetailPage_ShowsTodayQueue_AndHidesReviewButtonWhenDailyLimitExhausted()
    {
        var fixedNowUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        using var factory = new StudyFlowWebFactory(db.ConnectionString)
            .WithWebHostBuilder(b => b.ConfigureServices(s =>
            {
                s.RemoveAll<IClock>();
                s.AddSingleton<IClock>(new MutableClock(fixedNowUtc));
            }));
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Hạn mức 1", newPerDay: 1, reviewPerDay: 10)).GetProperty("id").GetGuid();
        var card1 = (await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "One", "Một")).GetProperty("id").GetGuid();
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "Two", "Hai");

        using var beforePage = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, beforePage.StatusCode);
        var beforeHtml = await beforePage.Content.ReadAsStringAsync();
        Assert.Contains("role=\"group\" aria-label=\"Hàng đợi ôn hôm nay\"", beforeHtml, StringComparison.Ordinal);
        Assert.Contains("role=\"group\" aria-label=\"Tổng phân bố bộ thẻ\"", beforeHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-new>1</b>", beforeHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-learn>0</b>", beforeHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-due>0</b>", beforeHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-deck-new>2</b>", beforeHtml, StringComparison.Ordinal);
        Assert.Contains($"id=\"sf-deck-review\" href=\"/the/{deckId}/on\"", beforeHtml, StringComparison.Ordinal);
        Assert.DoesNotContain($"id=\"sf-deck-review\" href=\"/the/{deckId}/on\" hidden", beforeHtml, StringComparison.Ordinal);

        using var goodRes = await TestSupport.SendAsync(
            client,
            HttpMethod.Post,
            "/api/review/answers",
            cookie,
            AnswerJson(card1, (int)ReviewGrade.Good));
        Assert.Equal(HttpStatusCode.OK, goodRes.StatusCode);

        using var afterPage = await TestSupport.SendAsync(client, HttpMethod.Get, $"/the/{deckId}", cookie);
        Assert.Equal(HttpStatusCode.OK, afterPage.StatusCode);
        var afterHtml = await afterPage.Content.ReadAsStringAsync();
        Assert.Contains("data-sf-today-new>0</b>", afterHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-learn>0</b>", afterHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-due>0</b>", afterHtml, StringComparison.Ordinal);
        Assert.Contains("data-sf-deck-new>1</b>", afterHtml, StringComparison.Ordinal);
        Assert.Contains($"id=\"sf-deck-review\" href=\"/the/{deckId}/on\" hidden", afterHtml, StringComparison.Ordinal);
    }

    private sealed class MutableClock(DateTime utcNow) : IClock
    {
        public DateTime UtcNow { get; set; } = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
    }
}
