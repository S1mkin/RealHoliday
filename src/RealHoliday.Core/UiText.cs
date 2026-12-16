namespace RealHoliday.Core;

/// <summary>
/// Тексты интерфейса на языке пользователя (docs/SPEC.md, 4.6). Русский — для русского языка системы,
/// английский — для всех остальных. Дни недели, месяцы и склонения заданы явно и не зависят от настроек ОС.
/// </summary>
public abstract class UiText
{
    public static UiText Russian { get; } = new RussianUiText();
    public static UiText English { get; } = new EnglishUiText();

    /// <summary>Двухбуквенный код языка: «ru», «en».</summary>
    public abstract string Language { get; }

    /// <summary>Тексты для языка с кодом ISO 639-1 («ru», «en», «de» …); неизвестный язык — английский.</summary>
    public static UiText For(string? language) =>
        string.Equals(language?.Trim(), "ru", StringComparison.OrdinalIgnoreCase) ? Russian : English;

    // Карточки и заголовок окна.

    /// <summary>«Сегодня», «Завтра», «Через 3 дня», «Через неделю».</summary>
    public abstract string RelativeDay(int offset);

    /// <summary>«суббота, 19 декабря».</summary>
    public abstract string DateCaption(DateOnly date);

    /// <summary>День недели под заголовком карточки: «суббота».</summary>
    public abstract string Weekday(DateOnly date);

    /// <summary>Месяц на листке календаря: «ДЕК».</summary>
    public abstract string MonthShort(int month);

    /// <summary>Заголовок окна: «Сегодня: среда 16 декабря».</summary>
    public abstract string WindowTitle(DateOnly today);

    /// <summary>Возраст в бейдже: «36 лет».</summary>
    public abstract string Age(int years);

    /// <summary>Период в выпадающем списке: «7 дней».</summary>
    public abstract string Days(int days);

    public abstract string NoUpcomingEvents(int days);
    public abstract string NoEventsToday { get; }
    public abstract string PeriodLabel { get; }
    public abstract string PeriodTip { get; }
    public abstract string Ok { get; }
    public abstract string OkTip { get; }
    public abstract string LinkTip { get; }

    // Уведомление.

    public abstract string Today { get; }
    public abstract string NotificationTitle { get; }
    public abstract string Close { get; }

    /// <summary>«и ещё 2 события» для событий сегодня, не поместившихся в уведомление; null, если поместились все.</summary>
    public string? MoreToday(DailyNotification n) => n.TodayOverflow > 0 ? MoreEvents(n.TodayOverflow) : null;

    /// <summary>«Завтра: День энергетика, Иван Примеров и ещё 1 событие»; null, если завтра событий нет.</summary>
    public string? TomorrowLine(DailyNotification n)
    {
        if (n.Tomorrow.Count == 0)
            return null;
        var shown = string.Join(", ", n.Tomorrow.Take(DailyNotification.MaxTomorrowEvents).Select(e => e.Record.Text));
        return n.TomorrowOverflow > 0
            ? $"{TomorrowPrefix} {shown} {MoreEvents(n.TomorrowOverflow)}"
            : $"{TomorrowPrefix} {shown}";
    }

    protected abstract string TomorrowPrefix { get; }
    protected abstract string MoreEvents(int count);

    // Меню трея.

    public abstract string MenuFontSize { get; }
    public abstract string MenuNotifications { get; }
    public abstract string MenuShowNotification { get; }
    public abstract string MenuAutostart { get; }
    public abstract string MenuExit { get; }

    /// <summary>Название размера шрифта из <see cref="WindowSettings.FontPresets"/> по его номеру.</summary>
    public abstract string FontPresetName(int index);

    // Сообщения о проблемах с файлами.

    public string Format(LoadMessage message) => message.Kind switch
    {
        LoadMessageKind.UnparsedLine => UnparsedLine(message.Subject, message.Line, message.Detail),
        LoadMessageKind.NoEventFiles => NoEventFiles(message.Subject),
        LoadMessageKind.FileNotFound => FileNotFound(message.Subject),
        _ => FileReadError(message.Subject, message.Detail),
    };

    protected abstract string UnparsedLine(string file, int line, string text);
    protected abstract string NoEventFiles(string optionsFile);
    protected abstract string FileNotFound(string path);
    protected abstract string FileReadError(string path, string error);
}

internal sealed class RussianUiText : UiText
{
    private static readonly string[] FontPresets = ["Мелкий", "Обычный", "Крупный", "Очень крупный"];

    private static readonly string[] MonthsShort =
        ["ЯНВ", "ФЕВ", "МАР", "АПР", "МАЙ", "ИЮН", "ИЮЛ", "АВГ", "СЕН", "ОКТ", "НОЯ", "ДЕК"];

    public override string Language => "ru";

    public override string RelativeDay(int offset) => offset switch
    {
        0 => "Сегодня",
        1 => "Завтра",
        _ => $"Через {RussianText.Distance(offset)}",
    };

    public override string DateCaption(DateOnly date) =>
        $"{RussianText.WeekdayNominative(date.DayOfWeek)}, {date.Day} {RussianText.MonthGenitive(date.Month)}";

    public override string Weekday(DateOnly date) => RussianText.WeekdayNominative(date.DayOfWeek);
    public override string MonthShort(int month) => MonthsShort[month - 1];

    public override string WindowTitle(DateOnly today) =>
        $"Сегодня: {RussianText.WeekdayNominative(today.DayOfWeek)} {today.Day} {RussianText.MonthGenitive(today.Month)}";

    public override string Age(int years) => RussianText.Age(years);
    public override string Days(int days) => RussianText.Days(days);
    public override string NoUpcomingEvents(int days) => $"Нет событий на ближайшие {RussianText.Days(days)}";
    public override string NoEventsToday => "Сегодня событий нет";
    public override string PeriodLabel => "Ближайшие";
    public override string PeriodTip => "Сколько дней вперёд показывать";
    public override string Ok => "ОК";
    public override string OkTip => "Свернуть в трей (Enter)";
    public override string LinkTip => "Открыть сайт в браузере";

    public override string Today => "Сегодня";
    public override string NotificationTitle => "RealHoliday — уведомление";
    public override string Close => "Закрыть";
    protected override string TomorrowPrefix => "Завтра:";
    protected override string MoreEvents(int count) => $"и ещё {RussianText.Events(count)}";

    public override string MenuFontSize => "Размер шрифта";
    public override string MenuNotifications => "Уведомлять по утрам";
    public override string MenuShowNotification => "Показать уведомление";
    public override string MenuAutostart => "Запускать вместе с Windows";
    public override string MenuExit => "Выход";
    public override string FontPresetName(int index) => FontPresets[index];

    protected override string UnparsedLine(string file, int line, string text) => $"{file}, строка {line}: не удалось разобрать запись «{text}»";
    protected override string NoEventFiles(string optionsFile) => $"В {optionsFile} не указано ни одного файла событий";
    protected override string FileNotFound(string path) => $"Не найден файл событий: {path}";
    protected override string FileReadError(string path, string error) => $"Не удалось прочитать файл {path}: {error}";
}

internal sealed class EnglishUiText : UiText
{
    private static readonly string[] FontPresets = ["Small", "Normal", "Large", "Extra large"];

    private static readonly string[] Months =
        ["January", "February", "March", "April", "May", "June",
         "July", "August", "September", "October", "November", "December"];

    public override string Language => "en";

    // DayOfWeek.ToString() даёт английские названия без учёта культуры.
    public override string Weekday(DateOnly date) => date.DayOfWeek.ToString();
    public override string MonthShort(int month) => Months[month - 1][..3].ToUpperInvariant();

    private static string Plural(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

    public override string RelativeDay(int offset) => offset switch
    {
        0 => "Today",
        1 => "Tomorrow",
        7 => "In a week",
        _ => $"In {Plural(offset, "day", "days")}",
    };

    public override string DateCaption(DateOnly date) => $"{Weekday(date)}, {Months[date.Month - 1]} {date.Day}";
    public override string WindowTitle(DateOnly today) => $"Today: {DateCaption(today)}";
    public override string Age(int years) => Plural(years, "year", "years");
    public override string Days(int days) => Plural(days, "day", "days");
    public override string NoUpcomingEvents(int days) => $"No events in the next {Days(days)}";
    public override string NoEventsToday => "No events today";
    public override string PeriodLabel => "Next";
    public override string PeriodTip => "How many days ahead to show";
    public override string Ok => "OK";
    public override string OkTip => "Hide to tray (Enter)";
    public override string LinkTip => "Open the website in a browser";

    public override string Today => "Today";
    public override string NotificationTitle => "RealHoliday — notification";
    public override string Close => "Close";
    protected override string TomorrowPrefix => "Tomorrow:";
    protected override string MoreEvents(int count) => $"and {count} more";

    public override string MenuFontSize => "Font size";
    public override string MenuNotifications => "Morning notifications";
    public override string MenuShowNotification => "Show notification";
    public override string MenuAutostart => "Start with Windows";
    public override string MenuExit => "Exit";
    public override string FontPresetName(int index) => FontPresets[index];

    protected override string UnparsedLine(string file, int line, string text) => $"{file}, line {line}: could not parse \"{text}\"";
    protected override string NoEventFiles(string optionsFile) => $"{optionsFile} does not list any event files";
    protected override string FileNotFound(string path) => $"Event file not found: {path}";
    protected override string FileReadError(string path, string error) => $"Could not read {path}: {error}";
}
