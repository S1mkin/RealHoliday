using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Модель интерфейса: подписи карточек, заголовок окна, настройки окна.</summary>
public class UiModelTests
{
    [Theory]
    [InlineData(0, "Сегодня"), InlineData(1, "Завтра"), InlineData(2, "Через 2 дня"), InlineData(4, "Через 4 дня")]
    [InlineData(5, "Через 5 дней"), InlineData(6, "Через 6 дней"), InlineData(7, "Через неделю")]
    [InlineData(11, "Через 11 дней"), InlineData(14, "Через 14 дней"), InlineData(21, "Через 21 день")]
    [InlineData(22, "Через 22 дня"), InlineData(30, "Через 30 дней")]
    public void RelativeDay(int offset, string expected) => Assert.Equal(expected, UiText.Russian.RelativeDay(offset));

    [Theory]
    [InlineData(2026, 12, 19, "суббота, 19 декабря")]
    [InlineData(2027, 1, 5, "вторник, 5 января")] // число без ведущего нуля
    public void DateCaption(int year, int month, int day, string expected) =>
        Assert.Equal(expected, UiText.Russian.DateCaption(new DateOnly(year, month, day)));

    [Theory]
    [InlineData(3, "Нет событий на ближайшие 3 дня"), InlineData(7, "Нет событий на ближайшие 7 дней")]
    [InlineData(14, "Нет событий на ближайшие 14 дней"), InlineData(30, "Нет событий на ближайшие 30 дней")]
    public void NoUpcomingEventsText(int days, string expected) =>
        Assert.Equal(expected, UiText.Russian.NoUpcomingEvents(days));

    [Theory]
    [InlineData(10, true), InlineData(20, true), InlineData(25, true), InlineData(50, true), InlineData(75, true), InlineData(100, true)]
    [InlineData(1, false), InlineData(5, false), InlineData(9, false), InlineData(15, false), InlineData(36, false), InlineData(51, false)]
    public void Jubilee_RoundDates(int years, bool expected) => Assert.Equal(expected, Jubilee.Is(years));

    /// <summary>Иконка и золотой бейдж выбираются по возрасту: с ним — годовщина, без него — праздник.</summary>
    [Fact]
    public void EventKind()
    {
        var today = new DateOnly(2026, 12, 16);
        var records = new[]
        {
            new EventRecord(16, 12, null, "Праздник", "t", 1),
            new EventRecord(16, 12, 1976, "Иван Примеров, 1976", "t", 2),
            new EventRecord(16, 12, 1990, "Анна Образцова, 1990", "t", 3),
        };
        var events = UpcomingEvents.Select(records, today, onlyToday: true).Single().Events;
        Assert.Equal([false, true, true], events.Select(e => e.IsAnniversary));
        Assert.Equal([false, true, false], events.Select(e => e.IsJubilee));
    }

    [Fact]
    public void DayChoicesAreReadable() =>
        Assert.Equal(["3 дня", "7 дней", "14 дней", "30 дней"], UpcomingEvents.DayChoices.Select(RussianText.Days));

    [Theory]
    [InlineData(3, 4), InlineData(7, 8), InlineData(14, 15), InlineData(30, 31)]
    public void WindowCoversTodayAndNDays(int days, int dates)
    {
        var today = new DateOnly(2026, 12, 16);
        // По событию на каждую дату с запасом: в окно попадают ровно days + 1 дат.
        var records = Enumerable.Range(0, 40)
            .Select(i => today.AddDays(i))
            .Select((d, i) => new EventRecord(d.Day, d.Month, null, $"Событие {i}", "test", i + 1))
            .ToList();
        var groups = UpcomingEvents.Select(records, today, days: days);
        Assert.Equal(dates, groups.Count);
        Assert.Equal(days, groups[^1].Offset);
        Assert.Equal(today.AddDays(days), groups[^1].Date);
    }

    [Fact]
    public void OnlyTodayIgnoresPeriod()
    {
        var today = new DateOnly(2026, 12, 16);
        var records = new[] { new EventRecord(16, 12, null, "Сегодня", "t", 1), new EventRecord(20, 12, null, "Позже", "t", 2) };
        var groups = UpcomingEvents.Select(records, today, onlyToday: true, days: 30);
        Assert.Equal(0, Assert.Single(groups).Offset);
    }

    [Fact]
    public void TodayTitle() =>
        Assert.Equal("Сегодня: среда 16 декабря", UiText.Russian.WindowTitle(new DateOnly(2026, 12, 16)));

    [Fact]
    public void SettingsRoundTrip()
    {
        var settings = new WindowSettings(-1200, 40, 500.5, 600, 20, 30);
        Assert.Equal(settings, WindowSettings.Parse(settings.ToJson()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("не json")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void BrokenOrEmptySettingsGiveDefaults(string json) =>
        Assert.Equal(WindowSettings.Default, WindowSettings.Parse(json));

    [Fact]
    public void MissingAndInvalidValuesAreIgnored()
    {
        var settings = WindowSettings.Parse("""{"left": 10, "top": "x", "width": -5, "height": 100, "fontSize": 99}""");
        Assert.Equal(new WindowSettings(10, null, null, WindowSettings.MinWindowSize, WindowSettings.MaxFontSize), settings);
    }


    [Theory]
    [InlineData("""{"days": 14}""", 14)]
    [InlineData("""{"days": 10}""", 7)] // нет в списке выбора
    [InlineData("""{"days": -3}""", 7)]
    [InlineData("""{"days": "30"}""", 7)]
    [InlineData("""{"fontSize": 20}""", 7)] // файл старой версии без периода
    public void DaysSetting(string json, int expected) =>
        Assert.Equal(expected, WindowSettings.Parse(json).Days);

    [Fact]
    public void FontPresetsAreWithinLimitsAndIncludeDefault()
    {
        var sizes = WindowSettings.FontPresets.ToList();
        Assert.All(sizes, s => Assert.Equal(s, WindowSettings.ClampFontSize(s)));
        Assert.Contains(WindowSettings.DefaultFontSize, sizes);
        Assert.Equal(sizes.Order(), sizes);
    }

    [Fact]
    public void FontSizeStepsWithinLimits()
    {
        var s = WindowSettings.Default with { FontSize = 28 };
        Assert.Equal(30, s.WithLargerFont().FontSize);
        Assert.Equal(30, s.WithLargerFont().WithLargerFont().FontSize);
        Assert.Equal(8, (s with { FontSize = 9 }).WithSmallerFont().WithSmallerFont().FontSize);
    }

    [Fact]
    public void LoadAndSaveFile()
    {
        var dir = Directory.CreateTempSubdirectory("realholiday-settings-");
        try
        {
            var path = Path.Combine(dir.FullName, "sub", "settings.json");
            Assert.Null(WindowSettings.Load(path));
            var settings = WindowSettings.Default with { FontSize = 22 };
            Assert.True(settings.TrySave(path));
            Assert.Equal(settings, WindowSettings.Load(path));
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }
}
