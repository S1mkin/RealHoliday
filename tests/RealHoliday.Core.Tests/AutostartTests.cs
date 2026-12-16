using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Запись автозапуска в ключе Run (docs/SPEC.md, 4.5).</summary>
public class AutostartTests
{
    private const string Exe = @"C:\Program Files\RealHoliday\RealHoliday.exe";

    [Fact]
    public void CommandIsQuoted() =>
        Assert.Equal("\"C:\\Program Files\\RealHoliday\\RealHoliday.exe\"", AutostartCommand.For(Exe));

    [Theory]
    [InlineData("\"C:\\Program Files\\RealHoliday\\RealHoliday.exe\"", true)]
    [InlineData("\"c:\\program files\\realholiday\\REALHOLIDAY.EXE\"", true)] // регистр в Windows не важен
    [InlineData("  \"C:\\Program Files\\RealHoliday\\RealHoliday.exe\" --flag ", true)]
    [InlineData("C:\\Program Files\\RealHoliday\\RealHoliday.exe", true)] // без кавычек
    [InlineData("\"D:\\Old\\RealHoliday.exe\"", false)] // программу перенесли
    [InlineData("", false)]
    [InlineData(null, false)]
    public void MatchesOnlyThisExe(string? value, bool expected) =>
        Assert.Equal(expected, AutostartCommand.Matches(value, Exe));
}
