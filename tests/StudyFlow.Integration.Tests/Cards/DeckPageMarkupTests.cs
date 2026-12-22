using System.Net;

namespace StudyFlow.Integration.Tests.Cards;

/// <summary>
/// US-22 AC 1, 2, 4, 5, 8, 9, 10: kiem tra JS renderCardText va cards.js an toan DOM, khong innerHTML/confirm,
/// co debounce 300ms va nut Luu va them tiep.
/// </summary>
public sealed class DeckPageMarkupTests
{
    [Fact]
    public async Task CardTextScript_IsServed_AndUsesDomOnlyWithoutInnerHtml()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cards/card-text.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("renderCardText", js, StringComparison.Ordinal);
        Assert.Contains("createElement", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CardsScript_IsServed_UsesRenderCardText_Debounces300ms_AndAvoidsUnsafeApis()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cards/cards.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("renderCardText", js, StringComparison.Ordinal);
        Assert.Contains("300", js, StringComparison.Ordinal);
        Assert.Contains("sf-card-search-clear", js, StringComparison.Ordinal);
        Assert.Contains("/api/decks/", js, StringComparison.Ordinal);
        Assert.Contains("/api/cards/", js, StringComparison.Ordinal);
        Assert.Contains("todayQueue", js, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-new", js, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-learn", js, StringComparison.Ordinal);
        Assert.Contains("data-sf-today-due", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ImportScript_IsServed_AndUsesDomOnlyWithoutUnsafeApis()
    {
        using var factory = new StudyFlowWebFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/cards/import.js");
        var js = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/import/preview", js, StringComparison.Ordinal);
        Assert.Contains("/cards/import", js, StringComparison.Ordinal);
        Assert.Contains("FileReader", js, StringComparison.Ordinal);
        Assert.Contains("sf-import-error-link", js, StringComparison.Ordinal);
        Assert.Contains("setSelectionRange", js, StringComparison.Ordinal);
        Assert.Contains("textContent", js, StringComparison.Ordinal);
        Assert.DoesNotContain("innerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("outerHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("insertAdjacentHTML", js, StringComparison.Ordinal);
        Assert.DoesNotContain("document.write", js, StringComparison.Ordinal);
        Assert.DoesNotContain("confirm(", js, StringComparison.Ordinal);
    }
}
