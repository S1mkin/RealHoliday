using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using RealHoliday.Core;
using Path = System.Windows.Shapes.Path;

namespace RealHoliday.App;

/// <summary>
/// Окно настроек (docs/SPEC.md, 4.7): списки событий (option.ini), уведомления, внешний вид, запуск.
/// Каждое изменение применяется и сохраняется сразу; «Готово» только закрывает окно.
/// </summary>
internal sealed class SettingsWindow : Window
{
    private static readonly string ProgramDirectory = AppDomain.CurrentDomain.BaseDirectory;
    private static string OptionsPath => System.IO.Path.Combine(ProgramDirectory, HolidayLoader.OptionsFileName);

    private readonly MainWindow _main;
    private readonly ScrollViewer _scroller;
    private readonly Border _footer = new() { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(16, 10, 16, 12) };
    private TextBlock? _fontValue;
    private string? _optionsError;
    private bool _rebuildPending;

    public SettingsWindow(MainWindow main)
    {
        _main = main;
        Width = 520;
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height * 0.92;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        // Главное окно всегда поверх остальных: без этого настройки открывались бы под ним.
        Topmost = true;
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        UseLayoutRounding = true;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        SetResourceReference(BackgroundProperty, "Rh.Window");
        SetResourceReference(ForegroundProperty, "Rh.Text");

        _scroller = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false,
        };
        SmoothScroll.Attach(_scroller);
        _footer.SetResourceReference(Border.BackgroundProperty, "Rh.Card");
        _footer.SetResourceReference(Border.BorderBrushProperty, "Rh.Border");
        DockPanel.SetDock(_footer, Dock.Bottom);
        Content = new DockPanel { Children = { _footer, _scroller } };
        Rebuild();

        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Close();
        };
        SourceInitialized += (_, _) => Native.SetDarkTitleBar(this, _main.IsDark);
        // Вернулись в окно — файлы могли поменяться (например, после «Открыть» и правки в Блокноте),
        // а уведомления и автозапуск — из меню трея.
        Activated += (_, _) =>
        {
            _main.ReloadEvents();
            RequestRebuild();
        };
        // Цвета элементов меняются сами (ресурсы Rh.*); заново строятся плашки разделов и заголовок окна.
        _main.ThemeChanged += OnThemeChanged;
        _main.LanguageChanged += RequestRebuild;
        _main.FontSizeChanged += OnFontSizeChanged;
        Closed += (_, _) =>
        {
            _main.ThemeChanged -= OnThemeChanged;
            _main.LanguageChanged -= RequestRebuild;
            _main.FontSizeChanged -= OnFontSizeChanged;
        };
    }

    private UiText Strings => _main.Strings;
    private Palette Palette => _main.Palette;

    private void OnThemeChanged()
    {
        Native.SetDarkTitleBar(this, _main.IsDark);
        RequestRebuild();
    }

    private void OnFontSizeChanged()
    {
        if (_fontValue is not null)
            _fontValue.Text = _main.ListFontSize.ToString();
    }

    /// <summary>Перестроить окно после текущего события: не изнутри обработчика элемента, который будет заменён.</summary>
    private void RequestRebuild()
    {
        if (_rebuildPending)
            return;
        _rebuildPending = true;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            _rebuildPending = false;
            Rebuild();
        }));
    }

    private void Rebuild()
    {
        Title = Strings.SettingsTitle;
        var offset = _scroller.VerticalOffset;
        var sections = new StackPanel { Margin = new Thickness(16, 14, 16, 4) };
        sections.Children.Add(FilesSection());
        sections.Children.Add(NotificationsSection());
        sections.Children.Add(AppearanceSection());
        if (Autostart.ExePath is not null)
            sections.Children.Add(StartupSection());
        _scroller.Content = sections;
        // Новое содержимое ещё не измерено: прокрутка восстанавливается после разметки.
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => _scroller.ScrollToVerticalOffset(offset)));

        _footer.Child = FooterContent();
    }

    // ---- Списки событий ----

    private Border FilesSection()
    {
        var body = new StackPanel();
        var (doc, original, readError) = ReadOptions();
        if (readError is not null)
        {
            // Файл есть, но не читается: править нельзя, иначе сохранение затёрло бы настоящий список.
            body.Children.Add(Warning(Strings.OptionsReadError(readError)));
            return Section(Strings.SectionFiles, Palette.HolidayIconBackground, Palette.HolidayIcon, "M3,4 H13 M3,8 H13 M3,12 H9", body);
        }
        var files = doc.Files;
        if (files.Count == 0)
            body.Children.Add(Secondary(Strings.NoFiles, new Thickness(0, 0, 0, 6)));
        var loader = new HolidayLoader(new PhysicalFileReader());
        for (var i = 0; i < files.Count; i++)
            body.Children.Add(FileRow(doc, original, i, loader.Inspect(ProgramDirectory, files[i])));

        if (_optionsError is not null)
            body.Children.Add(Warning(_optionsError));

        var add = new Button { Style = StyleOf(Styles.OutlineButton), Content = Strings.AddFile, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 8, 0, 4) };
        add.Click += (_, _) => AddFiles(doc, original);
        body.Children.Add(add);

        var onlyToday = Toggle(doc.ShowOnlyToday, value => SaveOptions(doc.WithShowOnlyToday(value), original));
        body.Children.Add(Row(Label(Strings.OnlyToday), onlyToday, divider: true));
        body.Children.Add(Secondary(Strings.FilesHint, new Thickness(0, 6, 0, 0)));
        return Section(Strings.SectionFiles, Palette.HolidayIconBackground, Palette.HolidayIcon, "M3,4 H13 M3,8 H13 M3,12 H9", body);
    }

    private Grid FileRow(OptionsDocument doc, byte[]? original, int index, FileStatus status)
    {
        var count = doc.Files.Count;
        var row = CardViews.Columns(GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto, GridLength.Auto);
        row.Margin = new Thickness(-6, 0, -6, 2);

        var order = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) };
        order.Children.Add(Arrow("M1,5 L5,1 L9,5", Strings.MoveUpTip, index > 0, () => SaveOptions(doc.WithFileMoved(index, -1), original)));
        order.Children.Add(Arrow("M1,1 L5,5 L9,1", Strings.MoveDownTip, index < count - 1, () => SaveOptions(doc.WithFileMoved(index, +1), original)));
        row.Children.Add(order);

        var problem = !status.Found || status.Problems.Count > 0;
        var name = new StackPanel { VerticalAlignment = VerticalAlignment.Center, ToolTip = status.FullPath };
        name.Children.Add(new TextBlock
        {
            Text = System.IO.Path.GetFileName(status.File) is { Length: > 0 } fileName && fileName != status.File ? fileName : status.File,
            FontWeight = FontWeights.SemiBold,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        name.Children.Add(new TextBlock
        {
            Text = (problem ? "\u26A0 " : "\u2713 ") + Strings.FileStatusLine(status),
            FontSize = 12.5,
            Foreground = problem ? Palette.WarningText : Palette.SecondaryText,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        Grid.SetColumn(name, 1);
        row.Children.Add(name);

        var open = new Button
        {
            Style = StyleOf(Styles.FlatButton),
            Content = Strings.OpenFile,
            FontSize = 13,
            Padding = new Thickness(8, 4, 8, 4),
            Cursor = Cursors.Hand,
            IsEnabled = status.Found,
            Opacity = status.Found ? 1 : 0.4,
            VerticalAlignment = VerticalAlignment.Center,
        };
        open.SetResourceReference(ForegroundProperty, "Rh.Accent");
        open.Click += (_, _) => OpenInEditor(status.FullPath);
        Grid.SetColumn(open, 2);
        row.Children.Add(open);

        var remove = new Button
        {
            Style = StyleOf(Styles.FlatButton),
            Content = "\u2715",
            FontSize = 12,
            Padding = new Thickness(8, 4, 8, 4),
            Cursor = Cursors.Hand,
            ToolTip = Strings.RemoveFileTip,
            VerticalAlignment = VerticalAlignment.Center,
        };
        remove.Click += (_, _) => SaveOptions(doc.WithoutFile(index), original);
        Grid.SetColumn(remove, 3);
        row.Children.Add(remove);
        return row;
    }

    private Button Arrow(string geometry, string tip, bool enabled, Action click)
    {
        var button = new Button
        {
            Style = StyleOf(Styles.FlatButton),
            Content = new Path { Data = Geometry.Parse(geometry), StrokeThickness = 1.5, Width = 10, Height = 6, Stretch = Stretch.None, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round },
            Padding = new Thickness(5, 3, 5, 3),
            ToolTip = tip,
            IsEnabled = enabled,
            Opacity = enabled ? 1 : 0.3,
            Cursor = enabled ? Cursors.Hand : null,
        };
        ((Path)button.Content).SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Rh.Secondary");
        button.Click += (_, _) => click();
        return button;
    }

    private void AddFiles(OptionsDocument doc, byte[]? original)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = Strings.AddFileTitle,
            Filter = Strings.TextFilesFilter,
            InitialDirectory = ProgramDirectory,
            Multiselect = true,
            CheckFileExists = true,
        };
        if (dialog.ShowDialog(this) != true)
            return;
        foreach (var path in dialog.FileNames)
            doc = doc.WithFile(OptionsDocument.PathFor(ProgramDirectory, path));
        SaveOptions(doc, original);
    }

    /// <returns>Документ, исходные байты (null — файла нет) и текст ошибки, если файл есть, но не читается.</returns>
    private static (OptionsDocument Doc, byte[]? Original, string? Error) ReadOptions()
    {
        try
        {
            if (!File.Exists(OptionsPath))
                return (OptionsDocument.Parse(null), null, null);
            var bytes = File.ReadAllBytes(OptionsPath);
            return (OptionsDocument.Parse(TextFileDecoder.Decode(bytes)), bytes, null);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return (OptionsDocument.Parse(null), null, e.Message);
        }
    }

    /// <summary>
    /// Запись option.ini — только по действию пользователя. Комментарии и служебные строки сохраняются,
    /// кодировка — та же, если возможно. Новый текст пишется во временный файл и подменяет прежний
    /// одной операцией (прежний становится option.ini.bak): оборванная запись не портит список.
    /// </summary>
    private void SaveOptions(OptionsDocument doc, byte[]? original)
    {
        var temp = OptionsPath + ".tmp";
        try
        {
            File.WriteAllBytes(temp, OptionsDocument.Encode(doc.ToText(), original));
            if (File.Exists(OptionsPath))
                File.Replace(temp, OptionsPath, OptionsPath + ".bak", ignoreMetadataErrors: true);
            else
                File.Move(temp, OptionsPath);
            _optionsError = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            _optionsError = Strings.OptionsSaveError(e.Message);
            try
            {
                File.Delete(temp);
            }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException)
            {
            }
        }
        _main.ReloadEvents();
        RequestRebuild();
    }

    private static void OpenInEditor(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            // Нет программы для .txt — открываем Блокнотом.
            try
            {
                Process.Start("notepad.exe", "\"" + path + "\"");
            }
            catch (Win32Exception)
            {
            }
        }
    }

    // ---- Уведомления ----

    private Border NotificationsSection()
    {
        var time = new TextBox
        {
            Style = StyleOf(Styles.Input),
            Text = WindowSettings.FormatTime(_main.Settings.NotifyAt),
            Width = 72,
            FontSize = 13,
            TextAlignment = TextAlignment.Center,
            MaxLength = 5,
            IsEnabled = _main.NotificationsEnabled,
        };
        void Commit()
        {
            if (WindowSettings.ParseTime(time.Text.Trim()) is { } minutes)
                _main.SetNotifyAt(minutes);
            time.Text = WindowSettings.FormatTime(_main.Settings.NotifyAt);
        }
        time.LostKeyboardFocus += (_, _) => Commit();
        time.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter)
                return;
            Commit();
            time.SelectAll();
            e.Handled = true;
        };

        var enabled = Toggle(_main.NotificationsEnabled, value =>
        {
            _main.NotificationsEnabled = value;
            time.IsEnabled = value;
        });
        var body = new StackPanel();
        body.Children.Add(Row(Label(Strings.NotificationsToggle), enabled));
        var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        label.Children.Add(Label(Strings.NotifyTime));
        label.Children.Add(Secondary(Strings.NotifyTimeHint, new Thickness(0)));
        body.Children.Add(Row(label, time, divider: true));
        return Section(Strings.SectionNotifications, Palette.TodayBadgeBackground, Palette.TodayAccent,
            "M8,2 C5.6,2 4,3.9 4,6.3 V9.4 L2.6,11.6 H13.4 L12,9.4 V6.3 C12,3.9 10.4,2 8,2 Z M6.5,13.4 C6.8,14.2 7.3,14.6 8,14.6 C8.7,14.6 9.2,14.2 9.5,13.4", body);
    }

    // ---- Внешний вид ----

    private Border AppearanceSection()
    {
        var body = new StackPanel();

        _fontValue = new TextBlock { Text = _main.ListFontSize.ToString(), MinWidth = 34, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
        var smaller = StepButton("\u2212", () => _main.SetListFontSize(_main.ListFontSize - WindowSettings.FontSizeStep));
        var larger = StepButton("+", () => _main.SetListFontSize(_main.ListFontSize + WindowSettings.FontSizeStep));
        var stepper = new StackPanel { Orientation = Orientation.Horizontal, Children = { smaller, _fontValue, larger } };
        body.Children.Add(Row(Label(Strings.MenuFontSize), stepper));

        var themes = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var (theme, text) in new[] { ((string?)null, Strings.ThemeSystem), (WindowSettings.LightTheme, Strings.ThemeLight), (WindowSettings.DarkTheme, Strings.ThemeDark) })
        {
            var choice = new RadioButton
            {
                Style = StyleOf(Styles.Segment),
                Content = text,
                FontSize = 12.5,
                GroupName = "theme",
                IsChecked = _main.Settings.Theme == theme,
            };
            choice.Checked += (_, _) =>
            {
                if (_main.Settings.Theme != theme)
                    _main.SetTheme(theme);
            };
            themes.Children.Add(choice);
        }
        var track = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(2), Child = themes };
        track.SetResourceReference(Border.BackgroundProperty, "Rh.Window");
        body.Children.Add(Row(Label(Strings.Theme), track, divider: true));

        var seasonal = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        seasonal.Children.Add(Label(Strings.Seasonal));
        seasonal.Children.Add(Secondary(Strings.SeasonalHint, new Thickness(0)));
        body.Children.Add(Row(seasonal, Toggle(_main.Settings.Seasonal, _main.SetSeasonal), divider: true));

        var languages = new List<KeyValuePair<string?, string>> { new(null, Strings.LanguageSystem) };
        languages.AddRange(UiText.Languages.Select(l => new KeyValuePair<string?, string>(l.Key, l.Value)));
        var language = new ComboBox
        {
            FontSize = 13,
            MinWidth = 150,
            ItemsSource = languages.Select(l => l.Value).ToList(),
            SelectedIndex = Math.Max(0, languages.FindIndex(l => l.Key == _main.Settings.Language)),
        };
        language.SelectionChanged += (_, _) =>
        {
            if (language.SelectedIndex < 0)
                return;
            var code = languages[language.SelectedIndex].Key;
            // Окно перестраивается заново — не изнутри обработчика самого списка.
            Dispatcher.BeginInvoke(new Action(() => _main.SetLanguage(code)));
        };
        body.Children.Add(Row(Label(Strings.LanguageLabel), language, divider: true));

        var icon = new TextBlock { Text = "Aa", FontWeight = FontWeights.SemiBold, FontSize = 12.5, Foreground = Palette.Accent, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        return Section(Strings.SectionAppearance, Palette.BadgeBackground, icon, body);
    }

    private Button StepButton(string text, Action click)
    {
        var button = new Button { Style = StyleOf(Styles.OutlineButton), Content = text, FontSize = 14, Padding = new Thickness(10, 1, 10, 3), MinWidth = 32 };
        button.Click += (_, _) => click();
        return button;
    }

    // ---- Запуск ----

    private Border StartupSection()
    {
        CheckBox? toggle = null;
        toggle = Toggle(Autostart.IsEnabled, value =>
        {
            Autostart.TrySet(value);
            // Галочка — то, что действительно записано в реестре; повторно событие не вызовется, если значение то же.
            if (Autostart.IsEnabled != value)
                Dispatcher.BeginInvoke(new Action(() => toggle!.IsChecked = Autostart.IsEnabled));
        });
        var body = new StackPanel();
        body.Children.Add(Row(Label(Strings.MenuAutostart), toggle));
        return Section(Strings.SectionStartup, Palette.AnniversaryIconBackground, Palette.AnniversaryIcon,
            "M8,1.8 V7.6 M4.7,4 A5.3,5.3 0 1 0 11.3,4", body);
    }

    // ---- Общие элементы ----

    private Grid FooterContent()
    {
        var done = new Button
        {
            Style = StyleOf(Styles.AccentButton),
            Content = Strings.Done,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            MinWidth = 120,
            Height = 34,
            Padding = new Thickness(22, 0, 22, 0),
        };
        done.Click += (_, _) => Close();
        var grid = CardViews.Columns(new GridLength(1, GridUnitType.Star), GridLength.Auto);
        var note = Secondary(Strings.AppliedImmediately, new Thickness(0));
        note.VerticalAlignment = VerticalAlignment.Center;
        grid.Children.Add(note);
        Grid.SetColumn(done, 1);
        grid.Children.Add(done);
        return grid;
    }

    private Border Section(string title, Brush tile, Brush iconBrush, string iconGeometry, UIElement body)
    {
        var icon = new Path
        {
            Data = Geometry.Parse(iconGeometry),
            Stroke = iconBrush,
            StrokeThickness = 1.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            Width = 16,
            Height = 16,
            Stretch = Stretch.None,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        return Section(title, tile, icon, body);
    }

    private static Border Section(string title, Brush tile, UIElement icon, UIElement body)
    {
        var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 10) };
        header.Children.Add(new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(8), Background = tile, Child = icon, Margin = new Thickness(0, 0, 10, 0) });
        header.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var card = new Border
        {
            CornerRadius = new CornerRadius(12),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(16, 14, 16, 12),
            Margin = new Thickness(0, 0, 0, 12),
            Child = new StackPanel { Children = { header, body } },
        };
        card.SetResourceReference(Border.BackgroundProperty, "Rh.Card");
        card.SetResourceReference(Border.BorderBrushProperty, "Rh.Border");
        return card;
    }

    /// <summary>Строка «подпись слева — элемент справа»; divider — тонкая линия сверху.</summary>
    private static Border Row(UIElement label, UIElement control, bool divider = false)
    {
        var grid = CardViews.Columns(new GridLength(1, GridUnitType.Star), GridLength.Auto);
        grid.Children.Add(label);
        if (control is FrameworkElement element)
        {
            element.VerticalAlignment = VerticalAlignment.Center;
            element.Margin = new Thickness(12, 0, 0, 0);
        }
        Grid.SetColumn(control, 1);
        grid.Children.Add(control);
        var row = new Border
        {
            BorderThickness = new Thickness(0, divider ? 1 : 0, 0, 0),
            Padding = new Thickness(0, 7, 0, 7),
            MinHeight = 36,
            Child = grid,
        };
        row.SetResourceReference(Border.BorderBrushProperty, "Rh.Border");
        return row;
    }

    private TextBlock Warning(string text) => new()
    {
        Text = text,
        Foreground = Palette.WarningText,
        Background = Palette.WarningBackground,
        Padding = new Thickness(10, 6, 10, 6),
        Margin = new Thickness(0, 6, 0, 0),
        TextWrapping = TextWrapping.Wrap,
        FontSize = 12.5,
    };

    private static TextBlock Label(string text) =>
        new() { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };

    private static TextBlock Secondary(string text, Thickness margin)
    {
        var block = new TextBlock { Text = text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = margin };
        block.SetResourceReference(TextBlock.ForegroundProperty, "Rh.Secondary");
        return block;
    }

    private CheckBox Toggle(bool value, Action<bool> changed)
    {
        var toggle = new CheckBox { Style = StyleOf(Styles.Toggle), IsChecked = value };
        // Checked/Unchecked, а не Click: срабатывает и от мыши, и от клавиатуры, и от экранного диктора.
        toggle.Checked += (_, _) => changed(true);
        toggle.Unchecked += (_, _) => changed(false);
        return toggle;
    }

    private Style StyleOf(string key) => (Style)FindResource(key);
}
