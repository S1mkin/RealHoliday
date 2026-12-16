using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Утреннее уведомление: расписание, содержимое, настройки (docs/SPEC.md, 4.4).</summary>
public class NotificationTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);
    private static readonly TimeOnly NineAm = new(9, 0);

    private static EventRecord Rec(int day, int month, string text, int? year = null) => new(day, month, year, text, "test", 1);

    [Theory]
    [InlineData(8, 59, null, false)] // ещё рано
    [InlineData(9, 0, null, true)]
    [InlineData(14, 30, null, true)] // компьютер включили днём
    [InlineData(9, 30, "2026-12-16", false)] // сегодня уже обработано
    [InlineData(9, 30, "2026-12-15", true)] // вчерашнее не считается
    public void Schedule(int hour, int minute, string? lastHandled, bool due)
    {
        var now = Today.ToDateTime(new TimeOnly(hour, minute));
        DateOnly? last = lastHandled is null ? null : DateOnly.Parse(lastHandled);
        Assert.Equal(due, NotificationSchedule.IsDue(now, last, NineAm));
    }

    [Fact]
    public void TodayAndTomorrow()
    {
        var n = DailyNotification.Build(
            [Rec(16, 12, "Иван Примеров", 1990), Rec(17, 12, "День проверки"), Rec(18, 12, "Послезавтра")], Today);
        var today = Assert.Single(n.Today);
        Assert.Equal(36, today.Age);
        Assert.Equal("Завтра: День проверки", UiText.Russian.TomorrowLine(n));
        Assert.Null(UiText.Russian.MoreToday(n));
        Assert.False(n.IsEmpty);
    }

    [Fact]
    public void OnlyTomorrowIsNotEmpty()
    {
        var n = DailyNotification.Build([Rec(17, 12, "День проверки")], Today);
        Assert.Empty(n.Today);
        Assert.False(n.IsEmpty);
    }

    [Fact]
    public void NothingTodayOrTomorrowIsEmpty() =>
        Assert.True(DailyNotification.Build([Rec(18, 12, "Послезавтра")], Today).IsEmpty);

    [Fact]
    public void OnlyTodayModeSkipsTomorrow()
    {
        var n = DailyNotification.Build([Rec(17, 12, "День проверки")], Today, onlyToday: true);
        Assert.Null(UiText.Russian.TomorrowLine(n));
        Assert.True(n.IsEmpty);
    }

    [Fact]
    public void LongListsAreShortened()
    {
        var records = Enumerable.Range(1, 6).Select(i => Rec(16, 12, $"Сегодня {i}"))
            .Concat(Enumerable.Range(1, 3).Select(i => Rec(17, 12, $"Завтра {i}")));
        var n = DailyNotification.Build(records, Today);
        Assert.Equal("и ещё 2 события", UiText.Russian.MoreToday(n));
        Assert.Equal("Завтра: Завтра 1, Завтра 2 и ещё 1 событие", UiText.Russian.TomorrowLine(n));
    }

    [Theory]
    [InlineData(4, 2, null, "Завтра: Завтра 1, Завтра 2")] // всё помещается
    [InlineData(5, 1, "и ещё 1 событие", "Завтра: Завтра 1")]
    public void ShorteningBoundaries(int today, int tomorrow, string? more, string tomorrowLine)
    {
        var records = Enumerable.Range(1, today).Select(i => Rec(16, 12, $"Сегодня {i}"))
            .Concat(Enumerable.Range(1, tomorrow).Select(i => Rec(17, 12, $"Завтра {i}")));
        var n = DailyNotification.Build(records, Today);
        Assert.Equal(more, UiText.Russian.MoreToday(n));
        Assert.Equal(tomorrowLine, UiText.Russian.TomorrowLine(n));
    }
    [Fact]
    public void NewYearBoundary()
    {
        var n = DailyNotification.Build([Rec(1, 1, "Новый год")], new DateOnly(2026, 12, 31));
        Assert.Equal("Завтра: Новый год", UiText.Russian.TomorrowLine(n));
    }

    [Theory]
    [InlineData(1, "1 событие"), InlineData(3, "3 события"), InlineData(5, "5 событий"), InlineData(12, "12 событий"), InlineData(21, "21 событие")]
    public void EventsWord(int n, string expected) => Assert.Equal(expected, RussianText.Events(n));

    [Theory]
    [InlineData("""{}""", true, 9, 0)]
    [InlineData("""{"notifications": false, "notifyAt": "7:30"}""", false, 7, 30)]
    [InlineData("""{"notifyAt": "08:05"}""", true, 8, 5)]
    [InlineData("""{"notifyAt": "25:00"}""", true, 9, 0)]
    [InlineData("""{"notifyAt": 9}""", true, 9, 0)]
    [InlineData("""{"notifications": "нет"}""", true, 9, 0)]
    public void NotificationSettings(string json, bool enabled, int hour, int minute)
    {
        var settings = WindowSettings.Parse(json);
        Assert.Equal(enabled, settings.Notifications);
        Assert.Equal(new TimeOnly(hour, minute), settings.NotifyTime);
    }

    [Fact]
    public void NotificationSettingsRoundTrip()
    {
        var settings = WindowSettings.Default with { Notifications = false, NotifyAt = 7 * 60 + 30 };
        Assert.Contains("\"notifyAt\": \"07:30\"", settings.ToJson());
        Assert.Equal(settings, WindowSettings.Parse(settings.ToJson()));
    }
}
