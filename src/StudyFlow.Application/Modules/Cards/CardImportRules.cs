using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Application.Modules.Cards;

/// <summary>Kiem tra dau vao va gioi han dung chung cho PreviewCardImport va ImportCards.</summary>
internal static class CardImportRules
{
    public static (string Text, ImportSeparator Separator, DuplicatePolicy Duplicates) ValidateRequest(CardImportInput input)
    {
        var errors = new Dictionary<string, string[]>();

        if (input.Text is null)
        {
            errors["text"] = ["Cần có nội dung văn bản để nhập."];
        }
        else if (input.Text.Length > CardImportParser.MaxTextLength)
        {
            errors["text"] = ["Nội dung nhập tối đa 2.000.000 ký tự."];
        }

        if (!Enum.IsDefined(input.Separator))
        {
            errors["separator"] = ["Dấu phân tách phải là Tab, Comma hoặc DashSpaced."];
        }

        if (!Enum.IsDefined(input.Duplicates))
        {
            errors["duplicates"] = ["Chính sách trùng phải là Skip hoặc AddAnyway."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return (input.Text!, input.Separator, input.Duplicates);
    }

    public static CardImportParseResult ParseAndCheckRecordLimit(
        string text,
        ImportSeparator separator,
        IReadOnlyList<string> existingFronts)
    {
        var result = CardImportParser.Parse(text, separator, existingFronts);
        if (result.TotalRecordCount > CardImportParser.MaxRecords)
        {
            throw new ValidationFailedException("text", "Tối đa 1.000 thẻ mỗi lần.");
        }

        return result;
    }
}
