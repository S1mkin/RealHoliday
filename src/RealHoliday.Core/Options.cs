namespace RealHoliday.Core;

/// <summary>Содержимое option.ini (docs/SPEC.md, раздел 4.1).</summary>
public sealed record Options(IReadOnlyList<string> Files, bool ShowOnlyToday)
{
    public static Options Parse(string content)
    {
        var files = new List<string>();
        var onlyToday = false;
        foreach (var raw in content.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;
            if (line.StartsWith('_'))
            {
                if (line.Equals("_show_holidays_only_today", StringComparison.OrdinalIgnoreCase))
                    onlyToday = true;
                // _charset_UTF-8 и неизвестные служебные строки ни на что не влияют.
                continue;
            }
            files.Add(line);
        }
        return new Options(files, onlyToday);
    }
}
