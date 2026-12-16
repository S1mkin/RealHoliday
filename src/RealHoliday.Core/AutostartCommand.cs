namespace RealHoliday.Core;

/// <summary>Команда автозапуска в <c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c> (docs/SPEC.md, 4.5).</summary>
public static class AutostartCommand
{
    /// <summary>Имя значения в ключе Run.</summary>
    public const string ValueName = "RealHoliday";

    /// <summary>Путь к exe в кавычках: в пути могут быть пробелы.</summary>
    public static string For(string exePath) => $"\"{exePath}\"";

    /// <summary>
    /// Значение из реестра запускает именно этот exe. Если программу перенесли в другую папку,
    /// старая запись указывает не туда и автозапуск считается выключенным.
    /// </summary>
    public static bool Matches(string? value, string exePath)
    {
        // Проверка на null явно: в .NET Framework IsNullOrWhiteSpace не размечен для анализа null.
        if (value is null || string.IsNullOrWhiteSpace(value))
            return false;
        var path = value.Trim();
        if (path.Length > 0 && path[0] == '"')
        {
            var end = path.IndexOf('"', 1);
            path = end > 0 ? path[1..end] : path[1..];
        }
        return string.Equals(path, exePath, StringComparison.OrdinalIgnoreCase);
    }
}
