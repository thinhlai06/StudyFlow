using System.Text;

namespace StudyFlow.Domain.Modules.Cards;

/// <summary>Dau phan tach cot khi nhap the hang loat (docs/api/schemas/cards.yaml).</summary>
public enum ImportSeparator
{
    Tab = 0,
    Comma = 1,
    DashSpaced = 2,
}

/// <summary>Loi tai mot dong bat dau cua ban ghi khi phan tich nhap hang loat.</summary>
public sealed record CardImportLineError(int Line, string Message);

/// <summary>Mot the hop le sau phan tich (da chuan hoa hai mat va danh dau trung).</summary>
public sealed record CardImportRow(
    int Line,
    string Front,
    string Back,
    string NormalizedFrontKey,
    bool IsDuplicate);

/// <summary>Ket qua phan tich thuan cho Preview va Import (khong ghi du lieu).</summary>
public sealed record CardImportParseResult(
    IReadOnlyList<CardImportRow> ValidRows,
    int DuplicateCount,
    IReadOnlyList<CardImportLineError> Errors,
    int TotalErrorCount,
    int TotalRecordCount);

/// <summary>
/// Ham thuan phan tich van ban nhap the hang loat (US-23):
/// ho tro Tab (tieu de Anki, nhieu cot), Comma (cat tai dau phay dau tien), DashSpaced (" - "),
/// BOM UTF-8, CSV quotes nhieu dong, va phat hien trung NFC khong phan biet hoa thuong.
/// </summary>
public static class CardImportParser
{
    public const int MaxRecords = 1000;
    public const int MaxTextLength = 2_000_000;
    public const int MaxReturnedErrors = 100;

    private const string DashSpacedDelimiter = " - ";

    /// <summary>Khoa so sanh trung mat truoc: chuan hoa NFC va in hoa bat bien.</summary>
    public static string NormalizeFrontKey(string front) =>
        front.Trim().Normalize(NormalizationForm.FormC).ToUpperInvariant();

    public static CardImportParseResult Parse(
        string? text,
        ImportSeparator separator,
        IEnumerable<string>? existingFronts = null)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new CardImportParseResult([], 0, [], 0, 0);
        }

        var normalized = PrepareText(text);
        var seenFrontKeys = BuildSeenSet(existingFronts);

        var validRows = new List<CardImportRow>();
        var errors = new List<CardImportLineError>();
        var duplicateCount = 0;
        var totalErrorCount = 0;
        var totalRecordCount = 0;
        var seenDataRecord = false;

        var pos = 0;
        var line = 1;
        var len = normalized.Length;

        while (pos < len)
        {
            var lineEnd = normalized.IndexOf('\n', pos);
            if (lineEnd < 0)
            {
                lineEnd = len;
            }

            var currentLineSpan = normalized.AsSpan(pos, lineEnd - pos);
            if (currentLineSpan.IsWhiteSpace())
            {
                pos = lineEnd < len ? lineEnd + 1 : len;
                line++;
                continue;
            }

            if (separator == ImportSeparator.Tab && !seenDataRecord && normalized[pos] == '#')
            {
                pos = lineEnd < len ? lineEnd + 1 : len;
                line++;
                continue;
            }

            seenDataRecord = true;
            totalRecordCount++;
            var startLine = line;

            var (ok, rawFront, rawBack, syntaxError) = separator switch
            {
                ImportSeparator.DashSpaced => ParseDashSpacedRecord(normalized, ref pos, ref line, lineEnd),
                ImportSeparator.Tab => ParseTabRecord(normalized, ref pos, ref line),
                ImportSeparator.Comma => ParseCommaRecord(normalized, ref pos, ref line),
                _ => throw new ArgumentOutOfRangeException(nameof(separator), separator, "Dấu phân tách không hợp lệ."),
            };

            if (!ok)
            {
                RecordError(errors, ref totalErrorCount, startLine, syntaxError!);
                continue;
            }

            var frontError = Card.NormalizeContent(rawFront, "Mặt trước", out var front);
            if (frontError is not null)
            {
                RecordError(errors, ref totalErrorCount, startLine, frontError);
                continue;
            }

            var backError = Card.NormalizeContent(rawBack, "Mặt sau", out var back);
            if (backError is not null)
            {
                RecordError(errors, ref totalErrorCount, startLine, backError);
                continue;
            }

            var key = NormalizeFrontKey(front);
            var isDuplicate = !seenFrontKeys.Add(key);
            if (isDuplicate)
            {
                duplicateCount++;
            }

            validRows.Add(new CardImportRow(startLine, front, back, key, isDuplicate));
        }

        return new CardImportParseResult(validRows, duplicateCount, errors, totalErrorCount, totalRecordCount);
    }

    private static string PrepareText(string text)
    {
        var start = text[0] == '\uFEFF' ? 1 : 0;
        return text[start..]
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
    }

    private static HashSet<string> BuildSeenSet(IEnumerable<string>? existingFronts)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        if (existingFronts is null)
        {
            return seen;
        }

        foreach (var front in existingFronts)
        {
            if (!string.IsNullOrWhiteSpace(front))
            {
                seen.Add(NormalizeFrontKey(front));
            }
        }

        return seen;
    }

    private static (bool Ok, string Front, string Back, string? Error) ParseDashSpacedRecord(
        string text,
        ref int pos,
        ref int line,
        int lineEnd)
    {
        var record = text[pos..lineEnd];
        pos = lineEnd < text.Length ? lineEnd + 1 : text.Length;
        line++;

        var sepIndex = record.IndexOf(DashSpacedDelimiter, StringComparison.Ordinal);
        if (sepIndex < 0)
        {
            return (false, string.Empty, string.Empty, "Thiếu dấu phân tách \" - \".");
        }

        var front = record[..sepIndex];
        var back = record[(sepIndex + DashSpacedDelimiter.Length)..];
        return (true, front, back, null);
    }

    private static (bool Ok, string Front, string Back, string? Error) ParseTabRecord(
        string text,
        ref int pos,
        ref int line)
    {
        if (!TryReadCsvField(text, ref pos, ref line, '\t', out var front, out var hasTab, out var frontError))
        {
            return (false, string.Empty, string.Empty, frontError);
        }

        if (!hasTab)
        {
            return (false, string.Empty, string.Empty, "Thiếu dấu phân tách.");
        }

        if (!TryReadCsvField(text, ref pos, ref line, '\t', out var back, out var hasMoreCols, out var backError))
        {
            return (false, string.Empty, string.Empty, backError);
        }

        // Cac cot thu 3 tro di (vi du the gan nhan Anki) van duoc quet dung quy tac nhay de khong lech so dong roi bo qua.
        while (hasMoreCols)
        {
            if (!TryReadCsvField(text, ref pos, ref line, '\t', out _, out hasMoreCols, out var extraError))
            {
                return (false, string.Empty, string.Empty, extraError);
            }
        }

        return (true, front, back, null);
    }

    private static (bool Ok, string Front, string Back, string? Error) ParseCommaRecord(
        string text,
        ref int pos,
        ref int line)
    {
        if (!TryReadCsvField(text, ref pos, ref line, ',', out var front, out var hasComma, out var frontError))
        {
            return (false, string.Empty, string.Empty, frontError);
        }

        if (!hasComma)
        {
            return (false, string.Empty, string.Empty, "Thiếu dấu phân tách.");
        }

        if (pos < text.Length && text[pos] == '"')
        {
            if (!TryReadCsvField(text, ref pos, ref line, ',', out var quotedBack, out var moreAfterQuote, out var backError))
            {
                return (false, string.Empty, string.Empty, backError);
            }

            if (moreAfterQuote)
            {
                var rest = ReadRestOfPhysicalLine(text, ref pos, ref line);
                return (true, front, $"{quotedBack},{rest}", null);
            }

            return (true, front, quotedBack, null);
        }

        var rawBack = ReadRestOfPhysicalLine(text, ref pos, ref line);
        return (true, front, rawBack, null);
    }

    private static string ReadRestOfPhysicalLine(string text, ref int pos, ref int line)
    {
        var lineEnd = text.IndexOf('\n', pos);
        if (lineEnd < 0)
        {
            var tail = text[pos..];
            pos = text.Length;
            return tail;
        }

        var segment = text[pos..lineEnd];
        pos = lineEnd + 1;
        line++;
        return segment;
    }

    private static bool TryReadCsvField(
        string text,
        ref int pos,
        ref int line,
        char separator,
        out string value,
        out bool endedAtSeparator,
        out string? error)
    {
        if (pos < text.Length && text[pos] == '"')
        {
            pos++;
            var sb = new StringBuilder();
            var closed = false;

            while (pos < text.Length)
            {
                var ch = text[pos];
                if (ch == '"')
                {
                    if (pos + 1 < text.Length && text[pos + 1] == '"')
                    {
                        sb.Append('"');
                        pos += 2;
                        continue;
                    }

                    pos++;
                    closed = true;
                    break;
                }

                if (ch == '\n')
                {
                    line++;
                }

                sb.Append(ch);
                pos++;
            }

            if (!closed)
            {
                value = string.Empty;
                endedAtSeparator = false;
                error = "Thiếu dấu nháy đóng.";
                return false;
            }

            if (pos >= text.Length)
            {
                value = sb.ToString();
                endedAtSeparator = false;
                error = null;
                return true;
            }

            if (text[pos] == separator)
            {
                pos++;
                value = sb.ToString();
                endedAtSeparator = true;
                error = null;
                return true;
            }

            if (text[pos] == '\n')
            {
                pos++;
                line++;
                value = sb.ToString();
                endedAtSeparator = false;
                error = null;
                return true;
            }

            ConsumePastLineEnd(text, ref pos, ref line);
            value = string.Empty;
            endedAtSeparator = false;
            error = "Dấu nháy không hợp lệ.";
            return false;
        }

        var start = pos;
        while (pos < text.Length && text[pos] != separator && text[pos] != '\n')
        {
            pos++;
        }

        value = text[start..pos];
        error = null;

        if (pos < text.Length && text[pos] == separator)
        {
            pos++;
            endedAtSeparator = true;
            return true;
        }

        if (pos < text.Length && text[pos] == '\n')
        {
            pos++;
            line++;
        }

        endedAtSeparator = false;
        return true;
    }

    private static void ConsumePastLineEnd(string text, ref int pos, ref int line)
    {
        var lineEnd = text.IndexOf('\n', pos);
        if (lineEnd < 0)
        {
            pos = text.Length;
            return;
        }

        pos = lineEnd + 1;
        line++;
    }

    private static void RecordError(
        List<CardImportLineError> errors,
        ref int totalErrorCount,
        int line,
        string message)
    {
        totalErrorCount++;
        if (errors.Count < MaxReturnedErrors)
        {
            errors.Add(new CardImportLineError(line, message));
        }
    }
}
