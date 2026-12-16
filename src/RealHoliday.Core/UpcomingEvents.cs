namespace RealHoliday.Core;

/// <summary>Событие, попавшее в окно показа.</summary>
/// <param name="Age">Возраст (годовщина) на дату показа или null, если его не показывают.</param>
public sealed record ShownEvent(EventRecord Record, int? Age);

/// <summary>События одной даты окна.</summary>
/// <param name="Offset">Сколько дней от сегодня: 0 — сегодня, 7 — через неделю.</param>
public sealed record DayGroup(DateOnly Date, int Offset, IReadOnlyList<ShownEvent> Events);

/// <summary>Выбор событий на сегодня и 7 следующих дней (docs/SPEC.md, раздел 2).</summary>
public static class UpcomingEvents
{
    public const int WindowDays = 8;

    public static IReadOnlyList<DayGroup> Select(IEnumerable<EventRecord> records, DateOnly today, bool onlyToday = false)
    {
        var list = records as IReadOnlyList<EventRecord> ?? records.ToList();
        var groups = new List<DayGroup>();
        var days = onlyToday ? 1 : WindowDays;
        for (var offset = 0; offset < days; offset++)
        {
            var date = today.AddDays(offset);
            var shown = list
                .Where(r => FallsOn(r, date))
                .Select(r => new ShownEvent(r, AgeOn(r, date)))
                .ToList();
            if (shown.Count > 0)
                groups.Add(new DayGroup(date, offset, shown));
        }
        return groups;
    }

    internal static bool FallsOn(EventRecord record, DateOnly date)
    {
        if (record.Day == date.Day && record.Month == date.Month)
            return true;
        // 29.02 в невисокосный год показывается 28.02.
        return record is { Day: 29, Month: 2 }
            && date is { Day: 28, Month: 2 }
            && !DateTime.IsLeapYear(date.Year);
    }

    internal static int? AgeOn(EventRecord record, DateOnly date)
    {
        if (record.Year is not { } year || year < 1000 || year > date.Year)
            return null;
        var age = date.Year - year;
        return age > 0 ? age : null;
    }
}
