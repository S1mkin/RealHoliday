using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Themes.Fluent;
using RealHoliday.Core;

namespace RealHoliday.App;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args) => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();
}

internal sealed class App : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();
        base.OnFrameworkInitializationCompleted();
    }
}

/// <summary>Минимальное окно: события на 8 дней и сообщения о проблемах с файлами. Логика — в RealHoliday.Core.</summary>
internal sealed class MainWindow : Window
{
    public MainWindow()
    {
        Title = "RealHoliday";
        Width = 420;
        Height = 600;

        // Файлы ищутся рядом с программой, а не в текущем каталоге (docs/SPEC.md, 4.1).
        var load = new HolidayLoader(new PhysicalFileReader()).Load(AppContext.BaseDirectory);
        var groups = UpcomingEvents.Select(load.Events, DateOnly.FromDateTime(DateTime.Today), load.ShowOnlyToday);

        var panel = new StackPanel { Margin = new Thickness(12), Spacing = 12 };
        panel.Children.Add(new SelectableTextBlock
        {
            Text = ReportFormatter.Format(groups),
            TextWrapping = TextWrapping.Wrap,
            FontSize = 14,
        });
        if (load.Messages.Count > 0)
        {
            panel.Children.Add(new SelectableTextBlock
            {
                Text = string.Join('\n', load.Messages.Select(m => m.Text)),
                TextWrapping = TextWrapping.Wrap,
                Foreground = Brushes.Firebrick,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Bottom,
            });
        }
        Content = new ScrollViewer { Content = panel };
    }
}
