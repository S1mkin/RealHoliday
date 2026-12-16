using System.Text;
using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Сценарии S1–S21 из docs/SPEC.md, раздел 5.</summary>
public class CompatibilityScenarioTests
{
    private static DateOnly D(int day, int month, int year) => new(year, month, day);

    [Fact]
    public void S1_WindowIsTodayPlusSevenDays()
    {
        var (report, _) = TestFiles.RunHoliday(D(15, 6, 2026), "15.06 А", "16.06 Б", "22.06 В", "23.06 Г");
        Assert.Equal(
            "СЕГОДНЯ\nА\n\nЗАВТРА\nБ\n\nВ понедельник 22 июня, через неделю\nВ",
            report);
    }

    [Fact]
    public void S2_WindowCrossesNewYear()
    {
        var (report, _) = TestFiles.RunHoliday(D(28, 12, 2026), "31.12 А", "01.01 Б", "04.01 В", "05.01 Г");
        Assert.Equal(
            "В четверг 31 декабря, через 3 дня\nА\n\n" +
            "В пятницу 1 января, через 4 дня\nБ\n\n" +
            "В понедельник 4 января, через неделю\nВ",
            report);
    }

    [Fact]
    public void S3_AgeIsCountedOnDisplayDate()
    {
        var (report, _) = TestFiles.RunHoliday(D(30, 12, 2026), "02.01 Иван, 1990");
        Assert.Equal("В субботу 2 января, через 3 дня\nИван, 1990\n::: 37 лет :::", report);
    }

    [Fact]
    public void S4_AgeOnLastDayOfYear()
    {
        var (report, _) = TestFiles.RunHoliday(D(31, 12, 2026), "31.12 А, 2000");
        Assert.Equal("СЕГОДНЯ\nА, 2000\n::: 26 лет :::", report);
    }

    [Fact]
    public void S5_Feb29ShownOnFeb28InNonLeapYear()
    {
        var (report, _) = TestFiles.RunHoliday(D(28, 2, 2027), "29.02 А, 2000", "28.02 Б");
        Assert.Equal("СЕГОДНЯ\nА, 2000\n::: 27 лет :::\nБ", report);
    }

    [Fact]
    public void S6_Feb29ShownOnItsDayInLeapYear()
    {
        var (report, _) = TestFiles.RunHoliday(D(28, 2, 2028), "29.02 А");
        Assert.Equal("ЗАВТРА\nА", report);
    }

    [Fact]
    public void S7_EmptyAndBlankLinesAreSkipped()
    {
        var (report, load) = TestFiles.RunHoliday(D(15, 6, 2026), "15.06 А", "", "   ", "16.06 Б");
        Assert.Equal("СЕГОДНЯ\nА\n\nЗАВТРА\nБ", report);
        Assert.Empty(load.Messages);
    }

    [Fact]
    public void S8_CommentsAreSkipped()
    {
        var (report, load) = TestFiles.RunHoliday(D(5, 5, 2026), "  # комментарий", "#05.05 А");
        Assert.Equal(ReportFormatter.NoEvents, report);
        Assert.Empty(load.Messages);
    }

    [Fact]
    public void S9_Utf8WithoutBomIsReadWithoutCharsetOption()
    {
        var files = new TestFiles()
            .AddUtf8(HolidayLoader.OptionsFileName, "a.txt")
            .Add("a.txt", new UTF8Encoding(false).GetBytes("15.06 А, 1956"));
        Assert.Equal("СЕГОДНЯ\nА, 1956\n::: 70 лет :::", files.Run(D(15, 6, 2026)).Report);
    }

    [Fact]
    public void S10_Cp1251IsRead()
    {
        var files = new TestFiles()
            .Add(HolidayLoader.OptionsFileName, TestFiles.Cp1251.GetBytes("a.txt"))
            .Add("a.txt", TestFiles.Cp1251.GetBytes("15.06 А, 1956"));
        Assert.Equal("СЕГОДНЯ\nА, 1956\n::: 70 лет :::", files.Run(D(15, 6, 2026)).Report);
    }

    [Fact]
    public void S11_Utf8BomDoesNotHideFirstRecord()
    {
        var bytes = new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes("15.06 А")).ToArray();
        var files = new TestFiles().Add(HolidayLoader.DefaultEventsFileName, bytes);
        Assert.Equal("СЕГОДНЯ\nА", files.Run(D(15, 6, 2026)).Report);
    }

    [Fact]
    public void S12_YearPrefixGivesAgeAndIsNotShownInText()
    {
        var (report, _) = TestFiles.RunHoliday(D(15, 6, 2026), "15.06.1985 А");
        Assert.Equal("СЕГОДНЯ\nА\n::: 41 год :::", report);
    }

    [Fact]
    public void S13_YearFollowedByClosingQuote()
    {
        var (report, _) = TestFiles.RunHoliday(D(15, 6, 2026), "15.06 «Олимпиада 1980»");
        Assert.Equal("СЕГОДНЯ\n«Олимпиада 1980»\n::: 46 лет :::", report);
    }

    [Fact]
    public void S14_FutureYearGivesNoAge()
    {
        var (report, _) = TestFiles.RunHoliday(D(15, 6, 2026), "15.06 А, 2027");
        Assert.Equal("СЕГОДНЯ\nА, 2027", report);
    }

    [Fact]
    public void S15_ZeroAgeIsNotShown()
    {
        var (report, _) = TestFiles.RunHoliday(D(15, 6, 2026), "15.06 А, 2026");
        Assert.Equal("СЕГОДНЯ\nА, 2026", report);
    }

    [Fact]
    public void S16_InvalidRecordsAreSkippedWithWarning()
    {
        var (report, load) = TestFiles.RunHoliday(D(15, 6, 2026), "31.04 А", "15.6 Б", "15.06Б", "15.06 В");
        Assert.Equal("СЕГОДНЯ\nВ", report);
        Assert.Equal(3, load.Messages.Count);
        Assert.Contains("строка 1", UiText.Russian.Format(load.Messages[0]));
        Assert.Contains("строка 3", UiText.Russian.Format(load.Messages[2]));
    }

    [Fact]
    public void S17_OnlyTodayMode()
    {
        var files = new TestFiles()
            .AddUtf8(HolidayLoader.OptionsFileName, "_show_holidays_only_today", "a.txt")
            .AddUtf8("a.txt", "15.06 А", "16.06 Б");
        Assert.Equal("СЕГОДНЯ\nА", files.Run(D(15, 6, 2026)).Report);
    }

    [Fact]
    public void S18_FilesAreShownInOptionsOrder()
    {
        var files = new TestFiles()
            .AddUtf8(HolidayLoader.OptionsFileName, "b.txt", "a.txt")
            .AddUtf8("a.txt", "15.06 из A")
            .AddUtf8("b.txt", "15.06 из B");
        Assert.Equal("СЕГОДНЯ\nиз B\nиз A", files.Run(D(15, 6, 2026)).Report);
    }

    [Fact]
    public void S19_MissingFileIsReportedOthersAreRead()
    {
        var files = new TestFiles()
            .AddUtf8(HolidayLoader.OptionsFileName, "missing.txt", "a.txt")
            .AddUtf8("a.txt", "15.06 А");
        var (report, load) = files.Run(D(15, 6, 2026));
        Assert.Equal("СЕГОДНЯ\nА", report);
        var message = Assert.Single(load.Messages);
        Assert.Contains("missing.txt", UiText.Russian.Format(message));
    }

    [Fact]
    public void S20_FilesAreResolvedFromProgramDirectoryNotCurrentDirectory()
    {
        var dir = Directory.CreateTempSubdirectory("realholiday-s20-");
        try
        {
            File.WriteAllText(Path.Combine(dir.FullName, HolidayLoader.OptionsFileName), "a.txt");
            File.WriteAllText(Path.Combine(dir.FullName, "a.txt"), "15.06 А");
            Assert.NotEqual(Path.GetFullPath(Directory.GetCurrentDirectory()), dir.FullName);

            var load = new HolidayLoader(new PhysicalFileReader()).Load(dir.FullName);

            Assert.Empty(load.Messages);
            Assert.Single(load.Events);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    [Fact]
    public void S21_NoEventsInWindow()
    {
        var (report, _) = TestFiles.RunHoliday(D(15, 6, 2026), "01.01 А");
        Assert.Equal("НЕТ СОБЫТИЙ", report);
    }

    [Fact]
    public void MissingOptionsAndHolidayFileIsReported()
    {
        var (report, load) = new TestFiles().Run(D(15, 6, 2026));
        Assert.Equal(ReportFormatter.NoEvents, report);
        Assert.Contains(HolidayLoader.DefaultEventsFileName, UiText.Russian.Format(Assert.Single(load.Messages)));
    }

    [Fact]
    public void OptionsWithoutFilesIsReported()
    {
        var files = new TestFiles()
            .AddUtf8(HolidayLoader.OptionsFileName, "#Знаменитости.txt", "_charset_UTF-8")
            .AddUtf8(HolidayLoader.DefaultEventsFileName, "15.06 А");
        var (report, load) = files.Run(D(15, 6, 2026));
        Assert.Equal(ReportFormatter.NoEvents, report);
        Assert.Contains(HolidayLoader.OptionsFileName, UiText.Russian.Format(Assert.Single(load.Messages)));
    }

    [Fact]
    public void UnreadableFileIsReportedOthersAreRead()
    {
        var files = new TestFiles()
            .AddUtf8(HolidayLoader.OptionsFileName, "locked.txt", "a.txt")
            .AddLocked("locked.txt")
            .AddUtf8("a.txt", "15.06 А");
        var (report, load) = files.Run(D(15, 6, 2026));
        Assert.Equal("СЕГОДНЯ\nА", report);
        Assert.Contains("locked.txt", UiText.Russian.Format(Assert.Single(load.Messages)));
    }
}
