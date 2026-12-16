namespace RealHoliday.Core;

/// <summary>Одна запись файла событий.</summary>
/// <param name="Day">День месяца.</param>
/// <param name="Month">Месяц.</param>
/// <param name="Year">Год события из префикса ДД.ММ.ГГГГ или из конца текста; null, если года нет.</param>
/// <param name="Text">Текст записи без даты; год в конце текста сохраняется.</param>
/// <param name="Source">Имя файла, из которого прочитана запись.</param>
/// <param name="LineNumber">Номер строки в файле, начиная с 1.</param>
public sealed record EventRecord(int Day, int Month, int? Year, string Text, string Source, int LineNumber);

/// <summary>Сообщение о проблеме при чтении файлов: строка не разобрана, файла нет и т. п.</summary>
public sealed record LoadMessage(string Text);
