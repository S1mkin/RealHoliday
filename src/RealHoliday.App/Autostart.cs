using Microsoft.Win32;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Автозапуск вместе с Windows через ключ Run текущего пользователя (docs/SPEC.md, 4.5).</summary>
internal static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Путь к запущенному exe; null, если exe называется иначе (например, переименован для теста).</summary>
    public static string? ExePath =>
        System.Windows.Forms.Application.ExecutablePath is { } path
        && Path.GetFileName(path).Equals("RealHoliday.exe", StringComparison.OrdinalIgnoreCase)
            ? path
            : null;

    public static bool IsEnabled
    {
        get
        {
            if (ExePath is not { } exe)
                return false;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return AutostartCommand.Matches(key?.GetValue(AutostartCommand.ValueName) as string, exe);
            }
            catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
                return false;
            }
        }
    }

    /// <returns>false, если записать в реестр не удалось.</returns>
    public static bool TrySet(bool enabled)
    {
        if (ExePath is not { } exe)
            return false;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
                key.SetValue(AutostartCommand.ValueName, AutostartCommand.For(exe));
            else
                key.DeleteValue(AutostartCommand.ValueName, throwOnMissingValue: false);
            return true;
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
