namespace RealHoliday.Core;

/// <summary>Доступ к файлам; в тестах подменяется словарём.</summary>
public interface IFileReader
{
    /// <returns>Содержимое файла или null, если файла нет.</returns>
    /// <exception cref="IOException">Файл есть, но прочитать его не удалось.</exception>
    /// <exception cref="UnauthorizedAccessException">Нет доступа к файлу.</exception>
    byte[]? TryReadAllBytes(string path);
}

public sealed class PhysicalFileReader : IFileReader
{
    public byte[]? TryReadAllBytes(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;
}

public sealed record LoadResult(IReadOnlyList<EventRecord> Events, bool ShowOnlyToday, IReadOnlyList<LoadMessage> Messages);

/// <summary>Читает option.ini и файлы событий; относительные пути отсчитываются от папки программы.</summary>
public sealed class HolidayLoader(IFileReader files)
{
    public const string OptionsFileName = "option.ini";
    public const string DefaultEventsFileName = "Holiday.txt";

    public LoadResult Load(string programDirectory)
    {
        var messages = new List<LoadMessage>();
        var optionsBytes = TryRead(Path.Combine(programDirectory, OptionsFileName), messages);
        var options = optionsBytes is null
            ? new Options([DefaultEventsFileName], ShowOnlyToday: false)
            : Options.Parse(TextFileDecoder.Decode(optionsBytes));
        if (optionsBytes is not null && options.Files.Count == 0)
            messages.Add(new LoadMessage($"В {OptionsFileName} не указано ни одного файла событий"));

        var events = new List<EventRecord>();
        foreach (var file in options.Files)
        {
            var path = Path.IsPathRooted(file) ? file : Path.Combine(programDirectory, file);
            var bytes = TryRead(path, messages);
            if (bytes is null)
                continue;
            events.AddRange(EventFileParser.Parse(TextFileDecoder.Decode(bytes), file, messages));
        }
        return new LoadResult(events, options.ShowOnlyToday, messages);
    }

    private byte[]? TryRead(string path, List<LoadMessage> messages)
    {
        try
        {
            var bytes = files.TryReadAllBytes(path);
            if (bytes is null && Path.GetFileName(path) != OptionsFileName)
                messages.Add(new LoadMessage($"Не найден файл событий: {path}"));
            return bytes;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            messages.Add(new LoadMessage($"Не удалось прочитать файл {path}: {e.Message}"));
            return null;
        }
    }
}
