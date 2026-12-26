using System.Globalization;
using System.Text.RegularExpressions;

namespace RealHoliday.Core;

/// <summary>Текст записи для показа: крупная строка и приглушённая подпись под ней (docs/SPEC.md, 4.3).</summary>
/// <param name="Title">«Мел Гибсон».</param>
/// <param name="Detail">«актер · 1956»; null, если подписи нет.</param>
public sealed record EventCaption(string Title, string? Detail)
{
    // «…, 1956» — год отделён запятой; после него допускаются пробелы и точка.
    private static readonly Regex YearAfterComma = new(@"^(?<rest>.*\S)\s*,\s*(?<y>[0-9]{4})[\s.]*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// Делится только запись, где год стоит в конце после запятой; остальные показываются как написаны.
    /// Пояснение отделяется по первой запятой, если начинается со строчной буквы: «Мел Гибсон, актер, 1956».
    /// С прописной («Анна, Пётр, 2001») это скорее продолжение названия.
    /// </summary>
    public static EventCaption For(EventRecord record)
    {
        var match = YearAfterComma.Match(record.Text);
        if (record.Year is null || !match.Success)
            return new EventCaption(record.Text, null);

        var rest = match.Groups["rest"].Value;
        var year = match.Groups["y"].Value;
        var comma = FirstOuterComma(rest);
        if (comma > 0)
        {
            var title = rest.Substring(0, comma).TrimEnd();
            var description = rest.Substring(comma + 1).Trim();
            if (title.Length > 0 && description.Length > 0 && char.IsLower(description[0]))
                return new EventCaption(title, string.Format(CultureInfo.InvariantCulture, "{0} · {1}", description, year));
        }
        return new EventCaption(rest, year);
    }

    /// <summary>Первая запятая вне скобок и кавычек-ёлочек или -1.</summary>
    private static int FirstOuterComma(string text)
    {
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] is '(' or '«')
                depth++;
            else if (text[i] is ')' or '»')
                depth = Math.Max(0, depth - 1);
            else if (text[i] == ',' && depth == 0)
                return i;
        }
        return -1;
    }
}
