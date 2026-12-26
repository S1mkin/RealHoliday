namespace RealHoliday.Core;

/// <summary>Событие, попавшее в окно показа.</summary>
/// <param name="Age">Возраст (годовщина) на дату показа или null, если его не показывают.</param>
public sealed record ShownEvent(EventRecord Record, int? Age)
{
    /// <summary>
    /// Годовщина (день рождения и т. п.) — у записи показывается возраст; иначе это праздник.
    /// По этому признаку выбирается иконка события.
    /// </summary>
    public bool IsAnniversary => Age is not null;

    /// <summary>Крупная строка и подпись под ней.</summary>
    public EventCaption Caption => EventCaption.For(Record);

    /// <summary>Круглая дата — выделяется золотым бейджем.</summary>
    public bool IsJubilee => Age is { } age && Jubilee.Is(age);
}

/// <summary>Круглые даты (docs/SPEC.md, 4.3).</summary>
public static class Jubilee
{
    /// <summary>10, 20, 25, 30, 40, 50, … лет: кратные 10, а также 25 и 75 (кратные 25).</summary>
    public static bool Is(int years) => years >= 10 && (years % 10 == 0 || years % 25 == 0);
}

/// <summary>События одной даты окна.</summary>
/// <param name="Offset">Сколько дней от сегодня: 0 — сегодня, 7 — через неделю.</param>
public sealed record DayGroup(DateOnly Date, int Offset, IReadOnlyList<ShownEvent> Events);

/// <summary>Выбор событий на сегодня и N следующих дней (docs/SPEC.md, раздел 2).</summary>
public static class UpcomingEvents
{
    /// <summary>Сколько дней после сегодняшнего показывается по умолчанию (как в legacy).</summary>
    public const int DefaultDays = 7;

    /// <summary>Периоды, из которых выбирает пользователь.</summary>
    public static IReadOnlyList<int> DayChoices { get; } = [3, 7, 14, 30];

    /// <param name="days">Сколько дней после сегодняшнего: при 7 показываются 8 дат, сегодня и неделя вперёд.</param>
    public static IReadOnlyList<DayGroup> Select(IEnumerable<EventRecord> records, DateOnly today, bool onlyToday = false, int days = DefaultDays)
    {
        if (days < 0)
            throw new ArgumentOutOfRangeException(nameof(days));
        var list = records as IReadOnlyList<EventRecord> ?? records.ToList();
        var groups = new List<DayGroup>();
        var last = onlyToday ? 0 : days;
        for (var offset = 0; offset <= last; offset++)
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

    /// <summary>
    /// Ближайшая дата с событиями после показанного периода, не дальше года вперёд; null, если событий нет.
    /// Нужна пустому окну: видно, что программа работает и когда ждать следующее событие.
    /// </summary>
    public static DayGroup? Next(IEnumerable<EventRecord> records, DateOnly today, int days)
    {
        var list = records as IReadOnlyList<EventRecord> ?? records.ToList();
        for (var offset = days + 1; offset <= 366; offset++)
        {
            var date = today.AddDays(offset);
            var shown = list.Where(r => FallsOn(r, date)).Select(r => new ShownEvent(r, AgeOn(r, date))).ToList();
            if (shown.Count > 0)
                return new DayGroup(date, offset, shown);
        }
        return null;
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
