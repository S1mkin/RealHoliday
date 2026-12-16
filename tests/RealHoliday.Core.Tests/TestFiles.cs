using System.Text;
using RealHoliday.Core;

namespace RealHoliday.Core.Tests;

/// <summary>Файлы в памяти вместо диска.</summary>
internal sealed class TestFiles : IFileReader
{
    public static readonly string ProgramDir = Path.Combine(Path.GetTempPath(), "realholiday-test-program");
    private readonly Dictionary<string, byte[]> _files = new();
    private readonly HashSet<string> _locked = new();

    public TestFiles Add(string name, byte[] bytes)
    {
        _files[Path.Combine(ProgramDir, name)] = bytes;
        return this;
    }

    public TestFiles AddUtf8(string name, params string[] lines) =>
        Add(name, Encoding.UTF8.GetBytes(string.Join("\r\n", lines)));

    /// <summary>Файл существует, но чтение падает, как у занятого другим процессом файла.</summary>
    public TestFiles AddLocked(string name)
    {
        _locked.Add(Path.Combine(ProgramDir, name));
        return this;
    }

    public byte[]? TryReadAllBytes(string path) =>
        _locked.Contains(path) ? throw new IOException("файл занят") : _files.GetValueOrDefault(path);

    public static Encoding Cp1251
    {
        get
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1251);
        }
    }

    /// <summary>Загружает файлы из папки программы и возвращает текст отчёта на дату today.</summary>
    public (string Report, LoadResult Load) Run(DateOnly today)
    {
        var load = new HolidayLoader(this).Load(ProgramDir);
        var report = ReportFormatter.Format(UpcomingEvents.Select(load.Events, today, load.ShowOnlyToday));
        return (report, load);
    }

    /// <summary>Сценарий с одним файлом Holiday.txt (без option.ini).</summary>
    public static (string Report, LoadResult Load) RunHoliday(DateOnly today, params string[] lines) =>
        new TestFiles().AddUtf8(HolidayLoader.DefaultEventsFileName, lines).Run(today);
}
