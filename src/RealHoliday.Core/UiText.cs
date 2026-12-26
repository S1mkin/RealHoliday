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

    /// <summary>Подпись над карточкой ближайшего события, когда в выбранном периоде пусто.</summary>
    public abstract string NextEvent { get; }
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
        var shown = string.Join(", ", n.Tomorrow.Take(DailyNotification.MaxTomorrowEvents).Select(e => e.Caption.Title));
        return n.TomorrowOverflow > 0
            ? $"{TomorrowPrefix} {shown} {MoreEvents(n.TomorrowOverflow)}"
            : $"{TomorrowPrefix} {shown}";
    }

    /// <summary>Самая длинная подсказка значка в трее: с более длинной .NET Framework выбрасывает исключение.</summary>
    public const int MaxTrayTip = 63;

    /// <summary>
    /// Подсказка значка в трее: «Сегодня: Мел Гибсон, 70 лет и ещё 2 события», без событий сегодня — «Завтра: …»,
    /// иначе «Сегодня событий нет». Длинное название сокращается, возраст и число событий остаются.
    /// </summary>
    public string TrayTip(DailyNotification n)
    {
        var (prefix, events) = n.Today.Count > 0 ? (TodayPrefix, n.Today) : (TomorrowPrefix, n.Tomorrow);
        if (events.Count == 0)
            return NoEventsToday;
        var tail = (events[0].Age is { } age ? $", {Age(age)}" : "") + (events.Count > 1 ? $" {MoreEvents(events.Count - 1)}" : "");
        var title = events[0].Caption.Title;
        var room = MaxTrayTip - prefix.Length - 1 - tail.Length;
        if (title.Length > room)
        {
            var end = room - 1;
            // Не разрезать символ из двух частей (эмодзи).
            if (char.IsHighSurrogate(title[end - 1]))
                end--;
            title = title.Substring(0, end).TrimEnd() + "…";
        }
        return $"{prefix} {title}{tail}";
    }

    protected abstract string TodayPrefix { get; }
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

    // Окно настроек.

    /// <summary>Языки в списке выбора: код и название на самом этом языке.</summary>
    public static IReadOnlyList<KeyValuePair<string, string>> Languages { get; } =
        [new("ru", "Русский"), new("en", "English")];

    public abstract string MenuSettings { get; }
    public abstract string SettingsTip { get; }
    public abstract string SettingsTitle { get; }
    public abstract string SectionFiles { get; }
    public abstract string SectionNotifications { get; }
    public abstract string SectionAppearance { get; }
    public abstract string SectionStartup { get; }
    public abstract string AddFile { get; }
    public abstract string AddFileTitle { get; }
    public abstract string TextFilesFilter { get; }
    public abstract string OpenFile { get; }
    public abstract string RemoveFileTip { get; }
    public abstract string MoveUpTip { get; }
    public abstract string MoveDownTip { get; }
    public abstract string FilesHint { get; }
    public abstract string NoFiles { get; }

    /// <summary>Строка состояния файла: «102 события», «файл не найден», «2 события · строк с ошибками: 1».</summary>
    public string FileStatusLine(FileStatus status)
    {
        if (!status.Found)
            return status.Problems.Any(p => p.Kind == LoadMessageKind.FileReadError) ? FileUnreadable : FileMissing;
        var unparsed = status.Problems.Count(p => p.Kind == LoadMessageKind.UnparsedLine);
        return unparsed > 0 ? $"{EventCount(status.Events)} · {UnparsedLines(unparsed)}" : EventCount(status.Events);
    }

    protected abstract string FileMissing { get; }
    protected abstract string FileUnreadable { get; }
    protected abstract string EventCount(int count);
    protected abstract string UnparsedLines(int count);

    public abstract string OptionsSaveError(string error);
    public abstract string OptionsReadError(string error);
    public abstract string OnlyToday { get; }
    public abstract string NotificationsToggle { get; }
    public abstract string NotifyTime { get; }
    public abstract string NotifyTimeHint { get; }
    public abstract string Theme { get; }
    public abstract string ThemeSystem { get; }
    public abstract string ThemeLight { get; }
    public abstract string ThemeDark { get; }
    public abstract string Seasonal { get; }
    public abstract string SeasonalHint { get; }
    public abstract string LanguageLabel { get; }
    public abstract string LanguageSystem { get; }
    public abstract string Done { get; }
    public abstract string AppliedImmediately { get; }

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
    public override string NextEvent => "Следующее событие";
    public override string PeriodLabel => "Ближайшие";
    public override string PeriodTip => "Сколько дней вперёд показывать";
    public override string Ok => "ОК";
    public override string OkTip => "Свернуть в трей (Enter)";
    public override string LinkTip => "Открыть сайт в браузере";

    public override string Today => "Сегодня";
    public override string NotificationTitle => "RealHoliday — уведомление";
    public override string Close => "Закрыть";
    protected override string TodayPrefix => "Сегодня:";
    protected override string TomorrowPrefix => "Завтра:";
    protected override string MoreEvents(int count) => $"и ещё {RussianText.Events(count)}";

    public override string MenuFontSize => "Размер шрифта";
    public override string MenuNotifications => "Уведомлять по утрам";
    public override string MenuShowNotification => "Показать уведомление";
    public override string MenuAutostart => "Запускать вместе с Windows";
    public override string MenuExit => "Выход";
    public override string FontPresetName(int index) => FontPresets[index];

    public override string MenuSettings => "Настройки…";
    public override string SettingsTip => "Настройки";
    public override string SettingsTitle => "Настройки RealHoliday";
    public override string SectionFiles => "Списки событий";
    public override string SectionNotifications => "Уведомления";
    public override string SectionAppearance => "Внешний вид";
    public override string SectionStartup => "Запуск";
    public override string AddFile => "Добавить файл…";
    public override string AddFileTitle => "Добавить список событий";
    public override string TextFilesFilter => "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*";
    public override string OpenFile => "Открыть";
    public override string RemoveFileTip => "Убрать из списка (сам файл не удаляется)";
    public override string MoveUpTip => "Выше";
    public override string MoveDownTip => "Ниже";
    public override string FilesHint => "События одного дня идут в порядке файлов. Список хранится в option.ini рядом с программой.";
    public override string NoFiles => "Нет ни одного файла — добавьте список событий.";
    protected override string FileMissing => "файл не найден";
    protected override string FileUnreadable => "не удалось прочитать файл";
    protected override string EventCount(int count) => RussianText.Events(count);
    protected override string UnparsedLines(int count) => $"строк с ошибками: {count}";
    public override string OptionsSaveError(string error) => $"Не удалось сохранить option.ini: {error}";
    public override string OptionsReadError(string error) => $"Не удалось прочитать option.ini: {error} Список можно будет изменить, когда файл станет доступен.";
    public override string OnlyToday => "Показывать только события сегодня";
    public override string NotificationsToggle => "Утреннее уведомление о событиях сегодня и завтра";
    public override string NotifyTime => "Время уведомления";
    public override string NotifyTimeHint => "Показывается, если окно спрятано в трей";
    public override string Theme => "Тема";
    public override string ThemeSystem => "Как в Windows";
    public override string ThemeLight => "Светлая";
    public override string ThemeDark => "Тёмная";
    public override string Seasonal => "Праздничное оформление";
    public override string SeasonalHint => "Гирлянда и снег с 20 декабря по 10 января";
    public override string LanguageLabel => "Язык";
    public override string LanguageSystem => "Как в Windows";
    public override string Done => "Готово";
    public override string AppliedImmediately => "Изменения применяются сразу";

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
    public override string NextEvent => "Next event";
    public override string PeriodLabel => "Next";
    public override string PeriodTip => "How many days ahead to show";
    public override string Ok => "OK";
    public override string OkTip => "Hide to tray (Enter)";
    public override string LinkTip => "Open the website in a browser";

    public override string Today => "Today";
    public override string NotificationTitle => "RealHoliday — notification";
    public override string Close => "Close";
    protected override string TodayPrefix => "Today:";
    protected override string TomorrowPrefix => "Tomorrow:";
    protected override string MoreEvents(int count) => $"and {count} more";

    public override string MenuFontSize => "Font size";
    public override string MenuNotifications => "Morning notifications";
    public override string MenuShowNotification => "Show notification";
    public override string MenuAutostart => "Start with Windows";
    public override string MenuExit => "Exit";
    public override string FontPresetName(int index) => FontPresets[index];

    public override string MenuSettings => "Settings…";
    public override string SettingsTip => "Settings";
    public override string SettingsTitle => "RealHoliday settings";
    public override string SectionFiles => "Event lists";
    public override string SectionNotifications => "Notifications";
    public override string SectionAppearance => "Appearance";
    public override string SectionStartup => "Startup";
    public override string AddFile => "Add file…";
    public override string AddFileTitle => "Add an event list";
    public override string TextFilesFilter => "Text files (*.txt)|*.txt|All files (*.*)|*.*";
    public override string OpenFile => "Open";
    public override string RemoveFileTip => "Remove from the list (the file itself is kept)";
    public override string MoveUpTip => "Move up";
    public override string MoveDownTip => "Move down";
    public override string FilesHint => "Events of the same day follow the order of the files. The list is kept in option.ini next to the program.";
    public override string NoFiles => "No files yet — add an event list.";
    protected override string FileMissing => "file not found";
    protected override string FileUnreadable => "cannot read the file";
    protected override string EventCount(int count) => count == 1 ? "1 event" : $"{count} events";
    protected override string UnparsedLines(int count) => count == 1 ? "1 line not recognized" : $"{count} lines not recognized";
    public override string OptionsSaveError(string error) => $"Could not save option.ini: {error}";
    public override string OptionsReadError(string error) => $"Could not read option.ini: {error} The list can be changed once the file is available again.";
    public override string OnlyToday => "Show only today's events";
    public override string NotificationsToggle => "Morning notification about today's and tomorrow's events";
    public override string NotifyTime => "Notification time";
    public override string NotifyTimeHint => "Shown when the window is hidden in the tray";
    public override string Theme => "Theme";
    public override string ThemeSystem => "As in Windows";
    public override string ThemeLight => "Light";
    public override string ThemeDark => "Dark";
    public override string Seasonal => "Festive decorations";
    public override string SeasonalHint => "Lights and snow from December 20 to January 10";
    public override string LanguageLabel => "Language";
    public override string LanguageSystem => "As in Windows";
    public override string Done => "Done";
    public override string AppliedImmediately => "Changes apply immediately";

    protected override string UnparsedLine(string file, int line, string text) => $"{file}, line {line}: could not parse \"{text}\"";
    protected override string NoEventFiles(string optionsFile) => $"{optionsFile} does not list any event files";
    protected override string FileNotFound(string path) => $"Event file not found: {path}";
    protected override string FileReadError(string path, string error) => $"Could not read {path}: {error}";
}
