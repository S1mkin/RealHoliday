using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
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
    /// <summary>Тексты интерфейса на языке пользователя (docs/SPEC.md, 4.6).</summary>
    public UiText Strings { get; }

    private readonly Border _link;
    private readonly TextBlock _linkText = new()
    {
        FontSize = 13,
        FontWeight = FontWeight.Medium,
        VerticalAlignment = VerticalAlignment.Center,
    };
    // Значок «внешняя ссылка»: стрелка из квадрата.
    private readonly Avalonia.Controls.Shapes.Path _linkIcon = new()
    {
        Data = Geometry.Parse("M7,1 L11,1 L11,5 M11,1 L5.5,6.5 M9,7.5 L9,11 L1,11 L1,3 L4.5,3"),
        StrokeThickness = 1.4,
        StrokeLineCap = PenLineCap.Round,
        StrokeJoin = PenLineJoin.Round,
        VerticalAlignment = VerticalAlignment.Center,
    };
    private bool _linkHover;
    private readonly Button _okButton;
    private readonly Border _okShadow;
    private readonly TextBlock _periodLabel;
    private readonly StackPanel _periodRow;
    private readonly DispatcherTimer _notifyTimer;
    private bool _onlyToday;
    private IReadOnlyList<EventRecord> _events = [];
    private DateOnly? _notifiedDate;
    private NotificationWindow? _notification;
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
        Strings = UiText.For(_settings.Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
        _linkText.Text = "RealAdmin.ru";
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

        _periodLabel = new TextBlock { Text = Strings.PeriodLabel, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        var period = new ComboBox
        {
            FontSize = 13,
            ItemsSource = UpcomingEvents.DayChoices.Select(Strings.Days).ToList(),
            SelectedIndex = IndexOfDays(_settings.Days),
        };
        ToolTip.SetTip(period, Strings.PeriodTip);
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

        _okButton = new Button
        {
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    new Avalonia.Controls.Shapes.Path
                    {
                        Data = Geometry.Parse("M1,6 L5,10 L13,1"),
                        Stroke = Brushes.White,
                        StrokeThickness = 2,
                        StrokeLineCap = PenLineCap.Round,
                        StrokeJoin = PenLineJoin.Round,
                        VerticalAlignment = VerticalAlignment.Center,
                    },
                    new TextBlock { Text = Strings.Ok, VerticalAlignment = VerticalAlignment.Center },
                },
            },
            FontSize = 14,
            FontWeight = FontWeight.SemiBold,
            MinWidth = 120,
            Height = 36,
            Padding = new Thickness(22, 0),
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            IsDefault = true,
            Classes = { "accent" },
        };
        ToolTip.SetTip(_okButton, Strings.OkTip);
        _okButton.Click += (_, _) => Hide();
        // Мягкая цветная тень под кнопкой; цвет задаётся вместе с темой.
        _okShadow = new Border
        {
            CornerRadius = new CornerRadius(10),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = _okButton,
        };

        var bottom = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,*"), Margin = new Thickness(14, 10) };
        Grid.SetColumn(_okShadow, 1);
        bottom.Children.Add(_okShadow);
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

        _notifyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _notifyTimer.Tick += (_, _) => CheckNotification();
        _notifyTimer.Start();

        Opened += (_, _) =>
        {
            EnsureOnScreen();
            // Запуск после времени уведомления с открытым окном: день считается обработанным сразу.
            CheckNotification();
        };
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
        // Tunnel: событие нужно перехватить раньше ScrollViewer, который прокручивает список колесом.
        AddHandler(PointerWheelChangedEvent, OnPointerWheel, RoutingStrategies.Tunnel);
        Closing += (_, _) =>
        {
            _notifyTimer.Stop();
            _notification?.Close();
            SaveWindowSettings();
        };

        // Сначала цвета, затем одна отрисовка карточек в Reload.
        ApplyThemeColors();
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

    /// <summary>Утренние уведомления (пункт меню трея); сохраняется вместе с настройками окна.</summary>
    public bool NotificationsEnabled
    {
        get => _settings.Notifications;
        set
        {
            _settings = _settings with { Notifications = value };
            // Переключатель из трея сохраняется сразу, не дожидаясь закрытия программы.
            _settings.TrySave(SettingsLocation.FilePath);
        }
    }

    /// <summary>Раз в день после заданного времени показывает уведомление, если окно спрятано (docs/SPEC.md, 4.4).</summary>
    private void CheckNotification()
    {
        var now = DateTime.Now;
        if (!_settings.Notifications || !NotificationSchedule.IsDue(now, _notifiedDate, _settings.NotifyTime))
            return;
        _notifiedDate = DateOnly.FromDateTime(now);
        // Окно на экране — список и так виден.
        if (IsVisible && WindowState != WindowState.Minimized)
            return;
        // За ночь файлы событий могли измениться.
        Reload();
        var notification = DailyNotification.Build(_events, _shownDate, _onlyToday);
        if (!notification.IsEmpty)
            ShowNotification(notification);
    }

    /// <summary>Показывает уведомление на сегодня сейчас, даже если событий нет (пункт меню трея).</summary>
    public void ShowNotificationNow()
    {
        Reload();
        ShowNotification(DailyNotification.Build(_events, _shownDate, _onlyToday));
    }

    private void ShowNotification(DailyNotification notification)
    {
        _notification?.Close();
        var window = new NotificationWindow(notification, Strings, Icon!, ShowFromTray);
        window.Closed += (_, _) =>
        {
            if (_notification == window)
                _notification = null;
        };
        _notification = window;
        window.Show();
    }

    private void Reload()
    {
        _shownDate = Today;
        Title = Strings.WindowTitle(_shownDate);
        var load = new HolidayLoader(new PhysicalFileReader()).Load(AppContext.BaseDirectory);
        _onlyToday = load.ShowOnlyToday;
        _events = load.Events;
        // В режиме «только сегодня» из option.ini период не действует.
        _periodRow.IsVisible = !_onlyToday;
        _groups = UpcomingEvents.Select(load.Events, _shownDate, _onlyToday, _settings.Days);
        _messages.Text = string.Join('\n', load.Messages.Select(Strings.Format));
        _messagesPanel.IsVisible = load.Messages.Count > 0;
        RenderCards();
    }

    /// <summary>Выбирает палитру под светлую или тёмную тему системы; карточки перерисовывает вызывающий.</summary>
    private void ApplyThemeColors()
    {
        _palette = Palette.For(ActualThemeVariant);
        Background = _palette.WindowBackground;
        _bottomPanel.Background = _palette.WindowBackground;
        _bottomPanel.BorderBrush = _palette.CardBorder;
        _messagesPanel.Background = _palette.WarningBackground;
        _messages.Foreground = _palette.WarningText;
        ApplyLinkColors();
        _periodLabel.Foreground = _palette.SecondaryText;
        ApplyOkButtonColors();
    }

    /// <summary>Цвета кнопки «ОК» из палитры приложения вместо системного акцентного цвета Fluent.</summary>
    private void ApplyOkButtonColors()
    {
        var r = _okButton.Resources;
        r["AccentButtonBackground"] = _palette.ButtonBackground;
        r["AccentButtonBackgroundPointerOver"] = _palette.ButtonHover;
        r["AccentButtonBackgroundPressed"] = _palette.ButtonPressed;
        foreach (var key in new[] { "AccentButtonForeground", "AccentButtonForegroundPointerOver", "AccentButtonForegroundPressed" })
            r[key] = Brushes.White;
        foreach (var key in new[] { "AccentButtonBorderBrush", "AccentButtonBorderBrushPointerOver", "AccentButtonBorderBrushPressed" })
            r[key] = Brushes.Transparent;
        _okShadow.BoxShadow = new BoxShadows(new BoxShadow
        {
            OffsetY = 3,
            Blur = 10,
            Color = _palette.ButtonShadow,
        });
    }

    private void RenderCards()
    {
        _cards.Children.Clear();
        if (_groups.Count == 0)
        {
            _cards.Children.Add(CardViews.Card(_palette, isToday: false,
                new TextBlock
                {
                    Text = _onlyToday ? Strings.NoEventsToday : Strings.NoUpcomingEvents(_settings.Days),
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
            Text = Strings.RelativeDay(group.Offset),
            FontSize = fontSize * 1.1,
            FontWeight = FontWeight.Bold,
            Foreground = isToday ? _palette.TodayAccent : _palette.Accent,
            VerticalAlignment = VerticalAlignment.Center,
        });
        var caption = new TextBlock
        {
            Text = Strings.DateCaption(group.Date),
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
            content.Children.Add(CardViews.EventRow(_palette, Strings, shown, isToday, _settings.FontSize));
        return CardViews.Card(_palette, isToday, content);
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

    /// <summary>Текущий размер шрифта списка (для пунктов меню трея).</summary>
    public int ListFontSize => _settings.FontSize;

    /// <summary>Размер шрифта изменён (сочетанием клавиш, колесом или из меню трея).</summary>
    public event Action? FontSizeChanged;

    /// <summary>Размер шрифта из меню трея.</summary>
    public void SetListFontSize(int size) => ChangeFont(_settings with { FontSize = WindowSettings.ClampFontSize(size) });

    private void ChangeFont(WindowSettings settings)
    {
        if (settings.FontSize == _settings.FontSize)
            return;
        _settings = settings;
        RenderCards();
        FontSizeChanged?.Invoke();
    }

    private void OnPointerWheel(object? sender, PointerWheelEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control || e.Delta.Y == 0)
            return;
        ChangeFont(e.Delta.Y > 0 ? _settings.WithLargerFont() : _settings.WithSmallerFont());
        e.Handled = true;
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

    /// <summary>Ссылка-«призрак»: спокойный серый текст со значком, при наведении — подложка и акцентный цвет.</summary>
    private Border CreateLink()
    {
        var link = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 6),
            Background = Brushes.Transparent,
            Cursor = new Cursor(StandardCursorType.Hand),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Children = { _linkText, _linkIcon },
            },
        };
        ToolTip.SetTip(link, Strings.LinkTip);
        link.PointerEntered += (_, _) => SetLinkHover(true);
        link.PointerExited += (_, _) => SetLinkHover(false);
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

    private void SetLinkHover(bool hover)
    {
        _linkHover = hover;
        ApplyLinkColors();
    }

    private void ApplyLinkColors()
    {
        var foreground = _linkHover ? _palette.Accent : _palette.SecondaryText;
        _link.Background = _linkHover ? _palette.BadgeBackground : Brushes.Transparent;
        _linkText.Foreground = foreground;
        _linkIcon.Stroke = foreground;
    }
}
