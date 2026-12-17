using System.Text;

namespace RealHoliday.Core;

/// <summary>
/// option.ini для окна настроек: список файлов событий и режим «только сегодня» с сохранением
/// комментариев, служебных строк и их порядка (docs/SPEC.md, 4.1 и 4.7). Изменения — новыми копиями.
/// </summary>
public sealed class OptionsDocument
{
    private const string OnlyTodayLine = "_show_holidays_only_today";

    private readonly IReadOnlyList<string> _lines;

    private OptionsDocument(IReadOnlyList<string> lines, bool exists)
    {
        _lines = lines;
        Exists = exists;
    }

    /// <summary>false — option.ini нет, программа читает Holiday.txt; при сохранении файл будет создан.</summary>
    public bool Exists { get; }

    /// <summary>Файлы событий в порядке чтения, как они записаны (относительные — от папки программы).</summary>
    public IReadOnlyList<string> Files => _lines.Where(IsFile).Select(l => l.Trim()).ToList();

    public bool ShowOnlyToday => _lines.Any(IsOnlyToday);

    /// <param name="content">Текст option.ini; null — файла нет.</param>
    public static OptionsDocument Parse(string? content)
    {
        if (content is null)
            return new OptionsDocument([HolidayLoader.DefaultEventsFileName], exists: false);
        var lines = content.Replace("\r\n", "\n").Split('\n').ToList();
        // Перевод строки в конце файла не создаёт лишней пустой строки при сохранении.
        if (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
            lines.RemoveAt(lines.Count - 1);
        return new OptionsDocument(lines, exists: true);
    }

    /// <summary>Добавляет файл в конец списка; уже подключённый файл не дублируется.</summary>
    public OptionsDocument WithFile(string file)
    {
        if (Files.Contains(file, StringComparer.OrdinalIgnoreCase))
            return this;
        var lines = _lines.ToList();
        var last = lines.FindLastIndex(IsFile);
        lines.Insert(last >= 0 ? last + 1 : lines.Count, file);
        return new OptionsDocument(lines, Exists);
    }

    public OptionsDocument WithoutFile(int index)
    {
        var lines = _lines.ToList();
        lines.RemoveAt(FileLineIndex(index));
        return new OptionsDocument(lines, Exists);
    }

    /// <summary>Меняет файл местами с соседним: delta = −1 — выше, +1 — ниже. Комментарии остаются на своих местах.</summary>
    public OptionsDocument WithFileMoved(int index, int delta)
    {
        var other = index + delta;
        if (other < 0 || other >= Files.Count || delta == 0)
            return this;
        var lines = _lines.ToList();
        var a = FileLineIndex(index);
        var b = FileLineIndex(other);
        (lines[a], lines[b]) = (lines[b], lines[a]);
        return new OptionsDocument(lines, Exists);
    }

    /// <summary>
    /// Включение раскомментирует строку «#_show_holidays_only_today», если она есть (так устроен
    /// option.ini из поставки), иначе добавляет её в начало; выключение превращает её в комментарий.
    /// </summary>
    public OptionsDocument WithShowOnlyToday(bool enabled)
    {
        if (enabled == ShowOnlyToday)
            return this;
        var lines = _lines.ToList();
        if (enabled)
        {
            var commented = lines.FindIndex(l => l.Trim().TrimStart('#').Trim().Equals(OnlyTodayLine, StringComparison.OrdinalIgnoreCase));
            if (commented >= 0)
                lines[commented] = OnlyTodayLine;
            else
                lines.Insert(0, OnlyTodayLine);
        }
        else
        {
            for (var i = 0; i < lines.Count; i++)
            {
                if (IsOnlyToday(lines[i]))
                    lines[i] = "#" + lines[i].Trim();
            }
        }
        return new OptionsDocument(lines, Exists);
    }

    /// <summary>Текст для записи: строки через CRLF, как в Блокноте и в поставке.</summary>
    public string ToText() => string.Concat(_lines.Select(l => l + "\r\n"));

    /// <summary>
    /// Путь для записи в option.ini: файл из папки программы или её подпапок — относительным путём
    /// (папку можно переносить), остальные — полным.
    /// </summary>
    public static string PathFor(string programDirectory, string fullPath)
    {
        var dir = Path.GetFullPath(programDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(fullPath);
        return full.StartsWith(dir, StringComparison.OrdinalIgnoreCase) ? full.Substring(dir.Length) : full;
    }

    /// <summary>
    /// Байты для записи. Файл в CP1251 остаётся в CP1251, пока все символы в ней представимы:
    /// так его по-прежнему читает версия 2.x. Иначе — UTF-8 без BOM (BOM сохраняется, если был).
    /// </summary>
    public static byte[] Encode(string text, byte[]? original)
    {
        var hadBom = original is { Length: >= 3 } && original[0] == 0xEF && original[1] == 0xBB && original[2] == 0xBF;
        if (original is not null && !hadBom && !TextFileDecoder.IsUtf8(original))
        {
            var cp1251 = TextFileDecoder.Cp1251Strict;
            try
            {
                return cp1251.GetBytes(text);
            }
            catch (EncoderFallbackException)
            {
                // Новый путь с символами вне CP1251 — дальше файл живёт в UTF-8.
            }
        }
        var utf8 = Encoding.UTF8.GetBytes(text);
        return hadBom ? [0xEF, 0xBB, 0xBF, .. utf8] : utf8;
    }

    private int FileLineIndex(int fileIndex)
    {
        var seen = -1;
        for (var i = 0; i < _lines.Count; i++)
        {
            if (IsFile(_lines[i]) && ++seen == fileIndex)
                return i;
        }
        throw new ArgumentOutOfRangeException(nameof(fileIndex));
    }

    private static bool IsFile(string line)
    {
        var t = line.Trim();
        return t.Length > 0 && t[0] != '#' && t[0] != '_';
    }

    private static bool IsOnlyToday(string line) => line.Trim().Equals(OnlyTodayLine, StringComparison.OrdinalIgnoreCase);
}
