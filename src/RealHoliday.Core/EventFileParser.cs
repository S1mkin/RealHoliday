using System.Text.RegularExpressions;

namespace RealHoliday.Core;

/// <summary>Разбор файла событий по правилам docs/SPEC.md, раздел 1.</summary>
public static class EventFileParser
{
    // ДД.ММ или ДД.ММ.ГГГГ, затем пробелы и текст.
    private static readonly Regex Record = new(
        @"^(?<d>[0-9]{2})\.(?<m>[0-9]{2})(?:\.(?<y>[0-9]{4}))?[ \t]+(?<text>.*)$", RegexOptions.CultureInvariant);

    // Последнее четырёхзначное число без цифры перед ним; после него — только пробелы и . " » )
    private static readonly Regex TrailingYear = new(
        @"(?<![0-9])(?<y>[0-9]{4})[\s.""»)]*$", RegexOptions.CultureInvariant);

    public static IReadOnlyList<EventRecord> Parse(string content, string source, ICollection<LoadMessage> messages)
    {
        var result = new List<EventRecord>();
        var lines = content.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart()[0] == '#')
                continue;

            var record = ParseLine(line, source, i + 1);
            if (record is null)
                messages.Add(new LoadMessage(LoadMessageKind.UnparsedLine, source, i + 1, line.Trim()));
            else
                result.Add(record);
        }
        return result;
    }

    internal static EventRecord? ParseLine(string line, string source, int lineNumber)
    {
        var match = Record.Match(line);
        if (!match.Success)
            return null;

        var day = int.Parse(match.Groups["d"].Value);
        var month = int.Parse(match.Groups["m"].Value);
        var text = match.Groups["text"].Value.Trim();
        if (text.Length == 0 || month is < 1 or > 12 || day < 1)
            return null;

        int? year = null;
        if (match.Groups["y"].Success)
        {
            var prefixYear = int.Parse(match.Groups["y"].Value);
            if (prefixYear < 1 || day > DateTime.DaysInMonth(prefixYear, month))
                return null;
            year = prefixYear;
        }
        else
        {
            // 2000 — високосный год: 29.02 допустимо, 31.04 — нет.
            if (day > DateTime.DaysInMonth(2000, month))
                return null;
            var trailing = TrailingYear.Match(text);
            if (trailing.Success)
                year = int.Parse(trailing.Groups["y"].Value);
        }

        return new EventRecord(day, month, year, text, source, lineNumber);
    }
}
