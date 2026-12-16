using System.Globalization;
using System.Text;
using System.Text.Json;

namespace RealHoliday.Core;

/// <summary>Положение и размер окна, размер шрифта, период показа, уведомления (docs/SPEC.md, 4.2). Любое значение может отсутствовать.</summary>
/// <param name="NotifyAt">Время утреннего уведомления в минутах от полуночи (по умолчанию 9:00).</param>
/// <param name="Language">Язык интерфейса («ru», «en»); null — как в системе.</param>
public sealed record WindowSettings(int? Left, int? Top, double? Width, double? Height, int FontSize, int Days = UpcomingEvents.DefaultDays,
    bool Notifications = true, int NotifyAt = WindowSettings.DefaultNotifyAt, string? Language = null)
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

    public static int ClampFontSize(int size) => Math.Clamp(size, MinFontSize, MaxFontSize);

    public WindowSettings WithLargerFont() => this with { FontSize = ClampFontSize(FontSize + FontSizeStep) };

    public WindowSettings WithSmallerFont() => this with { FontSize = ClampFontSize(FontSize - FontSizeStep) };

    /// <summary>Разбирает JSON; неверные и отсутствующие значения заменяются значениями по умолчанию.</summary>
    public static WindowSettings Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return Default;
            var root = doc.RootElement;
            return new WindowSettings(
                GetInt(root, "left"),
                GetInt(root, "top"),
                ValidSize(GetDouble(root, "width")),
                ValidSize(GetDouble(root, "height")),
                ClampFontSize(GetInt(root, "fontSize") ?? DefaultFontSize),
                ValidDays(GetInt(root, "days")),
                GetBool(root, "notifications") ?? true,
                ParseTime(GetString(root, "notifyAt")) ?? DefaultNotifyAt,
                ValidLanguage(GetString(root, "language")));
        }
        catch (JsonException)
        {
            return Default;
        }
    }

    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            if (Left is { } left) writer.WriteNumber("left", left);
            if (Top is { } top) writer.WriteNumber("top", top);
            if (Width is { } width) writer.WriteNumber("width", width);
            if (Height is { } height) writer.WriteNumber("height", height);
            writer.WriteNumber("fontSize", FontSize);
            writer.WriteNumber("days", Days);
            writer.WriteBoolean("notifications", Notifications);
            writer.WriteString("notifyAt", NotifyTime.ToString("HH:mm", CultureInfo.InvariantCulture));
            if (Language is { } language) writer.WriteString("language", language);
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(stream.ToArray());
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

    private static int? GetInt(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static double? GetDouble(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d) ? d : null;

    private static double? ValidSize(double? size) =>
        size is { } s && double.IsFinite(s) && s > 0 ? Math.Max(s, MinWindowSize) : null;

    // Только периоды из списка выбора: иначе выпадающий список не сможет его показать.
    private static int ValidDays(int? days) =>
        days is { } d && UpcomingEvents.DayChoices.Contains(d) ? d : UpcomingEvents.DefaultDays;

    private static bool? GetBool(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetBoolean() : null;

    private static string? GetString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>«9:00» или «09:00» → минуты от полуночи; иначе null.</summary>
    private static int? ParseTime(string? text) =>
        TimeOnly.TryParseExact(text, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            ? time.Hour * 60 + time.Minute
            : null;

    /// <summary>Двухбуквенный код языка в нижнем регистре; пустое или странное значение — null (язык системы).</summary>
    private static string? ValidLanguage(string? text) =>
        text?.Trim() is { Length: 2 } code && code.All(char.IsAsciiLetter) ? code.ToLowerInvariant() : null;
}
