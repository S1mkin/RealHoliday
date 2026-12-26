using System.Globalization;

namespace RealHoliday.Core;

/// <summary>Положение и размер окна, размер шрифта, период показа, уведомления (docs/SPEC.md, 4.2). Любое значение может отсутствовать.</summary>
/// <param name="NotifyAt">Время утреннего уведомления в минутах от полуночи (по умолчанию 9:00).</param>
/// <param name="Language">Язык интерфейса («ru», «en»); null — как в системе.</param>
/// <param name="Theme">Тема: «light» или «dark»; null — как в Windows.</param>
/// <param name="Seasonal">Праздничное оформление окна (docs/SPEC.md, 4.8).</param>
public sealed record WindowSettings(int? Left, int? Top, double? Width, double? Height, int FontSize, int Days = UpcomingEvents.DefaultDays,
    bool Notifications = true, int NotifyAt = WindowSettings.DefaultNotifyAt, string? Language = null, string? Theme = null, bool Seasonal = true)
{
    public const int DefaultNotifyAt = 9 * 60;
    public const int DefaultFontSize = 16;
    public const int MinFontSize = 8;
    public const int MaxFontSize = 30;
    public const int FontSizeStep = 2;
    public const double MinWindowSize = 280;

    /// <summary>Размеры шрифта в меню трея (названия — <see cref="UiText.FontPresetName"/>); промежуточные задаются Ctrl+колесом и Ctrl+/Ctrl−.</summary>
    public static IReadOnlyList<int> FontPresets { get; } = [14, DefaultFontSize, 20, 26];

    public TimeOnly NotifyTime => TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(NotifyAt));

    public static WindowSettings Default { get; } = new(null, null, null, null, DefaultFontSize);

    public static int ClampFontSize(int size) => Math.Max(MinFontSize, Math.Min(MaxFontSize, size));

    public WindowSettings WithLargerFont() => this with { FontSize = ClampFontSize(FontSize + FontSizeStep) };

    public WindowSettings WithSmallerFont() => this with { FontSize = ClampFontSize(FontSize - FontSizeStep) };

    /// <summary>Разбирает JSON; неверные и отсутствующие значения заменяются значениями по умолчанию.</summary>
    public static WindowSettings Parse(string json)
    {
        Dictionary<string, object?>? root;
        try
        {
            root = FlatJson.ParseObject(json);
        }
        catch (FormatException)
        {
            return Default;
        }
        if (root is null)
            return Default;
        return new WindowSettings(
            Get<FlatJson.JsonNumber>(root, "left")?.AsInt(),
            Get<FlatJson.JsonNumber>(root, "top")?.AsInt(),
            ValidSize(Get<FlatJson.JsonNumber>(root, "width")?.AsDouble()),
            ValidSize(Get<FlatJson.JsonNumber>(root, "height")?.AsDouble()),
            ClampFontSize(Get<FlatJson.JsonNumber>(root, "fontSize")?.AsInt() ?? DefaultFontSize),
            ValidDays(Get<FlatJson.JsonNumber>(root, "days")?.AsInt()),
            Get<bool>(root, "notifications") ?? true,
            ParseTime(root.TryGetValue("notifyAt", out var at) ? at as string : null) ?? DefaultNotifyAt,
            ValidLanguage(root.TryGetValue("language", out var lang) ? lang as string : null),
            ValidTheme(root.TryGetValue("theme", out var theme) ? theme as string : null),
            Get<bool>(root, "seasonal") ?? true);
    }

    public string ToJson()
    {
        var json = new FlatJson.Writer();
        if (Left is { } left) json.Number("left", left);
        if (Top is { } top) json.Number("top", top);
        if (Width is { } width) json.Number("width", width);
        if (Height is { } height) json.Number("height", height);
        json.Number("fontSize", FontSize)
            .Number("days", Days)
            .Bool("notifications", Notifications)
            .String("notifyAt", FormatTime(NotifyAt));
        if (Language is { } language) json.String("language", language);
        if (Theme is { } theme) json.String("theme", theme);
        if (!Seasonal) json.Bool("seasonal", false);
        return json.ToString();
    }

    /// <summary>Читает настройки из файла; если файла нет или он повреждён — null.</summary>
    public static WindowSettings? Load(string path)
    {
        try
        {
            return File.Exists(path) ? Parse(File.ReadAllText(path)) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <returns>false, если сохранить не удалось; потеря настроек окна не должна ронять программу.</returns>
    public bool TrySave(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, ToJson());
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Значение нужного типа или null, если свойства нет или тип другой.</summary>
    private static T? Get<T>(Dictionary<string, object?> root, string name) where T : struct =>
        root.TryGetValue(name, out var value) && value is T typed ? typed : null;

    private static double? ValidSize(double? size) =>
        size is { } s && !double.IsNaN(s) && !double.IsInfinity(s) && s > 0 ? Math.Max(s, MinWindowSize) : null;

    // Только периоды из списка выбора: иначе выпадающий список не сможет его показать.
    private static int ValidDays(int? days) =>
        days is { } d && UpcomingEvents.DayChoices.Contains(d) ? d : UpcomingEvents.DefaultDays;

    /// <summary>«9:00» или «09:00» → минуты от полуночи; иначе null.</summary>
    public static int? ParseTime(string? text)
    {
        if (text is null)
            return null;
        var colon = text.IndexOf(':');
        if (colon is < 1 or > 2 || text.Length != colon + 3 || text.IndexOf(':', colon + 1) >= 0 || !text.All(c => c == ':' || c is >= '0' and <= '9'))
            return null;
        var hour = int.Parse(text.Substring(0, colon), CultureInfo.InvariantCulture);
        var minute = int.Parse(text.Substring(colon + 1), CultureInfo.InvariantCulture);
        return hour < 24 && minute < 60 ? hour * 60 + minute : null;
    }

    /// <summary>Минуты от полуночи → «09:00».</summary>
    public static string FormatTime(int minutes) =>
        string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}", minutes / 60, minutes % 60);

    public const string LightTheme = "light";
    public const string DarkTheme = "dark";

    private static string? ValidTheme(string? text) => text?.Trim().ToLowerInvariant() switch
    {
        LightTheme => LightTheme,
        DarkTheme => DarkTheme,
        _ => null,
    };

    /// <summary>Двухбуквенный код языка в нижнем регистре; пустое или странное значение — null (язык системы).</summary>
    private static string? ValidLanguage(string? text) =>
        text?.Trim() is { Length: 2 } code && code.All(c => c is >= 'a' and <= 'z' or >= 'A' and <= 'Z') ? code.ToLowerInvariant() : null;
}
