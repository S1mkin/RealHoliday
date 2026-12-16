namespace RealHoliday.Core;

/// <summary>Текстовое представление списка событий (строки разделены \n).</summary>
public static class ReportFormatter
{
    public const string NoEvents = "НЕТ СОБЫТИЙ";

    public static string Format(IReadOnlyList<DayGroup> groups)
    {
        if (groups.Count == 0)
            return NoEvents;

        var lines = new List<string>();
        foreach (var group in groups)
        {
            if (lines.Count > 0)
                lines.Add("");
            lines.Add(RussianText.DayHeader(group.Date, group.Offset));
            foreach (var shown in group.Events)
            {
                lines.Add(shown.Record.Text);
                if (shown.Age is { } age)
                    lines.Add($"::: {RussianText.Age(age)} :::");
            }
        }
        return string.Join('\n', lines);
    }
}
