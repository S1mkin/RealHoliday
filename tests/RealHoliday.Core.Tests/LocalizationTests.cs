using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Язык интерфейса: выбор и английские тексты (docs/SPEC.md, 4.6).</summary>
public class LocalizationTests
{
    private static readonly UiText En = UiText.English;

    [Theory]
    [InlineData("ru", "ru"), InlineData("RU", "ru"), InlineData(" ru ", "ru")]
    [InlineData("en", "en"), InlineData("de", "en"), InlineData("uk", "en"), InlineData("", "en"), InlineData(null, "en")]
    public void LanguageChoice(string? code, string expected) => Assert.Equal(expected, UiText.For(code).Language);

    [Theory]
    [InlineData(0, "Today"), InlineData(1, "Tomorrow"), InlineData(2, "In 2 days"), InlineData(7, "In a week"), InlineData(21, "In 21 days")]
    public void RelativeDay(int offset, string expected) => Assert.Equal(expected, En.RelativeDay(offset));

    [Fact]
    public void Dates()
    {
        Assert.Equal("Saturday, December 19", En.DateCaption(new DateOnly(2026, 12, 19)));
        Assert.Equal("Tuesday, January 5", En.DateCaption(new DateOnly(2027, 1, 5)));
        Assert.Equal("Today: Wednesday, December 16", En.WindowTitle(new DateOnly(2026, 12, 16)));
    }

    /// <summary>Листок календаря и день недели в заголовке карточки.</summary>
    [Fact]
    public void CalendarLeafTexts()
    {
        Assert.Equal(["JAN", "FEB", "MAR", "APR", "MAY", "JUN", "JUL", "AUG", "SEP", "OCT", "NOV", "DEC"],
            Enumerable.Range(1, 12).Select(En.MonthShort));
        Assert.Equal(["ЯНВ", "ФЕВ", "МАР", "АПР", "МАЙ", "ИЮН", "ИЮЛ", "АВГ", "СЕН", "ОКТ", "НОЯ", "ДЕК"],
            Enumerable.Range(1, 12).Select(UiText.Russian.MonthShort));
        Assert.Equal("Saturday", En.Weekday(new DateOnly(2026, 12, 19)));
        Assert.Equal("суббота", UiText.Russian.Weekday(new DateOnly(2026, 12, 19)));
    }

    [Theory]
    [InlineData(1, "1 year"), InlineData(2, "2 years"), InlineData(21, "21 years"), InlineData(36, "36 years")]
    public void Age(int years, string expected) => Assert.Equal(expected, En.Age(years));

    [Fact]
    public void Periods()
    {
        Assert.Equal(["3 days", "7 days", "14 days", "30 days"], UpcomingEvents.DayChoices.Select(En.Days));
        Assert.Equal("No events in the next 7 days", En.NoUpcomingEvents(7));
    }

    [Fact]
    public void NotificationLines()
    {
        var today = new DateOnly(2026, 12, 16);
        var records = Enumerable.Range(1, 6).Select(i => new EventRecord(16, 12, null, $"Today {i}", "t", i))
            .Concat(Enumerable.Range(1, 3).Select(i => new EventRecord(17, 12, null, $"Tomorrow {i}", "t", i)));
        var n = DailyNotification.Build(records, today);
        Assert.Equal("and 2 more", En.MoreToday(n));
        Assert.Equal("Tomorrow: Tomorrow 1, Tomorrow 2 and 1 more", En.TomorrowLine(n));
    }

    public static TheoryData<LoadMessage, string, string> Messages => new()
    {
        { new(LoadMessageKind.UnparsedLine, "Holiday.txt", 4, "bad line"),
            "Holiday.txt, строка 4: не удалось разобрать запись «bad line»", "Holiday.txt, line 4: could not parse \"bad line\"" },
        { new(LoadMessageKind.NoEventFiles, "option.ini"),
            "В option.ini не указано ни одного файла событий", "option.ini does not list any event files" },
        { new(LoadMessageKind.FileNotFound, @"C:\x.txt"), @"Не найден файл событий: C:\x.txt", @"Event file not found: C:\x.txt" },
        { new(LoadMessageKind.FileReadError, @"C:\x.txt", Detail: "locked"), @"Не удалось прочитать файл C:\x.txt: locked", @"Could not read C:\x.txt: locked" },
    };

    [Theory]
    [MemberData(nameof(Messages))]
    public void LoadMessages(LoadMessage message, string russian, string english)
    {
        Assert.Equal(russian, UiText.Russian.Format(message));
        Assert.Equal(english, En.Format(message));
    }

    [Fact]
    public void EveryFontPresetHasAName()
    {
        foreach (var text in new[] { UiText.Russian, En })
            Assert.All(Enumerable.Range(0, WindowSettings.FontPresets.Count), i => Assert.False(string.IsNullOrWhiteSpace(text.FontPresetName(i))));
    }

    /// <summary>В английском интерфейсе не должно остаться ни одной русской буквы.</summary>
    [Fact]
    public void EnglishHasNoCyrillic()
    {
        var day = new DateOnly(2026, 12, 16);
        var texts = new List<string>
        {
            En.PeriodLabel, En.PeriodTip, En.Ok, En.OkTip, En.LinkTip, En.Today, En.NotificationTitle, En.Close,
            En.NoEventsToday, En.MenuFontSize, En.MenuNotifications, En.MenuShowNotification, En.MenuAutostart, En.MenuExit,
            En.WindowTitle(day), En.NoUpcomingEvents(30),
        };
        texts.AddRange(Enumerable.Range(0, 31).Select(En.RelativeDay));
        texts.AddRange(Enumerable.Range(0, 7).Select(i => En.DateCaption(day.AddDays(i))));
        texts.AddRange(Enumerable.Range(1, 12).Select(m => En.DateCaption(new DateOnly(2026, m, 1))));
        texts.AddRange(Enumerable.Range(1, 12).Select(En.MonthShort));
        texts.AddRange(Enumerable.Range(0, 7).Select(i => En.Weekday(day.AddDays(i))));
        texts.AddRange(Enumerable.Range(0, WindowSettings.FontPresets.Count).Select(En.FontPresetName));
        texts.AddRange(Messages.Select(row => En.Format(row.Data.Item1)));
        Assert.All(texts, t => Assert.DoesNotMatch("[А-Яа-яЁё]", t));
    }

    [Theory]
    [InlineData("""{"language": "EN"}""", "en")]
    [InlineData("""{"language": "ru"}""", "ru")]
    [InlineData("""{"language": "english"}""", null)]
    [InlineData("""{"language": ""}""", null)]
    [InlineData("""{}""", null)]
    public void LanguageSetting(string json, string? expected) => Assert.Equal(expected, WindowSettings.Parse(json).Language);

    [Fact]
    public void LanguageSettingRoundTrip()
    {
        var settings = WindowSettings.Default with { Language = "en" };
        Assert.Equal(settings, WindowSettings.Parse(settings.ToJson()));
        Assert.DoesNotContain("language", WindowSettings.Default.ToJson());
    }
}
