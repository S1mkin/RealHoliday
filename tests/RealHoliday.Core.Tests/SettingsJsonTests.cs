using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Свой разбор settings.json (FlatJson): он заменил System.Text.Json ради сборки под .NET Framework.</summary>
public class SettingsJsonTests
{
    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("{\"left\": }")]
    [InlineData("{\"left\": 10,}")]
    [InlineData("{left: 10}")]
    [InlineData("{\"left\": 10} x")]
    [InlineData("{\"language\": \"en}")]
    [InlineData("{\"left\": 01}")]
    [InlineData("{\"left\": tru}")]
    [InlineData("[1, 2]")]
    [InlineData("42")]
    [InlineData("null")]
    public void BrokenOrNonObjectJsonGivesDefaults(string json) =>
        Assert.Equal(WindowSettings.Default, WindowSettings.Parse(json));

    [Fact]
    public void ReadsAllValues()
    {
        var s = WindowSettings.Parse("""
            {
              "left": -1200, "top": 80, "width": 612, "height": 575.2, "fontSize": 26,
              "days": 14, "notifications": false, "notifyAt": "07:45", "language": "EN"
            }
            """);
        Assert.Equal(new WindowSettings(-1200, 80, 612, 575.2, 26, 14, false, 7 * 60 + 45, "en"), s);
    }

    [Fact]
    public void SkipsNestedAndUnknownValues()
    {
        var s = WindowSettings.Parse("""{"extra": {"a": [1, {"b": null}], "c": "}"}, "list": [], "fontSize": 20, "x": null}""");
        Assert.Equal(WindowSettings.Default with { FontSize = 20 }, s);
    }

    [Theory]
    [InlineData("""{"left": 1.5}""")]
    [InlineData("""{"left": 1e3}""")]
    [InlineData("""{"left": 99999999999}""")]
    [InlineData("""{"left": "10"}""")]
    public void PositionMustBeAnInteger(string json) => Assert.Null(WindowSettings.Parse(json).Left);

    [Theory]
    [InlineData("""{"width": 1e3}""", 1000.0)]
    [InlineData("""{"width": 300.25}""", 300.25)]
    [InlineData("""{"width": 10}""", WindowSettings.MinWindowSize)]
    public void SizeAcceptsAnyJsonNumber(string json, double expected) => Assert.Equal(expected, WindowSettings.Parse(json).Width);

    [Fact]
    public void ReadsEscapedStrings() =>
        Assert.Equal("ru", WindowSettings.Parse("""{"language": "ru", "note": "a\"b\\c\/d\n"}""").Language);

    [Theory]
    [InlineData("9:00", 540), InlineData("09:00", 540), InlineData("0:05", 5), InlineData("23:59", 23 * 60 + 59)]
    [InlineData("24:00", WindowSettings.DefaultNotifyAt), InlineData("9:60", WindowSettings.DefaultNotifyAt)]
    [InlineData("9:5", WindowSettings.DefaultNotifyAt), InlineData(" 9:00", WindowSettings.DefaultNotifyAt)]
    [InlineData("100:00", WindowSettings.DefaultNotifyAt), InlineData("9-00", WindowSettings.DefaultNotifyAt)]
    [InlineData("12:3:", WindowSettings.DefaultNotifyAt), InlineData("1:::", WindowSettings.DefaultNotifyAt), InlineData("::00", WindowSettings.DefaultNotifyAt)]
    public void NotifyTimeFormat(string text, int minutes) =>
        Assert.Equal(minutes, WindowSettings.Parse($$"""{"notifyAt": "{{text}}"}""").NotifyAt);

    /// <summary>Тот же вид файла, что писал System.Text.Json: отступ в два пробела, числа без лишних нулей.</summary>
    [Fact]
    public void WritesIndentedJson()
    {
        var json = new WindowSettings(661, 300, 612, 575.2, 26, 7, true, 9 * 60, "ru").ToJson();
        Assert.Equal(
            "{\n  \"left\": 661,\n  \"top\": 300,\n  \"width\": 612,\n  \"height\": 575.2,\n  \"fontSize\": 26,\n" +
            "  \"days\": 7,\n  \"notifications\": true,\n  \"notifyAt\": \"09:00\",\n  \"language\": \"ru\"\n}",
            json.Replace("\r\n", "\n"));
    }

    [Theory]
    [InlineData("""{"theme": "dark"}""", "dark"), InlineData("""{"theme": "Light"}""", "light")]
    [InlineData("""{"theme": "blue"}""", null), InlineData("""{"theme": 1}""", null), InlineData("{}", null)]
    public void ThemeIsLightDarkOrSystem(string json, string? theme) =>
        Assert.Equal(theme, WindowSettings.Parse(json).Theme);

    [Fact]
    public void ThemeRoundTrips()
    {
        var json = (WindowSettings.Default with { Theme = WindowSettings.DarkTheme }).ToJson();
        Assert.Contains("\"theme\": \"dark\"", json);
        Assert.Equal(WindowSettings.DarkTheme, WindowSettings.Parse(json).Theme);
    }
}
