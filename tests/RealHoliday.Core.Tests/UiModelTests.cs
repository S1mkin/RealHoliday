using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Модель интерфейса: строки отчёта, заголовок окна, настройки окна.</summary>
public class UiModelTests
{
    private static EventRecord R(string text, int day = 15, int month = 6, int? year = null) =>
        new(day, month, year, text, "test", 1);

    [Fact]
    public void LinesSeparateEventsWithStarsAndDatesWithBlank()
    {
        var groups = UpcomingEvents.Select([R("А", year: 2000), R("Б"), R("В", day: 16)], new DateOnly(2026, 6, 15));
        var lines = ReportLines.Build(groups).Select(l => (l.Kind, l.Text, l.Offset)).ToList();
        Assert.Equal(
            new (ReportLineKind, string, int)[]
            {
                (ReportLineKind.Header, "СЕГОДНЯ", 0),
                (ReportLineKind.EventText, "А", -1),
                (ReportLineKind.Age, "::: 26 лет :::", -1),
                (ReportLineKind.Separator, "***", -1),
                (ReportLineKind.EventText, "Б", -1),
                (ReportLineKind.Blank, "", -1),
                (ReportLineKind.Header, "ЗАВТРА", 1),
                (ReportLineKind.EventText, "В", -1),
            },
            lines);
    }

    [Fact]
    public void LinesWhenNoEvents()
    {
        var line = Assert.Single(ReportLines.Build([]));
        Assert.Equal((ReportLineKind.NoEvents, "НЕТ СОБЫТИЙ"), (line.Kind, line.Text));
    }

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
