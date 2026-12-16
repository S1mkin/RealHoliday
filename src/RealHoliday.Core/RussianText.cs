namespace RealHoliday.Core;

/// <summary>Русские слова и склонения: для <see cref="UiText.Russian"/> и текстового вывода legacy (docs/SPEC.md, раздел 3).</summary>
public static class RussianText
{
    private static readonly string[] MonthsGenitive =
        ["января", "февраля", "марта", "апреля", "мая", "июня",
         "июля", "августа", "сентября", "октября", "ноября", "декабря"];

    /// <summary>Форма слова после числа: 1 год, 2 года, 5 лет, 11 лет, 21 год.</summary>
    private static string Plural(int n, string one, string few, string many)
    {
        var mod100 = Math.Abs(n) % 100;
        var mod10 = mod100 % 10;
        if (mod100 is >= 11 and <= 14)
            return many;
        return mod10 switch
        {
            1 => one,
            >= 2 and <= 4 => few,
            _ => many,
        };
    }

    public static string YearsWord(int n) => Plural(n, "год", "года", "лет");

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

    public static string DaysWord(int n) => Plural(n, "день", "дня", "дней");

    /// <summary>«1 событие», «3 события», «5 событий».</summary>
    public static string Events(int n) => $"{n} {Plural(n, "событие", "события", "событий")}";

    /// <summary>«3 дня», «7 дней», «21 день».</summary>
    public static string Days(int n) => $"{n} {DaysWord(n)}";

    /// <summary>«неделю» для 7, иначе «N дней» — продолжение для «через …».</summary>
    internal static string Distance(int offset) => offset == 7 ? "неделю" : Days(offset);

    /// <summary>Заголовок даты: «СЕГОДНЯ», «ЗАВТРА», «В пятницу 5 января, через 2 дня» … «через неделю».</summary>
    public static string DayHeader(DateOnly date, int offset)
    {
        switch (offset)
        {
            case 0: return "СЕГОДНЯ";
            case 1: return "ЗАВТРА";
        }
        return $"{WeekdayAccusative(date.DayOfWeek)} {date.Day} {MonthGenitive(date.Month)}, через {Distance(offset)}";
    }
}
