namespace RealHoliday.Core;

/// <summary>Русские тексты вывода, не зависящие от языка системы (docs/SPEC.md, разделы 2.3 и 3).</summary>
public static class RussianText
{
    private static readonly string[] MonthsGenitive =
        ["января", "февраля", "марта", "апреля", "мая", "июня",
         "июля", "августа", "сентября", "октября", "ноября", "декабря"];

    public static string YearsWord(int n)
    {
        var mod100 = Math.Abs(n) % 100;
        var mod10 = mod100 % 10;
        if (mod100 is >= 11 and <= 14)
            return "лет";
        return mod10 switch
        {
            1 => "год",
            >= 2 and <= 4 => "года",
            _ => "лет",
        };
    }

    public static string Age(int n) => $"{n} {YearsWord(n)}";

    public static string WeekdayAccusative(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "В понедельник",
        DayOfWeek.Tuesday => "Во вторник",
        DayOfWeek.Wednesday => "В среду",
        DayOfWeek.Thursday => "В четверг",
        DayOfWeek.Friday => "В пятницу",
        DayOfWeek.Saturday => "В субботу",
        _ => "В воскресенье",
    };

    public static string MonthGenitive(int month) => MonthsGenitive[month - 1];

    public static string WeekdayNominative(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "понедельник",
        DayOfWeek.Tuesday => "вторник",
        DayOfWeek.Wednesday => "среда",
        DayOfWeek.Thursday => "четверг",
        DayOfWeek.Friday => "пятница",
        DayOfWeek.Saturday => "суббота",
        _ => "воскресенье",
    };

    /// <summary>Заголовок карточки даты: «Сегодня», «Завтра», «Через 3 дня», «Через 5 дней», «Через неделю».</summary>
    public static string RelativeDay(int offset) => offset switch
    {
        0 => "Сегодня",
        1 => "Завтра",
        7 => "Через неделю",
        >= 2 and <= 4 => $"Через {offset} дня",
        _ => $"Через {offset} дней",
    };

    /// <summary>Пустое состояние окна новой версии (в текстовом выводе — <see cref="ReportFormatter.NoEvents"/>).</summary>
    public const string NoUpcomingEvents = "Нет событий на ближайшие 7 дней";

    /// <summary>Подпись даты в карточке: «суббота, 19 декабря».</summary>
    public static string DateCaption(DateOnly date) =>
        $"{WeekdayNominative(date.DayOfWeek)}, {date.Day} {MonthGenitive(date.Month)}";

    /// <summary>Заголовок окна: «Сегодня: среда 16 декабря».</summary>
    public static string TodayTitle(DateOnly today) =>
        $"Сегодня: {WeekdayNominative(today.DayOfWeek)} {today.Day} {MonthGenitive(today.Month)}";

    /// <summary>Заголовок даты: «СЕГОДНЯ», «ЗАВТРА», «В пятницу 5 января, через 2 дня» … «через неделю».</summary>
    public static string DayHeader(DateOnly date, int offset)
    {
        switch (offset)
        {
            case 0: return "СЕГОДНЯ";
            case 1: return "ЗАВТРА";
        }
        var distance = offset switch
        {
            7 => "через неделю",
            >= 2 and <= 4 => $"через {offset} дня",
            _ => $"через {offset} дней",
        };
        return $"{WeekdayAccusative(date.DayOfWeek)} {date.Day} {MonthGenitive(date.Month)}, {distance}";
    }
}
