using System.Net;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-22 AC 4, 5: luu van ban thuan (xuong dong, **dam**, - danh sach, chuoi &lt;script&gt;/&lt;img&gt;) nguyen ven.</summary>
public sealed class CardsContentRoundTripTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task FormattingAndHtmlLikeStrings_RoundTripVerbatimAsPlainText()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Định dạng & XSS")).GetProperty("id").GetGuid();

        const string frontInput = "  <img src=x onerror=alert(1)>\r\n**Từ khóa**  ";
        const string backInput = "<script>alert(1)</script>\r\n- mục 1\r\n- mục 2";

        var created = await CardsTestSupport.CreateCardAsync(client, cookie, deckId, frontInput, backInput);
        var cardId = created.GetProperty("id").GetGuid();

        using var get = await TestSupport.SendAsync(client, HttpMethod.Get, $"/api/cards/{cardId}", cookie);
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        var loaded = await TestSupport.ReadJsonAsync(get);

        Assert.Equal("<img src=x onerror=alert(1)>\n**Từ khóa**", loaded.GetProperty("front").GetString());
        Assert.Equal("<script>alert(1)</script>\n- mục 1\n- mục 2", loaded.GetProperty("back").GetString());
    }
}
