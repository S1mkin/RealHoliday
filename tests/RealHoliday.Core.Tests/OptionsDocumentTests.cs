using System.Text;
using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

public class OptionsDocumentTests
{
    // option.ini из поставки 2.x: служебные строки закомментированы, затем файлы.
    private const string Shipped = "#_show_holidays_only_today\r\n#_charset_UTF-8\r\nЗнаменитости.txt\r\nПраздники РФ.txt\r\nФутболисты.txt\r\n";

    [Fact]
    public void MissingFileMeansHolidayTxt()
    {
        var doc = OptionsDocument.Parse(null);
        Assert.False(doc.Exists);
        Assert.Equal(["Holiday.txt"], doc.Files);
        Assert.Equal("Holiday.txt\r\n", doc.ToText());
    }

    [Fact]
    public void ReadsFilesAndFlagLikeOptionsParse()
    {
        var doc = OptionsDocument.Parse("_show_holidays_only_today\n  a.txt  \n# b.txt\n\n_charset_UTF-8\nc.txt");
        Assert.True(doc.ShowOnlyToday);
        Assert.Equal(["a.txt", "c.txt"], doc.Files);
        Assert.Equal(Options.Parse("_show_holidays_only_today\n  a.txt  \n# b.txt\n\n_charset_UTF-8\nc.txt").Files, doc.Files);
    }

    [Fact]
    public void UnchangedDocumentKeepsTextExactly()
    {
        Assert.Equal(Shipped, OptionsDocument.Parse(Shipped).ToText());
    }

    [Fact]
    public void AddedFileGoesAfterTheLastFile()
    {
        var doc = OptionsDocument.Parse("a.txt\n# конец\n").WithFile(@"D:\Списки\b.txt");
        Assert.Equal("a.txt\r\nD:\\Списки\\b.txt\r\n# конец\r\n", doc.ToText());
    }

    [Fact]
    public void AddingAKnownFileChangesNothing()
    {
        var doc = OptionsDocument.Parse("a.txt\n");
        Assert.Same(doc, doc.WithFile("A.TXT"));
    }

    [Fact]
    public void AddingToAFileWithoutEntriesAppends()
    {
        Assert.Equal("# пусто\r\nx.txt\r\n", OptionsDocument.Parse("# пусто\n").WithFile("x.txt").ToText());
    }

    [Fact]
    public void RemovesOnlyTheChosenFile()
    {
        var doc = OptionsDocument.Parse(Shipped).WithoutFile(1);
        Assert.Equal(["Знаменитости.txt", "Футболисты.txt"], doc.Files);
        Assert.Equal("#_show_holidays_only_today\r\n#_charset_UTF-8\r\nЗнаменитости.txt\r\nФутболисты.txt\r\n", doc.ToText());
    }

    [Fact]
    public void MovingSwapsFilesAndKeepsCommentsInPlace()
    {
        var doc = OptionsDocument.Parse("a.txt\n# между\nb.txt\nc.txt\n");
        Assert.Equal("b.txt\r\n# между\r\na.txt\r\nc.txt\r\n", doc.WithFileMoved(1, -1).ToText());
        Assert.Equal("a.txt\r\n# между\r\nc.txt\r\nb.txt\r\n", doc.WithFileMoved(1, +1).ToText());
        Assert.Same(doc, doc.WithFileMoved(0, -1));
        Assert.Same(doc, doc.WithFileMoved(2, +1));
    }

    [Fact]
    public void OnlyTodayUncommentsTheShippedLine()
    {
        var on = OptionsDocument.Parse(Shipped).WithShowOnlyToday(true);
        Assert.True(on.ShowOnlyToday);
        Assert.StartsWith("_show_holidays_only_today\r\n#_charset_UTF-8\r\n", on.ToText());

        var off = on.WithShowOnlyToday(false);
        Assert.False(off.ShowOnlyToday);
        Assert.Equal(Shipped, off.ToText());
    }

    [Fact]
    public void OnlyTodayIsAddedOnTopWhenThereIsNoLine()
    {
        var doc = OptionsDocument.Parse("a.txt\n").WithShowOnlyToday(true);
        Assert.Equal("_show_holidays_only_today\r\na.txt\r\n", doc.ToText());
        Assert.Equal(["a.txt"], doc.Files);
    }

    [Theory]
    [InlineData(@"C:\Prog", @"C:\Prog\Holiday.txt", "Holiday.txt")]
    [InlineData(@"C:\Prog\", @"C:\Prog\lists\a.txt", @"lists\a.txt")]
    [InlineData(@"C:\Prog", @"c:\prog\a.txt", "a.txt")]
    [InlineData(@"C:\Prog", @"C:\Program\a.txt", @"C:\Program\a.txt")]
    [InlineData(@"C:\Prog", @"D:\a.txt", @"D:\a.txt")]
    public void PathInsideTheProgramFolderIsRelative(string dir, string file, string expected)
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Пути Windows; тесты в Docker идут в Linux, проверка — запуском программы.");
        Assert.Equal(expected, OptionsDocument.PathFor(dir, file));
    }

    [Fact]
    public void Cp1251FileStaysCp1251()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var cp1251 = Encoding.GetEncoding(1251);
        var original = cp1251.GetBytes("Праздники РФ.txt\r\n");
        var bytes = OptionsDocument.Encode("Праздники РФ.txt\r\nЗнаменитости.txt\r\n", original);
        Assert.Equal(cp1251.GetBytes("Праздники РФ.txt\r\nЗнаменитости.txt\r\n"), bytes);
    }

    [Fact]
    public void Cp1251FileWithForeignCharactersBecomesUtf8()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var original = Encoding.GetEncoding(1251).GetBytes("Праздники РФ.txt\r\n");
        var text = "Праздники РФ.txt\r\nŻurek ☃.txt\r\n";
        Assert.Equal(Encoding.UTF8.GetBytes(text), OptionsDocument.Encode(text, original));
    }

    [Fact]
    public void Utf8AndNewFilesAreUtf8AndBomIsKept()
    {
        var text = "Праздники РФ.txt\r\n";
        var utf8 = Encoding.UTF8.GetBytes(text);
        Assert.Equal(utf8, OptionsDocument.Encode(text, null));
        Assert.Equal(utf8, OptionsDocument.Encode(text, utf8));
        Assert.Equal([0xEF, 0xBB, 0xBF, .. utf8], OptionsDocument.Encode(text, [0xEF, 0xBB, 0xBF, .. utf8]));
    }

    [Fact]
    public void InspectReportsEventsAndProblems()
    {
        var files = new DictionaryReader(new()
        {
            [Path.Combine("prog", "ok.txt")] = Encoding.UTF8.GetBytes("01.01 Новый год\n15.06 Иван Примеров, 1990\nмусор\n"),
        });
        var loader = new HolidayLoader(files);

        var ok = loader.Inspect("prog", "ok.txt");
        Assert.True(ok.Found);
        Assert.Equal(2, ok.Events);
        Assert.Equal("2 события · строк с ошибками: 1", UiText.Russian.FileStatusLine(ok));
        Assert.Equal("2 events · 1 line not recognized", UiText.English.FileStatusLine(ok));

        var missing = loader.Inspect("prog", "нет.txt");
        Assert.False(missing.Found);
        Assert.Equal("файл не найден", UiText.Russian.FileStatusLine(missing));
    }

    private sealed class DictionaryReader(Dictionary<string, byte[]> files) : IFileReader
    {
        public byte[]? TryReadAllBytes(string path) => files.TryGetValue(path, out var bytes) ? bytes : null;
    }
}
