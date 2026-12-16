using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

public class RulesTests
{
    // Таблица из docs/SPEC.md, раздел 2.3, плюс случаи, где ошибается legacy.
    [Theory]
    [InlineData(1, "год"), InlineData(2, "года"), InlineData(5, "лет"), InlineData(11, "лет")]
    [InlineData(12, "лет"), InlineData(21, "год"), InlineData(22, "года"), InlineData(25, "лет")]
    [InlineData(100, "лет"), InlineData(101, "год"), InlineData(111, "лет"), InlineData(112, "лет")]
    [InlineData(113, "лет"), InlineData(114, "лет"), InlineData(122, "года"), InlineData(211, "лет")]
    [InlineData(214, "лет"), InlineData(4, "года"), InlineData(14, "лет"), InlineData(20, "лет")]
    public void YearsWord(int n, string expected) => Assert.Equal(expected, RussianText.YearsWord(n));

    [Theory]
    [InlineData("03.01 Мел Гибсон, актер, 1956", 3, 1, 1956, "Мел Гибсон, актер, 1956")]
    [InlineData("27.08.1985 Текст", 27, 8, 1985, "Текст")]
    [InlineData("27.08.1985 Текст, 1990", 27, 8, 1985, "Текст, 1990")]
    [InlineData("01.01 Новый год", 1, 1, null, "Новый год")]
    [InlineData("01.05 Счёт 12345", 1, 5, null, "Счёт 12345")]
    [InlineData("01.05 Событие 1945.", 1, 5, 1945, "Событие 1945.")]
    [InlineData("01.05 \"Фильм 1999\" ", 1, 5, 1999, "\"Фильм 1999\"")]
    [InlineData("01.05 Матч (1966)", 1, 5, 1966, "Матч (1966)")]
    [InlineData("01.05 Год 1945, юбилей", 1, 5, null, "Год 1945, юбилей")]
    [InlineData("29.02 Високосный", 29, 2, null, "Високосный")]
    [InlineData("29.02.2000 Високосный", 29, 2, 2000, "Високосный")]
    public void ParsesValidLine(string line, int day, int month, int? year, string text)
    {
        var record = EventFileParser.ParseLine(line, "test", 1);
        Assert.NotNull(record);
        Assert.Equal((day, month, year, text), (record.Day, record.Month, record.Year, record.Text));
    }

    [Theory]
    [InlineData("31.04 А")]
    [InlineData("29.02.1985 А")]
    [InlineData("00.01 А")]
    [InlineData("01.13 А")]
    [InlineData("15.6 Б")]
    [InlineData("15.06Б")]
    [InlineData("15.06   ")]
    [InlineData("Текст без даты")]
    [InlineData("١٥.06 А")] // арабско-индийские цифры: не ASCII, строка не должна ронять разбор
    public void RejectsInvalidLine(string line) => Assert.Null(EventFileParser.ParseLine(line, "test", 1));

    [Theory]
    [InlineData(999, null)]
    [InlineData(1000, 1026)]
    public void AgeRequiresYearFrom1000(int year, int? expected)
    {
        var record = new EventRecord(15, 6, year, "А", "test", 1);
        Assert.Equal(expected, UpcomingEvents.AgeOn(record, new DateOnly(2026, 6, 15)));
    }

    [Fact]
    public void Feb29NotShownOnFeb28InLeapYear()
    {
        var record = new EventRecord(29, 2, null, "А", "test", 1);
        Assert.False(UpcomingEvents.FallsOn(record, new DateOnly(2028, 2, 28)));
        Assert.True(UpcomingEvents.FallsOn(record, new DateOnly(2027, 2, 28)));
    }

    [Fact]
    public void HeadersForAllOffsets()
    {
        var today = new DateOnly(2026, 6, 15); // понедельник
        string[] expected =
        [
            "СЕГОДНЯ",
            "ЗАВТРА",
            "В среду 17 июня, через 2 дня",
            "В четверг 18 июня, через 3 дня",
            "В пятницу 19 июня, через 4 дня",
            "В субботу 20 июня, через 5 дней",
            "В воскресенье 21 июня, через 6 дней",
            "В понедельник 22 июня, через неделю",
        ];
        for (var offset = 0; offset < expected.Length; offset++)
            Assert.Equal(expected[offset], RussianText.DayHeader(today.AddDays(offset), offset));
    }

    [Fact]
    public void TuesdayHeader() =>
        Assert.Equal("Во вторник 16 июня, через 2 дня", RussianText.DayHeader(new DateOnly(2026, 6, 16), 2));

    [Fact]
    public void MonthsInGenitive() =>
        Assert.Equal(
            new[] { "января", "февраля", "марта", "апреля", "мая", "июня", "июля", "августа", "сентября", "октября", "ноября", "декабря" },
            Enumerable.Range(1, 12).Select(RussianText.MonthGenitive));

    [Fact]
    public void OptionsIgnoreCommentsAndServiceLines()
    {
        var options = Options.Parse("#_show_holidays_only_today\r\n#_charset_UTF-8\r\n\r\nЗнаменитости.txt\r\n_charset_UTF-8\r\n_unknown\r\nПраздники РФ.txt\r\n");
        Assert.False(options.ShowOnlyToday);
        Assert.Equal(new[] { "Знаменитости.txt", "Праздники РФ.txt" }, options.Files);
    }

    [Fact]
    public void Cp1251FallbackOnInvalidUtf8() =>
        Assert.Equal("Привет", TextFileDecoder.Decode(TestFiles.Cp1251.GetBytes("Привет")));

    /// <summary>Пример из репозитория кладётся в архив релиза как Holiday.txt: каждая запись должна разбираться.</summary>
    [Fact]
    public void ReleaseSampleParsesCleanly()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(System.IO.Path.Combine(dir.FullName, "RealHoliday.slnx")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        var content = File.ReadAllText(System.IO.Path.Combine(dir.FullName, "Holiday.example.txt"));
        var messages = new List<LoadMessage>();
        var records = EventFileParser.Parse(content, "Holiday.txt", messages);
        Assert.Empty(messages);
        Assert.Contains(records, r => r.Year == 1990);
        Assert.Contains(records, r => r is { Day: 21, Month: 9, Year: 1985 });
    }
}
