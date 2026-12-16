namespace RealHoliday.Core;

/// <summary>Одна запись файла событий.</summary>
/// <param name="Day">День месяца.</param>
/// <param name="Month">Месяц.</param>
/// <param name="Year">Год события из префикса ДД.ММ.ГГГГ или из конца текста; null, если года нет.</param>
/// <param name="Text">Текст записи без даты; год в конце текста сохраняется.</param>
/// <param name="Source">Имя файла, из которого прочитана запись.</param>
/// <param name="LineNumber">Номер строки в файле, начиная с 1.</param>
public sealed record EventRecord(int Day, int Month, int? Year, string Text, string Source, int LineNumber);

public enum LoadMessageKind
{
    /// <summary>Строку файла событий не удалось разобрать: Subject — файл, Line — номер строки, Detail — строка.</summary>
    UnparsedLine,
    /// <summary>В option.ini нет ни одного файла событий: Subject — имя option.ini.</summary>
    NoEventFiles,
    /// <summary>Файла событий нет: Subject — путь.</summary>
    FileNotFound,
    /// <summary>Файл не удалось прочитать: Subject — путь, Detail — текст ошибки.</summary>
    FileReadError,
}

/// <summary>Сообщение о проблеме при чтении файлов; текст на языке пользователя собирает <see cref="UiText.Format"/>.</summary>
public sealed record LoadMessage(LoadMessageKind Kind, string Subject, int Line = 0, string Detail = "");
