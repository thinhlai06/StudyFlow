using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Domain.Tests.Cards;

/// <summary>
/// US-23 AC 2, 3, 4, 5, 7: kiem tra CardImportParser (Tab, Comma, DashSpaced, BOM, tieu de Anki,
/// dau nhay nhieu dong, dong loi, tran 2.000 ky tu, gioihan 100 loi, phat hien trung NFC/case-insensitive, tran 1.000 dong).
/// </summary>
public sealed class CardImportParserTests
{
    [Fact]
    public void ParseTab_WithBomCrLfBlankLinesAndExtraColumns_ParsesFirstTwoColumns()
    {
        var input = "\uFEFF  apple  \t quả táo \t noun \t tag1 \r\n\r\n  banana\tchuối\nbook\tsách\r";

        var result = CardImportParser.Parse(input, ImportSeparator.Tab);

        Assert.Equal(3, result.TotalRecordCount);
        Assert.Equal(3, result.ValidRows.Count);
        Assert.Empty(result.Errors);
        Assert.Equal(0, result.DuplicateCount);

        Assert.Equal((1, "apple", "quả táo"), (result.ValidRows[0].Line, result.ValidRows[0].Front, result.ValidRows[0].Back));
        Assert.Equal((3, "banana", "chuối"), (result.ValidRows[1].Line, result.ValidRows[1].Front, result.ValidRows[1].Back));
        Assert.Equal((4, "book", "sách"), (result.ValidRows[2].Line, result.ValidRows[2].Front, result.ValidRows[2].Back));
    }

    [Fact]
    public void ParseComma_SplitsAtFirstComma_PreservingCommasInBack()
    {
        var input = "apple, quả táo, trái cây\n\"hello, world\", xin chào, bạn khỏe không";

        var result = CardImportParser.Parse(input, ImportSeparator.Comma);

        Assert.Equal(2, result.ValidRows.Count);
        Assert.Empty(result.Errors);
        Assert.Equal("apple", result.ValidRows[0].Front);
        Assert.Equal("quả táo, trái cây", result.ValidRows[0].Back);
        Assert.Equal("hello, world", result.ValidRows[1].Front);
        Assert.Equal("xin chào, bạn khỏe không", result.ValidRows[1].Back);
    }

    [Fact]
    public void ParseDashSpaced_SplitsAtFirstSpacedDash_AndRejectsUnspacedDash()
    {
        var input = "apple - quả táo - loại quả\nno-space-here\n - missing front\nmissing back - ";

        var result = CardImportParser.Parse(input, ImportSeparator.DashSpaced);

        Assert.Equal(4, result.TotalRecordCount);
        Assert.Single(result.ValidRows);
        Assert.Equal("apple", result.ValidRows[0].Front);
        Assert.Equal("quả táo - loại quả", result.ValidRows[0].Back);

        Assert.Equal(3, result.TotalErrorCount);
        Assert.Equal([2, 3, 4], result.Errors.Select(e => e.Line));
    }

    [Fact]
    public void ParseTab_SkipsAnkiHeadersBeforeFirstDataRow_AndKeepsHashLinesAfterDataRow()
    {
        var input = """
            #separator:tab
            #html:false
            #notetype:Basic
            #columns:Front	Back	Tags

            ubiquitous	có mặt khắp nơi	vocab
            #hashtag	thẻ bắt đầu bằng dấu thăng
            #invalid without tab
            """;

        var result = CardImportParser.Parse(input, ImportSeparator.Tab);

        Assert.Equal(3, result.TotalRecordCount);
        Assert.Equal(2, result.ValidRows.Count);
        Assert.Equal("ubiquitous", result.ValidRows[0].Front);
        Assert.Equal("có mặt khắp nơi", result.ValidRows[0].Back);
        Assert.Equal("#hashtag", result.ValidRows[1].Front);
        Assert.Equal("thẻ bắt đầu bằng dấu thăng", result.ValidRows[1].Back);
        Assert.Single(result.Errors);
        Assert.Equal(8, result.Errors[0].Line);
    }

    [Fact]
    public void ParseCsvQuotes_SupportsMultilineFieldsDoubledQuotesAndReportsStartLineOnErrors()
    {
        var input = "\"line 1\nline 2\"\t\"He said \"\"hi\"\"\nnext line\"\ttag\n\"broken\nmultiline\" extra\tback\nok\tgood";

        var result = CardImportParser.Parse(input, ImportSeparator.Tab);

        Assert.Equal(2, result.ValidRows.Count);
        Assert.Equal("line 1\nline 2", result.ValidRows[0].Front);
        Assert.Equal("He said \"hi\"\nnext line", result.ValidRows[0].Back);
        Assert.Equal("ok", result.ValidRows[1].Front);
        Assert.Equal(6, result.ValidRows[1].Line);

        Assert.Single(result.Errors);
        Assert.Equal(4, result.Errors[0].Line);
    }

    [Fact]
    public void ParseComma_SupportsMultilineQuotedBackAndUnclosedQuoteErrorAtStartLine()
    {
        var input = "ok,\"first\nsecond\"\n\"unclosed\nline";

        var result = CardImportParser.Parse(input, ImportSeparator.Comma);

        Assert.Single(result.ValidRows);
        Assert.Equal("first\nsecond", result.ValidRows[0].Back);
        Assert.Single(result.Errors);
        Assert.Equal(3, result.Errors[0].Line);
    }

    [Fact]
    public void Parse_RejectsEmptyFaceNulAndOver2000Chars()
    {
        var tooLong = new string('a', CardRules.ContentMaxLength + 1);
        var exactMax = new string('b', CardRules.ContentMaxLength);
        var input = $"no-sep\nfront\t\n\tback\n{tooLong}\tback\nfront\t{exactMax}\nhas\0nul\tback";

        var result = CardImportParser.Parse(input, ImportSeparator.Tab);

        Assert.Single(result.ValidRows);
        Assert.Equal("front", result.ValidRows[0].Front);
        Assert.Equal(5, result.TotalErrorCount);
        Assert.Equal([1, 2, 3, 4, 6], result.Errors.Select(e => e.Line));
    }

    [Fact]
    public void Parse_CapsReturnedErrorsAt100_WhileKeepingExactTotalErrorCount()
    {
        var lines = Enumerable.Range(1, 105).Select(i => $"missing separator {i}");
        var input = string.Join('\n', lines);

        var result = CardImportParser.Parse(input, ImportSeparator.Tab);

        Assert.Equal(105, result.TotalRecordCount);
        Assert.Equal(105, result.TotalErrorCount);
        Assert.Equal(CardImportParser.MaxReturnedErrors, result.Errors.Count);
        Assert.Equal(1, result.Errors[0].Line);
        Assert.Equal(100, result.Errors[^1].Line);
    }

    [Fact]
    public void Parse_DetectsDuplicatesAgainstExistingAndEarlierRows_UsingNfcCaseInsensitive()
    {
        var nfdExisting = "Ti\u0065\u0302\u0301ng"; // "Tiếng" in NFD
        var nfcInput = "tiếng"; // lowercase NFC

        var input = $"{nfcInput}\tnghĩa 1\nMới\tnghĩa 2\nmới\tnghĩa 3\nHọc\tnghĩa 4";

        var result = CardImportParser.Parse(input, ImportSeparator.Tab, [nfdExisting]);

        Assert.Equal(4, result.ValidRows.Count);
        Assert.True(result.ValidRows[0].IsDuplicate);
        Assert.False(result.ValidRows[1].IsDuplicate);
        Assert.True(result.ValidRows[2].IsDuplicate);
        Assert.False(result.ValidRows[3].IsDuplicate);
        Assert.Equal(2, result.DuplicateCount);
    }

    [Fact]
    public void Parse_CountsDataRecordsCorrectlyAround1000Limit()
    {
        var thousand = string.Join('\n', Enumerable.Range(1, 1000).Select(i => $"front {i}\tback {i}"));
        var withExtraBlankAndHeader = "#separator:tab\n\n" + thousand + "\n\n";
        var okResult = CardImportParser.Parse(withExtraBlankAndHeader, ImportSeparator.Tab);
        Assert.Equal(1000, okResult.TotalRecordCount);

        var over = thousand + "\nfront 1001\tback 1001";
        var overResult = CardImportParser.Parse(over, ImportSeparator.Tab);
        Assert.Equal(1001, overResult.TotalRecordCount);
    }
}
