using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using System.Windows.Threading;
using Microsoft.Win32;
using RealHoliday.Core;
using Forms = System.Windows.Forms;

namespace RealHoliday.App;

/// <summary>Главное окно: карточки дат с событиями. Вся логика — в RealHoliday.Core.</summary>
internal sealed class MainWindow : Window
{
    private const double LinkMinWidth = 425;

    // Шестерёнка 24×24: восемь зубцов и отверстие.
    private const string GearShape =
        "M10.05,4.96 L10.31,2.14 A10,10 0 0 1 13.69,2.14 L13.95,4.96 A7.3,7.3 0 0 1 15.60,5.65 L17.77,3.83 A10,10 0 0 1 20.17,6.23 L18.35,8.40 A7.3,7.3 0 0 1 19.04,10.05 L21.86,10.31 A10,10 0 0 1 21.86,13.69 L19.04,13.95 A7.3,7.3 0 0 1 18.35,15.60 L20.17,17.77 A10,10 0 0 1 17.77,20.17 L15.60,18.35 A7.3,7.3 0 0 1 13.95,19.04 L13.69,21.86 A10,10 0 0 1 10.31,21.86 L10.05,19.04 A7.3,7.3 0 0 1 8.40,18.35 L6.23,20.17 A10,10 0 0 1 3.83,17.77 L5.65,15.60 A7.3,7.3 0 0 1 4.96,13.95 L2.14,13.69 A10,10 0 0 1 2.14,10.31 L4.96,10.05 A7.3,7.3 0 0 1 5.65,8.40 L3.83,6.23 A10,10 0 0 1 6.23,3.83 L8.40,5.65 A7.3,7.3 0 0 1 10.05,4.96 Z M15.2,12 A3.2,3.2 0 1 1 8.8,12 A3.2,3.2 0 1 1 15.2,12 Z";

    private readonly StackPanel _cards;
    private readonly Border _messagesPanel;
    private readonly TextBox _messages;
    private readonly Border _bottomPanel;
    /// <summary>Тексты интерфейса на языке пользователя (docs/SPEC.md, 4.6).</summary>
    public UiText Strings { get; private set; }

    private readonly Border _link;
    private readonly TextBlock _linkText = new()
    {
        Text = "RealAdmin.ru",
        FontSize = 13,
        FontWeight = FontWeights.Medium,
        VerticalAlignment = VerticalAlignment.Center,
    };
    // Значок «внешняя ссылка»: стрелка из квадрата.
    private readonly Path _linkIcon = new()
    {
        Data = Geometry.Parse("M7,1 L11,1 L11,5 M11,1 L5.5,6.5 M9,7.5 L9,11 L1,11 L1,3 L4.5,3"),
        StrokeThickness = 1.4,
        StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round,
        StrokeLineJoin = PenLineJoin.Round,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(6, 0, 0, 0),
    };
    private bool _linkHover;
    private readonly Button _okButton;
    private readonly TextBlock _okText;
    private readonly ComboBox _period;
    private readonly Button _settingsButton;
    private SettingsWindow? _settingsWindow;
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
    private bool _dark;
    private readonly Garland _garland = new() { Visibility = Visibility.Collapsed };
    private readonly Snowfall _snowfall = new();

    public MainWindow()
    {
        Topmost = true;
        MinWidth = WindowSettings.MinWindowSize;
        MinHeight = WindowSettings.MinWindowSize;
        Width = 464;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        FontFamily = new FontFamily("Segoe UI");
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);

        _settings = SettingsLocation.Load();
        Strings = StringsFor(_settings);
        if (_settings is { Left: { } left, Top: { } top } && IsOnScreen(left, top))
            WindowStartupLocation = WindowStartupLocation.Manual;

        _cards = new StackPanel { Margin = new Thickness(14, 14, 14, 10) };
        _messages = new TextBox { Style = (Style)FindResource(Styles.SelectableText), FontSize = 12 };
        _messagesPanel = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8, 12, 8),
            Margin = new Thickness(14, 0, 14, 10),
            Child = _messages,
            Visibility = Visibility.Collapsed,
        };
        _link = CreateLink();

        _periodLabel = new TextBlock { Text = Strings.PeriodLabel, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
        var period = _period = new ComboBox
        {
            FontSize = 13,
            MinWidth = 96,
            ItemsSource = UpcomingEvents.DayChoices.Select(Strings.Days).ToList(),
            SelectedIndex = IndexOfDays(_settings.Days),
            ToolTip = Strings.PeriodTip,
            Margin = new Thickness(8, 0, 0, 0),
        };
        period.SelectionChanged += (_, _) =>
        {
            if (period.SelectedIndex >= 0)
                ChangeDays(UpcomingEvents.DayChoices[period.SelectedIndex]);
        };
        _periodRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = new Thickness(14, 12, 14, 0),
            Children = { _periodLabel, period },
        };

        _okButton = new Button
        {
            Style = (Style)FindResource(Styles.AccentButton),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children =
                {
                    new Path
                    {
                        Data = Geometry.Parse("M1,6 L5,10 L13,1"),
                        Stroke = Brushes.White,
                        StrokeThickness = 2,
                        StrokeStartLineCap = PenLineCap.Round,
                        StrokeEndLineCap = PenLineCap.Round,
                        StrokeLineJoin = PenLineJoin.Round,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 8, 0),
                    },
                    (_okText = new TextBlock { Text = Strings.Ok, VerticalAlignment = VerticalAlignment.Center }),
                },
            },
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            MinWidth = 150,
            Height = 36,
            Padding = new Thickness(30, 0, 30, 0),
            IsDefault = true,
            ToolTip = Strings.OkTip,
        };
        _okButton.Click += (_, _) => Hide();
        // Мягкая цветная тень под кнопкой — отдельным слоем, чтобы текст кнопки оставался чётким.
        _okShadow = new Border { CornerRadius = new CornerRadius(10), Margin = new Thickness(2, 3, 2, 0) };
        var ok = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Children = { _okShadow, _okButton },
        };

        var bottom = CardViews.Columns(new GridLength(1, GridUnitType.Star), GridLength.Auto, new GridLength(1, GridUnitType.Star));
        bottom.Margin = new Thickness(14, 10, 14, 10);
        Grid.SetColumn(ok, 1);
        bottom.Children.Add(ok);
        var gear = new Path
        {
            Data = Geometry.Parse(GearShape),
            StrokeThickness = 1.8,
            StrokeLineJoin = PenLineJoin.Round,
        };
        // Цвет — как у текста кнопки: меняется вместе с темой и при наведении.
        gear.SetBinding(Shape.StrokeProperty, new Binding(nameof(Foreground)) { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Button), 1) });
        _settingsButton = new Button
        {
            Style = (Style)FindResource(Styles.FlatButton),
            Content = new Viewbox { Width = 20, Height = 20, Child = new Canvas { Width = 24, Height = 24, Children = { gear } } },
            Padding = new Thickness(8, 6, 8, 6),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Cursor = Cursors.Hand,
            ToolTip = Strings.SettingsTip,
        };
        // Кнопка без текста: имя для программ чтения с экрана.
        AutomationProperties.SetName(_settingsButton, Strings.SettingsTip);
        AutomationProperties.SetAutomationId(_settingsButton, "settings");
        _settingsButton.Click += (_, _) => OpenSettings();
        bottom.Children.Add(_settingsButton);
        Grid.SetColumn(_link, 2);
        bottom.Children.Add(_link);
        _bottomPanel = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Child = bottom };

        var scroller = new ScrollViewer
        {
            Content = _cards,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
        };
        SmoothScroll.Attach(scroller);

        DockPanel.SetDock(_garland, Dock.Top);
        DockPanel.SetDock(_periodRow, Dock.Top);
        DockPanel.SetDock(_bottomPanel, Dock.Bottom);
        // Предупреждения вне прокрутки: длинный список не должен их прятать.
        DockPanel.SetDock(_messagesPanel, Dock.Bottom);
        var root = new DockPanel
        {
            Children =
            {
                _garland,
                _periodRow,
                _bottomPanel,
                _messagesPanel,
                scroller,
            },
        };
        // Ширина клиентской области, как в legacy: узкое окно прячет ссылку.
        root.SizeChanged += (_, e) => _link.Visibility = e.NewSize.Width >= LinkMinWidth ? Visibility.Visible : Visibility.Collapsed;
        // Снег — поверх списка; щелчки проходят сквозь него.
        Content = new Grid { Children = { root, _snowfall } };
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && IsNewYear)
                StartSnow();
            else
                _snowfall.Stop();
        };

        _notifyTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _notifyTimer.Tick += (_, _) =>
        {
            // Окно может провисеть открытым через полночь (или компьютер — проснуться утром):
            // список и заголовок переходят на новый день сами, без щелчка по окну.
            if (_shownDate != Today)
                Reload();
            CheckNotification();
        };
        _notifyTimer.Start();

        SourceInitialized += (_, _) =>
        {
            ApplyWindowSettings();
            Native.SetDarkTitleBar(this, _dark);
        };
        ContentRendered += (_, _) =>
        {
            // Запуск после времени уведомления с открытым окном: день считается обработанным сразу.
            CheckNotification();
        };
        Activated += (_, _) =>
        {
            // Программа может провисеть в трее до следующего дня; таймер догонит не сразу.
            if (_shownDate != Today)
                Reload();
        };
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        PreviewKeyDown += OnPreviewKeyDown;
        // Preview: событие нужно перехватить раньше ScrollViewer, который прокручивает список колесом.
        PreviewMouseWheel += OnPreviewMouseWheel;
        Closing += OnClosing;
        Closed += (_, _) => SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;

        // Сначала цвета, затем одна отрисовка карточек в Reload.
        _dark = ResolveDark();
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
        if (!Day.IsEmpty)
            ShowNotification(Day);
    }

    /// <summary>Показывает уведомление на сегодня сейчас, даже если событий нет (пункт меню трея).</summary>
    public void ShowNotificationNow()
    {
        Reload();
        ShowNotification(Day);
    }

    private void ShowNotification(DailyNotification notification)
    {
        _notification?.Close();
        var window = new NotificationWindow(notification, Strings, _palette, ShowFromTray);
        window.Closed += (_, _) =>
        {
            if (_notification == window)
                _notification = null;
        };
        _notification = window;
        window.Show();
    }

    /// <summary>События на сегодня и завтра: для значка в трее.</summary>
    public DailyNotification Day { get; private set; } = new(default, [], []);

    /// <summary>Файлы перечитаны, наступил новый день или сменился язык.</summary>
    public event Action? EventsReloaded;

    /// <summary>Сейчас действует новогоднее оформление (docs/SPEC.md, 4.8).</summary>
    private bool IsNewYear => _settings.Seasonal && Season.IsNewYear(_shownDate);

    // Размер окна известен только после разметки.
    private void StartSnow() =>
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
        {
            if (IsVisible && IsNewYear)
                _snowfall.Start(_palette.Snow);
        }));

    public void SetSeasonal(bool value)
    {
        Save(_settings with { Seasonal = value });
        ApplySeason();
        RenderCards();
        if (IsNewYear)
            StartSnow();
        else
            _snowfall.Stop();
    }

    private void ApplySeason() => _garland.Visibility = IsNewYear ? Visibility.Visible : Visibility.Collapsed;

    private void Reload()
    {
        _shownDate = Today;
        ApplySeason();
        Title = Strings.WindowTitle(_shownDate);
        var load = new HolidayLoader(new PhysicalFileReader()).Load(AppDomain.CurrentDomain.BaseDirectory);
        _onlyToday = load.ShowOnlyToday;
        _events = load.Events;
        // В режиме «только сегодня» из option.ini период не действует.
        _periodRow.Visibility = _onlyToday ? Visibility.Collapsed : Visibility.Visible;
        _groups = UpcomingEvents.Select(load.Events, _shownDate, _onlyToday, _settings.Days);
        _messages.Text = string.Join("\n", load.Messages.Select(Strings.Format));
        _messagesPanel.Visibility = load.Messages.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Day = DailyNotification.Build(_events, _shownDate, _onlyToday);
        RenderCards();
        EventsReloaded?.Invoke();
    }

    /// <summary>Тема Windows могла смениться (Параметры → Персонализация → Цвета).</summary>
    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category != UserPreferenceCategory.General)
            return;
        Dispatcher.BeginInvoke(new Action(ApplyTheme));
    }

    private bool ResolveDark() => _settings.Theme switch
    {
        WindowSettings.LightTheme => false,
        WindowSettings.DarkTheme => true,
        _ => SystemTheme.IsDark,
    };

    /// <summary>Тёмная ли сейчас тема (выбранная в настройках или системная).</summary>
    public bool IsDark => _dark;

    /// <summary>Цвета текущей темы.</summary>
    public Palette Palette => _palette;

    /// <summary>Тема сменилась: окно настроек перекрашивает заголовок.</summary>
    public event Action? ThemeChanged;

    private void ApplyTheme()
    {
        var dark = ResolveDark();
        if (dark == _dark)
            return;
        _dark = dark;
        ApplyThemeColors();
        RenderCards();
        Native.SetDarkTitleBar(this, _dark);
        ThemeChanged?.Invoke();
    }

    // ---- Настройки из окна настроек: применяются и сохраняются сразу (docs/SPEC.md, 4.7). ----

    public WindowSettings Settings => _settings;

    /// <summary>Язык сменился: окно настроек и меню трея берут новые тексты.</summary>
    public event Action? LanguageChanged;

    private void Save(WindowSettings settings)
    {
        _settings = settings;
        _settings.TrySave(SettingsLocation.FilePath);
    }

    public void SetNotifyAt(int minutes) => Save(_settings with { NotifyAt = minutes });

    public void SetTheme(string? theme)
    {
        Save(_settings with { Theme = theme });
        ApplyTheme();
    }

    public void SetLanguage(string? language)
    {
        Save(_settings with { Language = language });
        var strings = StringsFor(_settings);
        if (strings == Strings)
            return;
        Strings = strings;
        _periodLabel.Text = Strings.PeriodLabel;
        var index = _period.SelectedIndex;
        _period.ItemsSource = UpcomingEvents.DayChoices.Select(Strings.Days).ToList();
        _period.SelectedIndex = index;
        _period.ToolTip = Strings.PeriodTip;
        _okText.Text = Strings.Ok;
        _okButton.ToolTip = Strings.OkTip;
        _link.ToolTip = Strings.LinkTip;
        _settingsButton.ToolTip = Strings.SettingsTip;
        AutomationProperties.SetName(_settingsButton, Strings.SettingsTip);
        Reload();
        LanguageChanged?.Invoke();
    }

    private static UiText StringsFor(WindowSettings settings) =>
        UiText.For(settings.Language ?? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    /// <summary>Перечитать файлы событий: option.ini изменён в окне настроек.</summary>
    public void ReloadEvents() => Reload();

    public void OpenSettings()
    {
        if (_settingsWindow is not null)
        {
            if (_settingsWindow.WindowState == WindowState.Minimized)
                _settingsWindow.WindowState = WindowState.Normal;
            _settingsWindow.Activate();
            return;
        }
        _settingsWindow = new SettingsWindow(this);
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }

    /// <summary>Выбирает палитру под светлую или тёмную тему системы; карточки перерисовывает вызывающий.</summary>
    private void ApplyThemeColors()
    {
        _palette = Palette.For(_dark);
        _palette.ApplyTo(Application.Current.Resources);
        Background = _palette.WindowBackground;
        _bottomPanel.Background = _palette.WindowBackground;
        _bottomPanel.BorderBrush = _palette.CardBorder;
        _messagesPanel.Background = _palette.WarningBackground;
        _messages.Foreground = _palette.WarningText;
        _garland.Wire = _palette.GarlandWire;
        ApplyLinkColors();
        _periodLabel.Foreground = _palette.SecondaryText;
        _okShadow.Background = _palette.ButtonBackground;
        _okShadow.Effect = CardViews.Shadow(_palette.ButtonShadow, 10, 0);
    }

    private void RenderCards()
    {
        _cards.Children.Clear();
        if (_groups.Count == 0)
        {
            _cards.Children.Add(CardViews.Card(_palette, isToday: false,
                CardViews.EmptyState(_palette, _onlyToday ? Strings.NoEventsToday : Strings.NoUpcomingEvents(_settings.Days), _settings.FontSize)));
            // В режиме «только сегодня» будущие события не показываются нигде.
            if (!_onlyToday && UpcomingEvents.Next(_events, _shownDate, _settings.Days) is { } next)
            {
                CardViews.Add(_cards, 14, new TextBlock
                {
                    Text = Strings.NextEvent,
                    FontSize = Math.Max(11, _settings.FontSize * 0.8),
                    Foreground = _palette.SecondaryText,
                    Margin = new Thickness(4, 0, 0, 0),
                });
                CardViews.Add(_cards, 6, DayCard(next));
            }
            return;
        }
        foreach (var group in _groups)
            CardViews.Add(_cards, 10, DayCard(group));
    }

    private Border DayCard(DayGroup group)
    {
        var isToday = group.Offset == 0;
        var newYear = IsNewYear && group.Date is ({ Month: 12, Day: 31 } or { Month: 1, Day: 1 });
        var content = CardViews.Stack(6, CardViews.DayHeader(_palette, Strings, group.Date, group.Offset, _settings.FontSize));
        foreach (var shown in group.Events)
            CardViews.Add(content, 6, CardViews.EventRow(_palette, Strings, shown, isToday, _settings.FontSize, newYear: newYear));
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

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control || e.Delta == 0)
            return;
        ChangeFont(e.Delta > 0 ? _settings.WithLargerFont() : _settings.WithSmallerFont());
        e.Handled = true;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        // На основной клавиатуре «+» набирается с Shift, поэтому Shift допускается.
        if ((Keyboard.Modifiers & ~ModifierKeys.Shift) != ModifierKeys.Control)
            return;
        if (e.Key is Key.OemPlus or Key.Add)
            ChangeFont(_settings.WithLargerFont());
        else if (e.Key is Key.OemMinus or Key.Subtract)
            ChangeFont(_settings.WithSmallerFont());
        else
            return;
        e.Handled = true;
    }

    /// <summary>
    /// Положение — в пикселях экрана, размер — клиентской области в точках (как в прежних версиях, docs/SPEC.md, 4.2).
    /// Вызывается, когда окно Windows уже создано, но ещё не показано.
    /// </summary>
    private void ApplyWindowSettings()
    {
        var hwnd = Native.Handle(this);
        if (_settings.Width is not null || _settings.Height is not null)
        {
            // Рамка и заголовок: разница между внешним размером окна и клиентской областью.
            Native.GetWindowRect(hwnd, out var window);
            Native.GetClientRect(hwnd, out var client);
            var dpi = VisualTreeHelper.GetDpi(this);
            if (_settings.Width is { } width)
                Width = width + (window.Width - client.Width) / dpi.DpiScaleX;
            if (_settings.Height is { } height)
                Height = height + (window.Height - client.Height) / dpi.DpiScaleY;
            if (WindowStartupLocation != WindowStartupLocation.Manual)
            {
                // WPF центрирует окно ещё до этого места, по размеру по умолчанию: с сохранённым размером центрируем заново.
                var area = Forms.Screen.FromHandle(hwnd).WorkingArea;
                var w = (int)Math.Round(Width * dpi.DpiScaleX);
                var h = (int)Math.Round(Height * dpi.DpiScaleY);
                Native.MoveTo(hwnd, area.Left + Math.Max(0, (area.Width - w) / 2), area.Top + Math.Max(0, (area.Height - h) / 2));
            }
        }
        if (WindowStartupLocation == WindowStartupLocation.Manual && _settings is { Left: { } left, Top: { } top })
            Native.MoveTo(hwnd, left, top);
    }

    // Точка чуть внутри окна: заголовок должен быть на каком-то экране, чтобы окно можно было перетащить.
    private static bool IsOnScreen(int left, int top) =>
        Forms.Screen.AllScreens.Any(s => s.Bounds.Contains(left + 40, top + 10));

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _notifyTimer.Stop();
        _notification?.Close();
        _settingsWindow?.Close();
        // У свёрнутого или развёрнутого окна положение и размер не те, что нужно восстановить: храним только шрифт.
        var hwnd = Native.Handle(this);
        if (WindowState == WindowState.Normal && hwnd != IntPtr.Zero
            && Native.GetWindowRect(hwnd, out var window) && Native.GetClientRect(hwnd, out var client))
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            _settings = _settings with
            {
                Left = window.Left,
                Top = window.Top,
                Width = Math.Round(client.Width / dpi.DpiScaleX, 1),
                Height = Math.Round(client.Height / dpi.DpiScaleY, 1),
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
            Padding = new Thickness(10, 6, 10, 6),
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = Strings.LinkTip,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { _linkText, _linkIcon },
            },
        };
        link.MouseEnter += (_, _) => SetLinkHover(true);
        link.MouseLeave += (_, _) => SetLinkHover(false);
        link.MouseLeftButtonUp += (_, e) =>
        {
            e.Handled = true;
            try
            {
                Process.Start(new ProcessStartInfo("https://realadmin.ru") { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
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
