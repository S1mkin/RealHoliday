using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.Themes.Fluent;
using RealHoliday.Core;

namespace RealHoliday.App;

internal sealed class App : Application
{
    public static SingleInstance? Instance { get; set; }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        // Светлая или тёмная тема — как в системе.
        RequestedThemeVariant = ThemeVariant.Default;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var icon = LoadIcon();
            var window = new MainWindow(icon);
            desktop.MainWindow = window;

            // Значок в трее: щелчок показывает окно, «Выход» закрывает программу.
            var notifications = new NativeMenuItem(window.Strings.MenuNotifications)
            {
                ToggleType = MenuItemToggleType.CheckBox,
                IsChecked = window.NotificationsEnabled,
            };
            notifications.Click += (_, _) =>
            {
                window.NotificationsEnabled = !window.NotificationsEnabled;
                notifications.IsChecked = window.NotificationsEnabled;
            };
            var preview = new NativeMenuItem(window.Strings.MenuShowNotification);
            preview.Click += (_, _) => window.ShowNotificationNow();
            var exit = new NativeMenuItem(window.Strings.MenuExit);
            exit.Click += (_, _) => window.Close();
            var menu = new NativeMenu { FontSizeMenu(window), notifications, preview };
            if (OperatingSystem.IsWindows() && Autostart.ExePath is not null)
                AddAutostartItem(menu, window.Strings);
            menu.Add(new NativeMenuItemSeparator());
            menu.Add(exit);
            var tray = new TrayIcon
            {
                Icon = icon,
                ToolTipText = "RealHoliday",
                Menu = menu,
            };
            tray.Clicked += (_, _) => window.ShowFromTray();
            TrayIcon.SetIcons(this, [tray]);

            Instance?.ListenForActivation(() => Dispatcher.UIThread.Post(window.ShowFromTray));
        }
        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Подменю «Размер шрифта»: отмечен пункт с текущим размером; если размер промежуточный, не отмечен ни один.</summary>
    private static NativeMenuItem FontSizeMenu(MainWindow window)
    {
        var submenu = new NativeMenu();
        var items = new List<(NativeMenuItem Item, int Size)>();
        for (var i = 0; i < WindowSettings.FontPresets.Count; i++)
        {
            var size = WindowSettings.FontPresets[i];
            var item = new NativeMenuItem(window.Strings.FontPresetName(i)) { ToggleType = MenuItemToggleType.Radio };
            item.Click += (_, _) =>
            {
                window.SetListFontSize(size);
                Refresh();
            };
            submenu.Add(item);
            items.Add((item, size));
        }
        void Refresh()
        {
            foreach (var (item, size) in items)
                item.IsChecked = window.ListFontSize == size;
        }
        Refresh();
        // Размер мог измениться сочетанием клавиш или колесом.
        window.FontSizeChanged += Refresh;
        submenu.Opening += (_, _) => Refresh();
        return new NativeMenuItem(window.Strings.MenuFontSize) { Menu = submenu };
    }

    [SupportedOSPlatform("windows")]
    private static void AddAutostartItem(NativeMenu menu, UiText strings)
    {
        var item = new NativeMenuItem(strings.MenuAutostart)
        {
            ToggleType = MenuItemToggleType.CheckBox,
            IsChecked = Autostart.IsEnabled,
        };
        item.Click += (_, _) =>
        {
            Autostart.TrySet(!Autostart.IsEnabled);
            // Галочка показывает то, что действительно записано в реестре.
            item.IsChecked = Autostart.IsEnabled;
        };
        // Запись в реестре могли изменить снаружи: галочка обновляется при каждом открытии меню.
        menu.Opening += (_, _) => item.IsChecked = Autostart.IsEnabled;
        menu.Add(item);
    }

    private static WindowIcon LoadIcon()
    {
        using var stream = typeof(App).Assembly.GetManifestResourceStream("RealHoliday.app.ico")
            ?? throw new InvalidOperationException("Embedded icon RealHoliday.app.ico not found.");
        return new WindowIcon(stream);
    }
}
