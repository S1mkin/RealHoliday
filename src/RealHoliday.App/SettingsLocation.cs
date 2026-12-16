using System.Runtime.Versioning;
using Microsoft.Win32;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Где хранятся настройки окна и как перенести их из legacy-версии.</summary>
internal static class SettingsLocation
{
    public static string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RealHoliday", "settings.json");

    /// <summary>Свои настройки; если их ещё нет — из реестра legacy-версии; иначе значения по умолчанию.</summary>
    public static WindowSettings Load() =>
        WindowSettings.Load(FilePath)
        ?? (OperatingSystem.IsWindows() ? TryReadLegacyRegistry() : null)
        ?? WindowSettings.Default;

    /// <summary>HKCU\Software\RealHoliday\Options; каждое значение может отсутствовать (docs/SPEC.md, 4.2).</summary>
    [SupportedOSPlatform("windows")]
    private static WindowSettings? TryReadLegacyRegistry()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\RealHoliday\Options");
            if (key is null)
                return null;
            int? Get(string name) => key.GetValue(name) is int value ? value : null;
            return new WindowSettings(
                Get("Left"),
                Get("Top"),
                Get("Width") is > 0 and var w ? Math.Max(w, WindowSettings.MinWindowSize) : null,
                Get("Height") is > 0 and var h ? Math.Max(h, WindowSettings.MinWindowSize) : null,
                WindowSettings.ClampFontSize(Get("FontSize") ?? WindowSettings.DefaultFontSize));
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return null;
        }
    }
}
