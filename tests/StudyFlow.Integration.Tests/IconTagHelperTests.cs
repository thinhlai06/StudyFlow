using Microsoft.AspNetCore.Razor.TagHelpers;
using StudyFlow.Web.TagHelpers;

namespace StudyFlow.Integration.Tests;

public class IconTagHelperTests
{
    private static async Task<TagHelperOutput> RunAsync(IconTagHelper helper, TagHelperAttributeList? attributes = null)
    {
        var context = new TagHelperContext([], new Dictionary<object, object>(), "id");
        var output = new TagHelperOutput(
            "icon",
            attributes ?? [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        await helper.ProcessAsync(context, output);
        return output;
    }

    [Fact]
    public async Task Decorative_RendersBootstrapIconHiddenFromScreenReaders()
    {
        var output = await RunAsync(new IconTagHelper { Name = "house" });

        Assert.Equal("i", output.TagName);
        Assert.Contains("bi bi-house", output.Attributes["class"].Value!.ToString(), StringComparison.Ordinal);
        Assert.Equal("true", output.Attributes["aria-hidden"].Value);
    }

    [Fact]
    public async Task WithLabel_BecomesAnAccessibleImage()
    {
        var output = await RunAsync(new IconTagHelper { Name = "trash3", Label = "Xóa môn" });

        Assert.Equal("img", output.Attributes["role"].Value);
        Assert.Equal("Xóa môn", output.Attributes["aria-label"].Value);
        Assert.False(output.Attributes.ContainsName("aria-hidden"));
    }

    [Fact]
    public async Task Size_AddsSizeStyle()
    {
        var output = await RunAsync(new IconTagHelper { Name = "gear", Size = 20 });

        Assert.Contains("font-size:20px", output.Attributes["style"].Value!.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("House")]
    [InlineData("house\" onclick=\"x")]
    [InlineData("a b")]
    public async Task InvalidName_Throws(string name)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => RunAsync(new IconTagHelper { Name = name }));
    }

    [Fact]
    public async Task PassesThroughExtraCssClasses()
    {
        var attributes = new TagHelperAttributeList { { "class", "text-warning" } };

        var output = await RunAsync(new IconTagHelper { Name = "fire" }, attributes);

        Assert.Contains("text-warning", output.Attributes["class"].Value!.ToString(), StringComparison.Ordinal);
    }
}
