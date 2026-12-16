namespace RealHoliday.Core;

/// <summary>Утреннее уведомление из трея: события сегодня и завтра (docs/SPEC.md, 4.4).</summary>
/// <param name="Today">События сегодняшнего дня.</param>
/// <param name="Tomorrow">События завтрашнего дня; пусто в режиме «только сегодня».</param>
public sealed record DailyNotification(DateOnly Date, IReadOnlyList<ShownEvent> Today, IReadOnlyList<ShownEvent> Tomorrow)
{
    /// <summary>Сколько событий сегодняшнего дня показывать в уведомлении, остальные — строкой «и ещё N».</summary>
    public const int MaxTodayEvents = 4;

    /// <summary>Сколько событий перечислять в строке «Завтра: …».</summary>
    public const int MaxTomorrowEvents = 2;

    public bool IsEmpty => Today.Count == 0 && Tomorrow.Count == 0;

    /// <summary>Собирает уведомление; по расписанию его показывают, только если оно не <see cref="IsEmpty"/>.</summary>
    public static DailyNotification Build(IEnumerable<EventRecord> records, DateOnly today, bool onlyToday = false)
    {
        var groups = UpcomingEvents.Select(records, today, onlyToday, days: 1);
        IReadOnlyList<ShownEvent> Events(int offset) => groups.FirstOrDefault(g => g.Offset == offset)?.Events ?? [];
        return new DailyNotification(today, Events(0), Events(1));
    }

    /// <summary>«и ещё 2 события» для событий сегодня, не поместившихся в уведомление; null, если поместились все.</summary>
    public string? MoreToday => Today.Count > MaxTodayEvents ? $"и ещё {RussianText.Events(Today.Count - MaxTodayEvents)}" : null;

    /// <summary>«Завтра: День энергетика, Иван Примеров и ещё 1 событие»; null, если завтра событий нет.</summary>
    public string? TomorrowLine
    {
        get
        {
            if (Tomorrow.Count == 0)
                return null;
            var shown = string.Join(", ", Tomorrow.Take(MaxTomorrowEvents).Select(e => e.Record.Text));
            var rest = Tomorrow.Count - MaxTomorrowEvents;
            return rest > 0 ? $"Завтра: {shown} и ещё {RussianText.Events(rest)}" : $"Завтра: {shown}";
        }
    }
}

/// <summary>Когда показывать утреннее уведомление.</summary>
public static class NotificationSchedule
{
    /// <summary>
    /// Уведомление на день <paramref name="now"/> ещё не обработано и время уже наступило.
    /// Если компьютер включили позже, уведомление показывается при первой проверке после включения.
    /// </summary>
    public static bool IsDue(DateTime now, DateOnly? lastHandled, TimeOnly time) =>
        lastHandled != DateOnly.FromDateTime(now) && TimeOnly.FromDateTime(now) >= time;
}
