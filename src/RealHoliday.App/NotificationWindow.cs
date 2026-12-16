using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Утреннее уведомление: карточка в правом нижнем углу экрана (docs/SPEC.md, 4.4).</summary>
internal sealed class NotificationWindow : Window
{
    private const double CardWidth = 360;
    private const double ScreenMargin = 16;
    private const double EventFontSize = 14;
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(15);

    private readonly DispatcherTimer _closeTimer;

    public NotificationWindow(DailyNotification notification, UiText strings, WindowIcon icon, Action open)
    {
        Title = strings.NotificationTitle;
        Icon = icon;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        CanResize = false;
        WindowDecorations = WindowDecorations.None;
        SizeToContent = SizeToContent.Height;
        Width = CardWidth;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Cursor = new Cursor(StandardCursorType.Hand);

        // У ещё не показанного окна тема не определена: берём тему приложения.
        var palette = Palette.For(Application.Current?.ActualThemeVariant ?? ThemeVariant.Light);
        var hasToday = notification.Today.Count > 0;
        Content = CardViews.Card(palette, hasToday, BuildContent(notification, strings, palette), decorate: false);

        _closeTimer = new DispatcherTimer { Interval = Lifetime };
        _closeTimer.Tick += (_, _) => Close();
        // Пока указатель над уведомлением, оно не исчезает.
        PointerEntered += (_, _) => _closeTimer.Stop();
        PointerExited += (_, _) => _closeTimer.Start();
        PointerPressed += (_, e) =>
        {
            e.Handled = true;
            Close();
            open();
        };
        Opened += (_, _) =>
        {
            PlaceInCorner();
            _closeTimer.Start();
        };
        // Высота известна только после разметки содержимого: угол пересчитывается при каждом изменении размера.
        SizeChanged += (_, _) => PlaceInCorner();
        Closed += (_, _) => _closeTimer.Stop();
    }

    private Control BuildContent(DailyNotification notification, UiText strings, Palette palette)
    {
        var close = new Button
        {
            Content = "✕",
            FontSize = 11,
            Padding = new Thickness(6, 2),
            Background = Brushes.Transparent,
            Foreground = palette.SecondaryText,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(8, -4, -8, 0),
            Cursor = new Cursor(StandardCursorType.Arrow),
        };
        ToolTip.SetTip(close, strings.Close);
        close.Click += (_, _) => Close();

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 2) };
        header.Children.Add(new TextBlock
        {
            Text = strings.Today,
            FontSize = 16,
            FontWeight = FontWeight.Bold,
            Foreground = notification.Today.Count > 0 ? palette.TodayAccent : palette.Accent,
            VerticalAlignment = VerticalAlignment.Center,
        });
        var caption = new TextBlock
        {
            Text = strings.DateCaption(notification.Date),
            FontSize = 12,
            Foreground = palette.SecondaryText,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
        };
        Grid.SetColumn(caption, 1);
        header.Children.Add(caption);
        Grid.SetColumn(close, 2);
        header.Children.Add(close);

        var content = new StackPanel { Spacing = 6, Children = { header } };
        if (notification.Today.Count == 0)
            content.Children.Add(SecondaryLine(strings.NoEventsToday, palette));
        foreach (var shown in notification.Today.Take(DailyNotification.MaxTodayEvents))
            content.Children.Add(CardViews.EventRow(palette, strings, shown, isToday: true, EventFontSize, selectable: false));
        if (strings.MoreToday(notification) is { } more)
            content.Children.Add(SecondaryLine(more, palette));
        if (strings.TomorrowLine(notification) is { } tomorrow)
        {
            content.Children.Add(new Border
            {
                BorderBrush = palette.CardBorder,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 4, 0, 0),
                Padding = new Thickness(0, 8, 0, 0),
                Child = SecondaryLine(tomorrow, palette),
            });
        }
        return content;
    }

    private static TextBlock SecondaryLine(string text, Palette palette) => new()
    {
        Text = text,
        FontSize = 13,
        Foreground = palette.SecondaryText,
        TextWrapping = TextWrapping.Wrap,
    };

    /// <summary>Правый нижний угол рабочей области основного экрана (над панелью задач).</summary>
    private void PlaceInCorner()
    {
        if (Screens.Primary is not { } screen)
            return;
        var area = screen.WorkingArea;
        var size = PixelSize.FromSize(Bounds.Size, screen.Scaling);
        var margin = (int)(ScreenMargin * screen.Scaling);
        Position = new PixelPoint(area.Right - size.Width - margin, area.Bottom - size.Height - margin);
    }
}
