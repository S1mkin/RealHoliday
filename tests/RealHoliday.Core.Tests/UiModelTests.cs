using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Модель интерфейса: подписи карточек, заголовок окна, настройки окна.</summary>
public class UiModelTests
{
    [Theory]
    [InlineData(0, "Сегодня"), InlineData(1, "Завтра"), InlineData(2, "Через 2 дня"), InlineData(4, "Через 4 дня")]
    [InlineData(5, "Через 5 дней"), InlineData(6, "Через 6 дней"), InlineData(7, "Через неделю")]
    public void RelativeDay(int offset, string expected) => Assert.Equal(expected, RussianText.RelativeDay(offset));

    [Theory]
    [InlineData(2026, 12, 19, "суббота, 19 декабря")]
    [InlineData(2027, 1, 5, "вторник, 5 января")] // число без ведущего нуля
    public void DateCaption(int year, int month, int day, string expected) =>
        Assert.Equal(expected, RussianText.DateCaption(new DateOnly(year, month, day)));

    [Fact]
    public void NoUpcomingEventsText() =>
        Assert.Equal("Нет событий на ближайшие 7 дней", RussianText.NoUpcomingEvents);

    [Fact]
    public void TodayTitle() =>
        Assert.Equal("Сегодня: среда 16 декабря", RussianText.TodayTitle(new DateOnly(2026, 12, 16)));

    [Fact]
    public void SettingsRoundTrip()
    {
        var settings = new WindowSettings(-1200, 40, 500.5, 600, 20);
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
