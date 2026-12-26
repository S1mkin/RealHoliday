using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Подпись под событием, следующее событие, подсказка в трее, сезонное оформление.</summary>
public class AppearanceTests
{
    private static readonly DateOnly Today = new(2026, 12, 26);

    private static EventRecord Parse(string line) => Assert.Single(EventFileParser.Parse(line, "t", []));

    [Theory]
    [InlineData("03.01 Мел Гибсон, актер, 1956", "Мел Гибсон", "актер · 1956")]
    [InlineData("03.01 Ольга Кленова, 1995", "Ольга Кленова", "1995")]
    [InlineData("15.06 Иван Примеров (пример дня рождения), 1990", "Иван Примеров (пример дня рождения)", "1990")]
    [InlineData("10.03 Анри, футболист (Франция), тренер, 1977.", "Анри", "футболист (Франция), тренер · 1977")]
    [InlineData("10.03 Анна (подруга, коллега), 1990", "Анна (подруга, коллега)", "1990")] // запятая в скобках
    [InlineData("10.03 Свадьба Анны, Петра, 2001", "Свадьба Анны, Петра", "2001")] // с прописной — часть названия
    // Остальное показывается как написано.
    [InlineData("10.03 Иван Примеров 1990", "Иван Примеров 1990", null)]
    [InlineData("10.03 «Олимпиада, 1980»", "«Олимпиада, 1980»", null)]
    [InlineData("21.09.1985 Анна, подруга", "Анна, подруга", null)]
    [InlineData("01.05 Праздник Весны, Труда", "Праздник Весны, Труда", null)]
    [InlineData("01.05 , 1990", ", 1990", null)]
    public void Caption(string line, string title, string? detail) =>
        Assert.Equal(new EventCaption(title, detail), EventCaption.For(Parse(line)));

    [Fact]
    public void Next_FirstDateAfterPeriod()
    {
        var records = new[] { Parse("29.12 В периоде"), Parse("07.01 Рождество"), Parse("07.01 Иван, 1990"), Parse("08.01 Позже") };
        var next = UpcomingEvents.Next(records, Today, 7)!;
        Assert.Equal(new DateOnly(2027, 1, 7), next.Date);
        Assert.Equal(12, next.Offset);
        Assert.Equal([null, 37], next.Events.Select(e => e.Age));
    }

    [Fact]
    public void Next_YearAhead_AndNothing()
    {
        // Сегодняшняя дата повторится через год.
        Assert.Equal(365, UpcomingEvents.Next([Parse("26.12 А")], Today, 7)!.Offset);
        Assert.Null(UpcomingEvents.Next([], Today, 7));
    }

    private static string Tip(UiText text, params string[] lines) =>
        text.TrayTip(DailyNotification.Build(lines.Select(Parse).ToList(), Today, false));

    [Fact]
    public void TrayTip()
    {
        Assert.Equal("Сегодня: Ольга Кленова, 31 год", Tip(UiText.Russian, "26.12 Ольга Кленова, 1995"));
        Assert.Equal("Сегодня: А и ещё 2 события", Tip(UiText.Russian, "26.12 А", "26.12 Б", "26.12 В", "27.12 Г"));
        Assert.Equal("Завтра: День спасателя", Tip(UiText.Russian, "27.12 День спасателя"));
        Assert.Equal("Сегодня событий нет", Tip(UiText.Russian, "28.12 А"));
        Assert.Equal("Today: Ann, 36 years and 1 more", Tip(UiText.English, "26.12 Ann, 1990", "26.12 B"));
    }

    /// <summary>Подсказку длиннее 63 символов .NET Framework не принимает.</summary>
    [Fact]
    public void TrayTip_LongTitleIsShortened()
    {
        var tip = Tip(UiText.Russian, $"26.12 {new string('я', 100)}, 1926", "26.12 Б", "26.12 В");
        Assert.Equal(UiText.MaxTrayTip, tip.Length);
        Assert.EndsWith("я…, 100 лет и ещё 2 события", tip);
        for (var i = 0; i < 2; i++)
        {
            // Эмодзи не разрезается пополам при любом сдвиге.
            var emoji = Tip(UiText.Russian, $"26.12 {new string('я', i)}{string.Concat(Enumerable.Repeat("🎄", 60))}");
            Assert.True(emoji.Length <= UiText.MaxTrayTip);
            Assert.False(char.IsHighSurrogate(emoji[emoji.IndexOf('…') - 1]));
        }
    }

    [Theory]
    [InlineData(12, 19, false), InlineData(12, 20, true), InlineData(12, 31, true)]
    [InlineData(1, 1, true), InlineData(1, 10, true), InlineData(1, 11, false), InlineData(6, 25, false)]
    public void NewYearSeason(int month, int day, bool expected) =>
        Assert.Equal(expected, Season.IsNewYear(new DateOnly(2027, month, day)));

    [Fact]
    public void Seasonal_OnByDefault_AndRoundTrips()
    {
        Assert.True(WindowSettings.Parse("{}").Seasonal);
        Assert.True(WindowSettings.Parse("""{"seasonal": "no"}""").Seasonal);
        var off = WindowSettings.Default with { Seasonal = false };
        Assert.Equal(off, WindowSettings.Parse(off.ToJson()));
        Assert.DoesNotContain("seasonal", WindowSettings.Default.ToJson());
    }
}
