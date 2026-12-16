using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Главное окно: карточки дат с событиями. Вся логика — в RealHoliday.Core.</summary>
internal sealed class MainWindow : Window
{
    private const double LinkMinWidth = 425;

    private readonly StackPanel _cards;
    private readonly Border _messagesPanel;
    private readonly SelectableTextBlock _messages;
    private readonly Border _bottomPanel;
    private readonly TextBlock _link;
    private readonly Button[] _fontButtons;
    private readonly TextBlock _periodLabel;
    private readonly StackPanel _periodRow;
    private bool _onlyToday;
    private WindowSettings _settings;
    private DateOnly _shownDate;
    private IReadOnlyList<DayGroup> _groups = [];
    private Palette _palette = Palette.Light;

    public MainWindow(WindowIcon icon)
    {
        Icon = icon;
        Topmost = true;
        MinWidth = WindowSettings.MinWindowSize;
        MinHeight = WindowSettings.MinWindowSize;
        Width = 464;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        _settings = SettingsLocation.Load();
        ApplyWindowSettings();

        _cards = new StackPanel { Spacing = 10, Margin = new Thickness(14, 14, 14, 10) };
        _messages = new SelectableTextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        _messagesPanel = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8),
            Margin = new Thickness(14, 0, 14, 10),
            Child = _messages,
            IsVisible = false,
        };
        _link = CreateLink();

        _periodLabel = new TextBlock { Text = "Ближайшие", FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        var period = new ComboBox
        {
            FontSize = 13,
            ItemsSource = UpcomingEvents.DayChoices.Select(RussianText.Days).ToList(),
            SelectedIndex = IndexOfDays(_settings.Days),
        };
        ToolTip.SetTip(period, "Сколько дней вперёд показывать");
        period.SelectionChanged += (_, _) =>
        {
            if (period.SelectedIndex >= 0)
                ChangeDays(UpcomingEvents.DayChoices[period.SelectedIndex]);
        };
        _periodRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Margin = new Thickness(14, 12, 14, 0),
            Children = { _periodLabel, period },
        };

        _fontButtons =
        [
            FontButton("A−", "Уменьшить шрифт (Ctrl+−)", () => ChangeFont(_settings.WithSmallerFont())),
            FontButton("A+", "Увеличить шрифт (Ctrl++)", () => ChangeFont(_settings.WithLargerFont())),
        ];
        var ok = new Button
        {
            Content = "ОК",
            FontWeight = FontWeight.SemiBold,
            MinWidth = 110,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Center,
            IsDefault = true,
            Classes = { "accent" },
        };
        ToolTip.SetTip(ok, "Свернуть в трей");
        ok.Click += (_, _) => Hide();

        var bottom = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,*"), Margin = new Thickness(14, 10) };
        bottom.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { _fontButtons[0], _fontButtons[1] } });
        Grid.SetColumn(ok, 1);
        bottom.Children.Add(ok);
        Grid.SetColumn(_link, 2);
        bottom.Children.Add(_link);
        _bottomPanel = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Child = bottom };

        DockPanel.SetDock(_periodRow, Dock.Top);
        DockPanel.SetDock(_bottomPanel, Dock.Bottom);
        // Предупреждения вне прокрутки: длинный список не должен их прятать.
        DockPanel.SetDock(_messagesPanel, Dock.Bottom);
        Content = new DockPanel
        {
            Children =
            {
                _periodRow,
                _bottomPanel,
                _messagesPanel,
                new ScrollViewer { Content = _cards },
            },
        };

        Opened += (_, _) => EnsureOnScreen();
        Activated += (_, _) =>
        {
            // Программа может провисеть в трее до следующего дня.
            if (_shownDate != Today)
                Reload();
        };
        ActualThemeVariantChanged += (_, _) =>
        {
            ApplyThemeColors();
            RenderCards();
        };
        SizeChanged += (_, e) => _link.IsVisible = e.NewSize.Width >= LinkMinWidth;
        KeyDown += OnKeyDown;
        Closing += (_, _) => SaveWindowSettings();

        // Сначала цвета и кнопки шрифта, затем одна отрисовка карточек в Reload.
        ApplyThemeColors();
        UpdateFontButtons();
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
        _onlyToday = load.ShowOnlyToday;
        // В режиме «только сегодня» из option.ini период не действует.
        _periodRow.IsVisible = !_onlyToday;
        _groups = UpcomingEvents.Select(load.Events, _shownDate, _onlyToday, _settings.Days);
        _messages.Text = string.Join('\n', load.Messages.Select(m => m.Text));
        _messagesPanel.IsVisible = load.Messages.Count > 0;
        RenderCards();
    }

    /// <summary>Выбирает палитру под светлую или тёмную тему системы; карточки перерисовывает вызывающий.</summary>
    private void ApplyThemeColors()
    {
        _palette = ActualThemeVariant == ThemeVariant.Dark ? Palette.Dark : Palette.Light;
        Background = _palette.WindowBackground;
        _bottomPanel.Background = _palette.WindowBackground;
        _bottomPanel.BorderBrush = _palette.CardBorder;
        _messagesPanel.Background = _palette.WarningBackground;
        _messages.Foreground = _palette.WarningText;
        _link.Foreground = _palette.Accent;
        _periodLabel.Foreground = _palette.SecondaryText;
    }

    private void RenderCards()
    {
        _cards.Children.Clear();
        if (_groups.Count == 0)
        {
            _cards.Children.Add(Card(isToday: false,
                new TextBlock
                {
                    Text = _onlyToday ? RussianText.NoEventsToday : RussianText.NoUpcomingEvents(_settings.Days),
                    FontSize = _settings.FontSize,
                    Foreground = _palette.SecondaryText,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 12),
                }));
            return;
        }
        foreach (var group in _groups)
            _cards.Children.Add(DayCard(group));
    }

    private Border DayCard(DayGroup group)
    {
        var isToday = group.Offset == 0;
        var fontSize = _settings.FontSize;

        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 0, 0, 4) };
        header.Children.Add(new TextBlock
        {
            Text = RussianText.RelativeDay(group.Offset),
            FontSize = fontSize * 1.1,
            FontWeight = FontWeight.Bold,
            Foreground = isToday ? _palette.TodayAccent : _palette.Accent,
            VerticalAlignment = VerticalAlignment.Center,
        });
        var caption = new TextBlock
        {
            Text = RussianText.DateCaption(group.Date),
            FontSize = fontSize * 0.8,
            Foreground = _palette.SecondaryText,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 0, 0),
        };
        Grid.SetColumn(caption, 1);
        header.Children.Add(caption);

        var content = new StackPanel { Spacing = 6, Children = { header } };
        foreach (var shown in group.Events)
            content.Children.Add(EventRow(shown, isToday));
        return Card(isToday, content);
    }

    private Grid EventRow(ShownEvent shown, bool isToday)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        row.Children.Add(new SelectableTextBlock
        {
            Text = shown.Record.Text,
            FontSize = _settings.FontSize,
            Foreground = _palette.Text,
            TextWrapping = TextWrapping.Wrap,
            VerticalAlignment = VerticalAlignment.Center,
        });
        if (shown.Age is { } age)
        {
            var badge = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = isToday ? _palette.TodayBadgeBackground : _palette.BadgeBackground,
                Child = new TextBlock
                {
                    Text = RussianText.Age(age),
                    FontSize = Math.Max(11, _settings.FontSize * 0.75),
                    FontWeight = FontWeight.SemiBold,
                    Foreground = isToday ? _palette.TodayBadgeText : _palette.BadgeText,
                },
            };
            Grid.SetColumn(badge, 1);
            row.Children.Add(badge);
        }
        return row;
    }

    private Border Card(bool isToday, Control child) => new()
    {
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(16, 12),
        Background = _palette.CardBackground,
        BorderBrush = isToday ? _palette.TodayAccent : _palette.CardBorder,
        BorderThickness = new Thickness(isToday ? 1.5 : 1),
        Child = child,
    };

    private void UpdateFontButtons()
    {
        _fontButtons[0].IsEnabled = _settings.FontSize > WindowSettings.MinFontSize;
        _fontButtons[1].IsEnabled = _settings.FontSize < WindowSettings.MaxFontSize;
    }

    private static int IndexOfDays(int days)
    {
        var choices = UpcomingEvents.DayChoices.ToList();
        var index = choices.IndexOf(days);
        return index >= 0 ? index : choices.IndexOf(UpcomingEvents.DefaultDays);
    }

    private void ChangeDays(int days)
    {
        if (days == _settings.Days)
            return;
        _settings = _settings with { Days = days };
        Reload();
    }

    private void ChangeFont(WindowSettings settings)
    {
        _settings = settings;
        UpdateFontButtons();
        RenderCards();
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

    private TextBlock CreateLink()
    {
        var link = new TextBlock
        {
            Text = "RealAdmin.ru",
            FontWeight = FontWeight.SemiBold,
            Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
        };
        link.PointerEntered += (_, _) => link.TextDecorations = TextDecorations.Underline;
        link.PointerExited += (_, _) => link.TextDecorations = null;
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
            FontSize = 13,
            MinWidth = 38,
            HorizontalContentAlignment = HorizontalAlignment.Center,
        };
        ToolTip.SetTip(button, tip);
        button.Click += (_, _) => onClick();
        return button;
    }
}

/// <summary>Цвета светлой и тёмной темы.</summary>
internal sealed record Palette(
    IBrush WindowBackground,
    IBrush CardBackground,
    IBrush CardBorder,
    IBrush Text,
    IBrush SecondaryText,
    IBrush Accent,
    IBrush TodayAccent,
    IBrush BadgeBackground,
    IBrush BadgeText,
    IBrush TodayBadgeBackground,
    IBrush TodayBadgeText,
    IBrush WarningBackground,
    IBrush WarningText)
{
    public static Palette Light { get; } = new(
        B("#F3F4F6"), B("#FFFFFF"), B("#E5E7EB"), B("#1F2937"), B("#6B7280"),
        B("#2563EB"), B("#E11D48"), B("#EFF6FF"), B("#1D4ED8"), B("#FFE4E6"), B("#BE123C"),
        B("#FEF3C7"), B("#92400E"));

    public static Palette Dark { get; } = new(
        B("#1E1F22"), B("#2B2D31"), B("#3A3C42"), B("#E5E7EB"), B("#9CA3AF"),
        B("#60A5FA"), B("#FB7185"), B("#1E3A5F"), B("#BFDBFE"), B("#4C1D2A"), B("#FECDD3"),
        B("#3B2F14"), B("#FCD34D"));

    private static IBrush B(string color) => new SolidColorBrush(Color.Parse(color));
}
