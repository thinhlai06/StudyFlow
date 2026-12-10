namespace StudyFlow.Integration.Tests.Cards;

/// <summary>US-22 AC 10: tim kiem khong phan biet hoa thuong, thoat %/_/\\, phan biet dau tieng Viet.</summary>
public sealed class CardsSearchTests(PostgresDatabaseFixture db) : IClassFixture<PostgresDatabaseFixture>
{
    [Fact]
    public async Task Search_IsCaseInsensitive_AccentSensitive_AndEscapesLikeWildcards()
    {
        using var factory = new StudyFlowWebFactory(db.ConnectionString);
        using var client = TestSupport.NewClient(factory);
        var cookie = await TestSupport.OpenNewSpaceAsync(client);
        var deckId = (await CardsTestSupport.CreateDeckAsync(client, cookie, "Tìm kiếm")).GetProperty("id").GetGuid();

        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "Ubiquitous", "có mặt khắp nơi");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "Khái niệm khác", "chứa từ ubiq trong mặt sau");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "Đạt 100% mục tiêu", "tuyệt đối");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "Đạt 1000 điểm", "không có phần trăm");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "biến a_b", "gạch dưới thật");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "biến axb", "chữ x");
        await CardsTestSupport.CreateCardAsync(client, cookie, deckId, "toán học", "môn có dấu");

        var ubiq = await CardsTestSupport.ListCardsAsync(client, cookie, deckId, "?q=ubiq");
        Assert.Equal(2, ubiq.GetProperty("totalItems").GetInt32());

        var percent = await CardsTestSupport.ListCardsAsync(client, cookie, deckId, "?q=" + Uri.EscapeDataString("100%"));
        Assert.Equal(1, percent.GetProperty("totalItems").GetInt32());
        Assert.Equal("Đạt 100% mục tiêu", percent.GetProperty("items")[0].GetProperty("front").GetString());

        var underscore = await CardsTestSupport.ListCardsAsync(client, cookie, deckId, "?q=" + Uri.EscapeDataString("a_b"));
        Assert.Equal(1, underscore.GetProperty("totalItems").GetInt32());
        Assert.Equal("biến a_b", underscore.GetProperty("items")[0].GetProperty("front").GetString());

        var noAccent = await CardsTestSupport.ListCardsAsync(client, cookie, deckId, "?q=toan");
        Assert.Equal(0, noAccent.GetProperty("totalItems").GetInt32());
    }
}
