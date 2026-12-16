using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RealHoliday.Core;
using Forms = System.Windows.Forms;

namespace RealHoliday.App;

/// <summary>Утреннее уведомление: карточка в правом нижнем углу экрана (docs/SPEC.md, 4.4).</summary>
internal sealed class NotificationWindow : Window
{
    private const double CardWidth = 360;
    private const double ScreenMargin = 16;
    private const double EventFontSize = 14;
    private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(15);

    private readonly DispatcherTimer _closeTimer;

    public NotificationWindow(DailyNotification notification, UiText strings, Palette palette, Action open)
    {
        Title = strings.NotificationTitle;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.None;
        // Прозрачное окно: видна только скруглённая карточка.
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        SizeToContent = SizeToContent.Height;
        Width = CardWidth;
        Cursor = Cursors.Hand;
        FontFamily = new FontFamily("Segoe UI");
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        var hasToday = notification.Today.Count > 0;
        Content = CardViews.Card(palette, hasToday, BuildContent(notification, strings, palette), decorate: false);

        _closeTimer = new DispatcherTimer { Interval = Lifetime };
        _closeTimer.Tick += (_, _) =>
        {
            _closeTimer.Stop();
            Close();
        };
        // Пока указатель над уведомлением, оно не исчезает. После закрытия таймер не перезапускается:
        // иначе он держал бы закрытое окно в памяти.
        var closed = false;
        MouseEnter += (_, _) => _closeTimer.Stop();
        MouseLeave += (_, _) =>
        {
            if (!closed)
                _closeTimer.Start();
        };
        MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Close();
            open();
        };
        SourceInitialized += (_, _) => _closeTimer.Start();
        // Высота известна только после разметки содержимого: угол пересчитывается при каждом изменении размера.
        SizeChanged += (_, _) => PlaceInCorner();
        Closed += (_, _) =>
        {
            closed = true;
            _closeTimer.Stop();
        };
    }

    private UIElement BuildContent(DailyNotification notification, UiText strings, Palette palette)
    {
        var close = new Button
        {
            Style = (Style)FindResource(Styles.FlatButton),
            Content = "✕",
            FontSize = 11,
            Padding = new Thickness(6, 2, 6, 2),
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(8, -4, -8, 0),
            Cursor = Cursors.Arrow,
            ToolTip = strings.Close,
        };
        // Щелчок по крестику не должен открывать окно, как щелчок по уведомлению.
        close.PreviewMouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            Close();
        };

        var header = CardViews.Columns(GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto);
        header.Margin = new Thickness(0, 0, 0, 2);
        header.Children.Add(new TextBlock
        {
            Text = strings.Today,
            FontSize = 16,
            FontWeight = FontWeights.Bold,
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

        var content = CardViews.Stack(6, header);
        if (notification.Today.Count == 0)
            CardViews.Add(content, 6, SecondaryLine(strings.NoEventsToday, palette));
        foreach (var shown in notification.Today.Take(DailyNotification.MaxTodayEvents))
            CardViews.Add(content, 6, CardViews.EventRow(palette, strings, shown, isToday: true, EventFontSize, selectable: false));
        if (strings.MoreToday(notification) is { } more)
            CardViews.Add(content, 6, SecondaryLine(more, palette));
        if (strings.TomorrowLine(notification) is { } tomorrow)
        {
            CardViews.Add(content, 6, new Border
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

    /// <summary>Правый нижний угол рабочей области основного экрана (над панелью задач), в пикселях.</summary>
    private void PlaceInCorner()
    {
        var hwnd = Native.Handle(this);
        if (hwnd == IntPtr.Zero || Forms.Screen.PrimaryScreen is not { } screen || !Native.GetWindowRect(hwnd, out var rect))
            return;
        var area = screen.WorkingArea;
        var margin = (int)(ScreenMargin * VisualTreeHelper.GetDpi(this).DpiScaleX);
        Native.MoveTo(hwnd, area.Right - rect.Width - margin, area.Bottom - rect.Height - margin);
    }
}
