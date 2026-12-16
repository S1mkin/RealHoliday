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
            var tray = new TrayIcon
            {
                Icon = icon,
                ToolTipText = "RealHoliday",
                Menu = new NativeMenu { notifications, preview, new NativeMenuItemSeparator(), exit },
            };
            tray.Clicked += (_, _) => window.ShowFromTray();
            TrayIcon.SetIcons(this, [tray]);

            Instance?.ListenForActivation(() => Dispatcher.UIThread.Post(window.ShowFromTray));
        }
        base.OnFrameworkInitializationCompleted();
    }

    private static WindowIcon LoadIcon()
    {
        using var stream = typeof(App).Assembly.GetManifestResourceStream("RealHoliday.app.ico")
            ?? throw new InvalidOperationException("Embedded icon RealHoliday.app.ico not found.");
        return new WindowIcon(stream);
    }
}
