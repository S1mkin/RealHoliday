namespace RealHoliday.Core;

public enum ReportLineKind
{
    /// <summary>Заголовок даты; цвет зависит от <see cref="ReportLine.Offset"/>.</summary>
    Header,
    EventText,
    /// <summary>«::: 37 лет :::».</summary>
    Age,
    /// <summary>«***» между событиями одной даты.</summary>
    Separator,
    /// <summary>Пустая строка между датами.</summary>
    Blank,
    NoEvents,
}

/// <param name="Offset">Для заголовка: сколько дней от сегодня; для остальных строк — -1.</param>
public sealed record ReportLine(ReportLineKind Kind, string Text, int Offset = -1);

/// <summary>Строки отчёта с разметкой для интерфейса; раскладка как в legacy-версии.</summary>
public static class ReportLines
{
    public const string SeparatorText = "***";

    public static IReadOnlyList<ReportLine> Build(IReadOnlyList<DayGroup> groups)
    {
        if (groups.Count == 0)
            return [new ReportLine(ReportLineKind.NoEvents, ReportFormatter.NoEvents)];

        var lines = new List<ReportLine>();
        foreach (var group in groups)
        {
            if (lines.Count > 0)
                lines.Add(new ReportLine(ReportLineKind.Blank, ""));
            lines.Add(new ReportLine(ReportLineKind.Header, RussianText.DayHeader(group.Date, group.Offset), group.Offset));
            for (var i = 0; i < group.Events.Count; i++)
            {
                if (i > 0)
                    lines.Add(new ReportLine(ReportLineKind.Separator, SeparatorText));
                var shown = group.Events[i];
                lines.Add(new ReportLine(ReportLineKind.EventText, shown.Record.Text));
                if (shown.Age is { } age)
                    lines.Add(new ReportLine(ReportLineKind.Age, $"::: {RussianText.Age(age)} :::"));
            }
        }
        return lines;
    }
}
