using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Главное окно, повторяющее legacy-версию; вся логика — в RealHoliday.Core.</summary>
internal sealed class MainWindow : Window
{
    // Цвета legacy-версии (URealHoliday.pas, URealHoliday.dfm).
    private static readonly IBrush TextBackground = Brush("#ECF9FF");
    private static readonly IBrush PanelBackground = Brush("#D5F0FF");
    private static readonly IBrush TodayHeader = Brush("#FF0000");
    private static readonly IBrush TomorrowHeader = Brush("#0000BF");
    private static readonly IBrush LaterHeader = Brush("#002346");
    private static readonly IBrush EventText = Brush("#22292F");
    private static readonly IBrush Accent = Brush("#0078B3");
    private static readonly IBrush ButtonText = Brush("#0058C0");
    private const double InactiveOpacity = 200 / 255.0;
    private const double LinkMinWidth = 425;

    private readonly SelectableTextBlock _report;
    private readonly SelectableTextBlock _messages;
    private readonly Control _link;
    private WindowSettings _settings;
    private DateOnly _shownDate;

    public MainWindow(WindowIcon icon)
    {
        Icon = icon;
        Topmost = true;
        MinWidth = WindowSettings.MinWindowSize;
        MinHeight = WindowSettings.MinWindowSize;
        Width = 464;
        Height = 442;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _settings = SettingsLocation.Load();
        ApplyWindowSettings();

        _report = new SelectableTextBlock
        {
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Times New Roman, serif"),
            Foreground = EventText,
            Margin = new Thickness(16, 8),
        };
        _messages = new SelectableTextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.Firebrick,
            FontSize = 12,
            Margin = new Thickness(16, 0, 16, 8),
            IsVisible = false,
        };
        _link = CreateLink();

        var smaller = FontButton("−", "Уменьшить шрифт", () => ChangeFont(_settings.WithSmallerFont()));
        var larger = FontButton("+", "Увеличить шрифт", () => ChangeFont(_settings.WithLargerFont()));
        var ok = new Button
        {
            Content = "ОК",
            FontSize = 15,
            FontWeight = FontWeight.Bold,
            Foreground = ButtonText,
            MinWidth = 90,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            IsDefault = true,
        };
        ok.Click += (_, _) => Hide();

        var bottom = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,*"), Margin = new Thickness(6) };
        var fontButtons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { smaller, larger } };
        bottom.Children.Add(fontButtons);
        Grid.SetColumn(ok, 1);
        bottom.Children.Add(ok);
        Grid.SetColumn(_link, 2);
        bottom.Children.Add(_link);

        var bottomPanel = new Border { Background = PanelBackground, Child = bottom };
        DockPanel.SetDock(bottomPanel, Dock.Bottom);
        // Предупреждения вне прокрутки: длинный список не должен их прятать.
        var messagesPanel = new Border { Background = TextBackground, Child = _messages };
        DockPanel.SetDock(messagesPanel, Dock.Bottom);
        Content = new DockPanel
        {
            Children =
            {
                bottomPanel,
                messagesPanel,
                new Border
                {
                    Background = TextBackground,
                    Child = new ScrollViewer { Content = _report },
                },
            },
        };
        Opened += (_, _) => EnsureOnScreen();

        Activated += (_, _) =>
        {
            Opacity = 1;
            // Программа может провисеть в трее до следующего дня.
            if (_shownDate != Today)
                Reload();
        };
        Deactivated += (_, _) => Opacity = InactiveOpacity;
        SizeChanged += (_, e) => _link.IsVisible = e.NewSize.Width >= LinkMinWidth;
        KeyDown += OnKeyDown;
        Closing += (_, _) => SaveWindowSettings();

        Reload();
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public void ShowFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    private void Reload()
    {
        _shownDate = Today;
        Title = RussianText.TodayTitle(_shownDate);
        var load = new HolidayLoader(new PhysicalFileReader()).Load(AppContext.BaseDirectory);
        var groups = UpcomingEvents.Select(load.Events, _shownDate, load.ShowOnlyToday);
        RenderReport(ReportLines.Build(groups));
        _messages.Text = string.Join('\n', load.Messages.Select(m => m.Text));
        _messages.IsVisible = load.Messages.Count > 0;
        _report.FontSize = _settings.FontSize;
    }

    private void RenderReport(IReadOnlyList<ReportLine> lines)
    {
        var inlines = new InlineCollection();
        for (var i = 0; i < lines.Count; i++)
        {
            if (i > 0)
                inlines.Add(new LineBreak());
            var line = lines[i];
            var run = new Run(line.Text);
            switch (line.Kind)
            {
                case ReportLineKind.Header:
                    run.FontWeight = FontWeight.Bold;
                    run.TextDecorations = TextDecorations.Underline;
                    run.Foreground = line.Offset switch { 0 => TodayHeader, 1 => TomorrowHeader, _ => LaterHeader };
                    break;
                case ReportLineKind.Separator:
                case ReportLineKind.NoEvents:
                    run.Foreground = Accent;
                    break;
            }
            inlines.Add(run);
        }
        _report.Inlines = inlines;
    }

    private void ChangeFont(WindowSettings settings)
    {
        _settings = settings;
        _report.FontSize = settings.FontSize;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        // На основной клавиатуре «+» набирается с Shift, поэтому Shift допускается.
        if ((e.KeyModifiers & ~KeyModifiers.Shift) != KeyModifiers.Control)
            return;
        if (e.Key is Key.OemPlus or Key.Add)
            ChangeFont(_settings.WithLargerFont());
        else if (e.Key is Key.OemMinus or Key.Subtract)
            ChangeFont(_settings.WithSmallerFont());
        else
            return;
        e.Handled = true;
    }

    private void ApplyWindowSettings()
    {
        if (_settings.Width is { } width)
            Width = width;
        if (_settings.Height is { } height)
            Height = height;
        if (_settings is { Left: { } left, Top: { } top })
        {
            var position = new PixelPoint(left, top);
            // Если экраны уже известны и сохранённая точка ни на одном из них — открываемся по центру.
            // Иначе ставим позицию, а EnsureOnScreen после открытия поправит её при необходимости.
            if (Screens.All.Count > 0 && !IsOnScreen(position))
                return;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = position;
        }
    }

    // Точка чуть внутри окна: заголовок должен быть на каком-то экране, чтобы окно можно было перетащить.
    private bool IsOnScreen(PixelPoint topLeft) => Screens.ScreenFromPoint(topLeft + new PixelVector(40, 10)) is not null;

    /// <summary>Если монитор, на котором было окно, отключён, переносит окно в центр основного экрана.</summary>
    private void EnsureOnScreen()
    {
        if (IsOnScreen(Position) || Screens.Primary is not { } primary)
            return;
        var area = primary.WorkingArea;
        var size = PixelSize.FromSize(ClientSize, primary.Scaling);
        Position = new PixelPoint(area.X + (area.Width - size.Width) / 2, area.Y + (area.Height - size.Height) / 2);
    }

    private void SaveWindowSettings()
    {
        // У свёрнутого или развёрнутого окна положение и размер не те, что нужно восстановить: храним только шрифт.
        if (WindowState == WindowState.Normal)
        {
            _settings = _settings with
            {
                Left = Position.X,
                Top = Position.Y,
                Width = ClientSize.Width,
                Height = ClientSize.Height,
            };
        }
        _settings.TrySave(SettingsLocation.FilePath);
    }

    private Control CreateLink()
    {
        var link = new TextBlock
        {
            Text = "RealAdmin.ru",
            FontWeight = FontWeight.Bold,
            Foreground = Brush("#8CC6FF"),
            Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        link.PointerEntered += (_, _) => link.Foreground = Brush("#005888");
        link.PointerExited += (_, _) => link.Foreground = Brush("#8CC6FF");
        link.PointerPressed += async (_, e) =>
        {
            e.Handled = true;
            try
            {
                await Launcher.LaunchUriAsync(new Uri("https://realadmin.ru"));
            }
            catch (Exception)
            {
                // Нет браузера или запуск запрещён: ссылка не должна ронять программу.
            }
        };
        return link;
    }

    private static Button FontButton(string text, string tip, Action onClick)
    {
        var button = new Button
        {
            Content = text,
            FontSize = 16,
            Foreground = ButtonText,
            Width = 32,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => onClick();
        return button;
    }

    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color));
}
