using System.Runtime.InteropServices;
using System.Security;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace RealHoliday.App;

/// <summary>Вызовы Windows, которых нет в WPF: положение окна в пикселях, тёмный заголовок, значок из exe.</summary>
internal static class Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left, Top, Right, Bottom;
        public readonly int Width => Right - Left;
        public readonly int Height => Bottom - Top;
    }

    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr hwnd, out Rect rect);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr LoadImage(IntPtr instance, IntPtr name, uint type, int cx, int cy, uint load);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? moduleName);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr icon);

    public static IntPtr Handle(Window window) => new WindowInteropHelper(window).Handle;

    public static void MoveTo(IntPtr hwnd, int x, int y) =>
        SetWindowPos(hwnd, IntPtr.Zero, x, y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);

    /// <summary>Тёмный заголовок окна в тёмной теме (Windows 10 20H1+ и 11; на старых ничего не делает).</summary>
    public static void SetDarkTitleBar(Window window, bool dark)
    {
        var hwnd = Handle(window);
        if (hwnd == IntPtr.Zero)
            return;
        var value = dark ? 1 : 0;
        try
        {
            // 20 — DWMWA_USE_IMMERSIVE_DARK_MODE; 19 — то же в сборках Windows 10 до 20H1.
            if (DwmSetWindowAttribute(hwnd, 20, ref value, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref value, sizeof(int));
        }
        catch (DllNotFoundException)
        {
        }
    }

    /// <summary>
    /// Маленький значок программы для трея нужного размера из ресурсов exe (иконка не встраивается второй раз).
    /// Если не получилось — значок, который Windows показывает для exe.
    /// </summary>
    public static System.Drawing.Icon LoadSmallAppIcon()
    {
        // 32512 — номер, под которым компилятор C# кладёт ApplicationIcon; 49 — SM_CXSMICON; 1 — IMAGE_ICON.
        var size = GetSystemMetrics(49);
        var handle = LoadImage(GetModuleHandle(null), new IntPtr(32512), 1, size, size, 0);
        if (handle != IntPtr.Zero)
        {
            using var icon = System.Drawing.Icon.FromHandle(handle);
            var copy = (System.Drawing.Icon)icon.Clone();
            DestroyIcon(handle);
            return copy;
        }
        return System.Drawing.Icon.ExtractAssociatedIcon(System.Windows.Forms.Application.ExecutablePath)
            ?? System.Drawing.SystemIcons.Application;
    }

    /// <summary>Тот же значок с красной точкой в правом нижнем углу: сегодня есть события.</summary>
    public static System.Drawing.Icon WithDot(System.Drawing.Icon icon)
    {
        using var bitmap = icon.ToBitmap();
        using (var g = System.Drawing.Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var size = bitmap.Width * 0.46f;
            var x = bitmap.Width - size;
            var y = bitmap.Height - size;
            // Белый ободок отделяет точку от рисунка на светлой и на тёмной панели задач.
            g.FillEllipse(System.Drawing.Brushes.White, x, y, size - 0.5f, size - 0.5f);
            var ring = Math.Max(1f, bitmap.Width / 16f);
            using var red = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(0xE1, 0x1D, 0x48));
            g.FillEllipse(red, x + ring, y + ring, size - 0.5f - 2 * ring, size - 0.5f - 2 * ring);
        }
        var handle = bitmap.GetHicon();
        using var temporary = System.Drawing.Icon.FromHandle(handle);
        var copy = (System.Drawing.Icon)temporary.Clone();
        DestroyIcon(handle);
        return copy;
    }
}

/// <summary>Светлая или тёмная тема приложений Windows (Параметры → Персонализация → Цвета).</summary>
internal static class SystemTheme
{
    public static bool IsDark
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
                return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
            }
            catch (Exception e) when (e is SecurityException or UnauthorizedAccessException or System.IO.IOException)
            {
                return false;
            }
        }
    }
}
