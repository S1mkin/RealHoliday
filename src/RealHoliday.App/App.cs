using System.Runtime.Versioning;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.Themes.Fluent;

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
            var notifications = new NativeMenuItem("Уведомлять по утрам")
            {
                ToggleType = MenuItemToggleType.CheckBox,
                IsChecked = window.NotificationsEnabled,
            };
            notifications.Click += (_, _) =>
            {
                window.NotificationsEnabled = !window.NotificationsEnabled;
                notifications.IsChecked = window.NotificationsEnabled;
            };
            var preview = new NativeMenuItem("Показать уведомление");
            preview.Click += (_, _) => window.ShowNotificationNow();
            var exit = new NativeMenuItem("Выход");
            exit.Click += (_, _) => window.Close();
            var menu = new NativeMenu { notifications, preview };
            if (OperatingSystem.IsWindows() && Autostart.ExePath is not null)
                AddAutostartItem(menu);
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

    [SupportedOSPlatform("windows")]
    private static void AddAutostartItem(NativeMenu menu)
    {
        var item = new NativeMenuItem("Запускать вместе с Windows")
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
