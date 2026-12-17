using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Общие элементы оформления главного окна и уведомления.</summary>
internal static class CardViews
{
    /// <param name="selectable">Текст можно выделить и скопировать; в уведомлении щелчок по нему открывает окно.</param>
    public static Grid EventRow(Palette palette, UiText strings, ShownEvent shown, bool isToday, double fontSize, bool selectable = true)
    {
        var row = Columns(GridLength.Auto, new GridLength(1, GridUnitType.Star), GridLength.Auto);
        row.Children.Add(EventIcon(palette, shown.IsAnniversary, fontSize));

        FrameworkElement text = selectable
            ? new TextBox { Style = (Style)Application.Current.FindResource(Styles.SelectableText), Text = shown.Record.Text, Foreground = palette.Text }
            : new TextBlock { Text = shown.Record.Text, Foreground = palette.Text, TextWrapping = TextWrapping.Wrap };
        TextElement.SetFontSize(text, fontSize);
        text.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(text, 1);
        row.Children.Add(text);

        if (shown.Age is { } age)
        {
            var badge = AgeBadge(palette, strings.Age(age), shown.IsJubilee, isToday, fontSize);
            Grid.SetColumn(badge, 2);
            row.Children.Add(badge);
        }
        return row;
    }

    /// <summary>Круглая плашка с иконкой: годовщина или праздник.</summary>
    private static Border EventIcon(Palette palette, bool anniversary, double fontSize)
    {
        var size = Math.Round(fontSize * 1.6);
        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(size / 2),
            Margin = new Thickness(0, 0, Math.Round(fontSize * 0.6), 0),
            VerticalAlignment = VerticalAlignment.Center,
            Background = anniversary ? palette.AnniversaryIconBackground : palette.HolidayIconBackground,
            Child = Icon(anniversary ? EventIcons.Anniversary : EventIcons.Holiday,
                anniversary ? palette.AnniversaryIcon : palette.HolidayIcon, size * 0.58),
        };
    }

    private static FrameworkElement AgeBadge(Palette palette, string text, bool jubilee, bool isToday, double fontSize)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = Math.Max(11, fontSize * 0.75),
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var badge = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 2, 8, 2),
        };
        if (!jubilee)
        {
            label.Foreground = isToday ? palette.TodayBadgeText : palette.BadgeText;
            badge.Background = isToday ? palette.TodayBadgeBackground : palette.BadgeBackground;
            badge.Child = label;
            badge.Margin = new Thickness(10, 0, 0, 0);
            badge.VerticalAlignment = VerticalAlignment.Center;
            return badge;
        }

        label.Foreground = palette.JubileeText;
        badge.Background = palette.JubileeBackground;
        var star = Icon(EventIcons.Star, palette.JubileeText, label.FontSize * 0.85);
        star.Margin = new Thickness(0, 0, 4, 0);
        badge.Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { star, label } };
        // Тень — отдельным слоем под бейджем: эффект на самом бейдже размыл бы текст.
        return new Grid
        {
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new Border { CornerRadius = badge.CornerRadius, Background = palette.JubileeBackground, Effect = Shadow(palette.JubileeShadow, 4, 1) },
                badge,
            },
        };
    }

    /// <summary>Заголовок карточки дня: листок календаря, «Завтра» и день недели под ним.</summary>
    public static Grid DayHeader(Palette palette, UiText strings, DateOnly date, int offset, double fontSize)
    {
        var accent = palette.AccentFor(offset);
        var header = Columns(GridLength.Auto, new GridLength(1, GridUnitType.Star));
        header.Margin = new Thickness(0, 0, 0, 4);
        header.Background = Brushes.Transparent; // подсказка — над всей шапкой, а не только над текстом
        header.Children.Add(CalendarLeaf(palette, strings, date, accent, fontSize));
        var titles = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock
                {
                    Text = strings.RelativeDay(offset),
                    FontSize = fontSize * 1.1,
                    FontWeight = FontWeights.Bold,
                    Foreground = accent,
                },
                new TextBlock
                {
                    Text = strings.Weekday(date),
                    FontSize = fontSize * 0.72,
                    Foreground = palette.SecondaryText,
                },
            },
        };
        Grid.SetColumn(titles, 1);
        header.Children.Add(titles);
        header.ToolTip = strings.DateCaption(date);
        return header;
    }

    /// <summary>Листок отрывного календаря: цветная полоска с месяцем и число.</summary>
    private static Border CalendarLeaf(Palette palette, UiText strings, DateOnly date, Brush accent, double fontSize) => new()
    {
        Width = Math.Round(fontSize * 2.5),
        CornerRadius = new CornerRadius(8),
        BorderBrush = palette.CardBorder,
        BorderThickness = new Thickness(1),
        Background = palette.CardBackground,
        Margin = new Thickness(0, 0, Math.Round(fontSize * 0.7), 0),
        VerticalAlignment = VerticalAlignment.Center,
        Child = new StackPanel
        {
            Children =
            {
                // WPF не обрезает содержимое по скруглению рамки: у полоски свои скруглённые верхние углы.
                new Border
                {
                    Background = accent,
                    CornerRadius = new CornerRadius(7, 7, 0, 0),
                    Padding = new Thickness(0, 1, 0, 1),
                    Child = new TextBlock
                    {
                        Text = strings.MonthShort(date.Month),
                        FontSize = Math.Max(9, fontSize * 0.5),
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment = HorizontalAlignment.Center,
                    },
                },
                new TextBlock
                {
                    Text = date.Day.ToString(CultureInfo.InvariantCulture),
                    FontSize = fontSize * 1.1,
                    FontWeight = FontWeights.Bold,
                    Foreground = palette.Text,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 2),
                },
            },
        },
    };

    /// <param name="decorate">Конфетти в углу праздничной карточки; в уведомлении там кнопка закрытия.</param>
    public static Border Card(Palette palette, bool isToday, UIElement child, bool decorate = true)
    {
        var padding = new Thickness(16, 12, 16, 12);
        var body = child;
        if (isToday && decorate)
        {
            var confetti = Confetti();
            confetti.Margin = new Thickness(0, -padding.Top, -padding.Right, 0);
            body = new Grid { Children = { confetti, child } };
        }
        return new Border
        {
            CornerRadius = new CornerRadius(12),
            Padding = padding,
            Background = isToday ? palette.TodayCardBackground : palette.CardBackground,
            BorderBrush = isToday ? palette.TodayCardBorder : palette.CardBorder,
            BorderThickness = new Thickness(1),
            Child = body,
        };
    }

    /// <summary>Неподвижное конфетти в правом верхнем углу карточки «Сегодня».</summary>
    private static Canvas Confetti()
    {
        var canvas = new Canvas
        {
            Width = 150,
            Height = 56,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
            Opacity = 0.85,
        };
        void Piece(double x, double y, double w, double h, double angle, string color, bool round = false)
        {
            Shape shape = round
                ? new Ellipse { Width = w, Height = h }
                : new Rectangle
                {
                    Width = w,
                    Height = h,
                    RadiusX = 1.5,
                    RadiusY = 1.5,
                    RenderTransform = new RotateTransform(angle),
                    RenderTransformOrigin = new Point(0.5, 0.5),
                };
            shape.Fill = Palette.Solid(color);
            Canvas.SetLeft(shape, x);
            Canvas.SetTop(shape, y);
            canvas.Children.Add(shape);
        }
        Piece(56, 9, 6, 10, 25, "#F472B6");
        Piece(92, 5, 5, 9, -30, "#60A5FA");
        Piece(122, 22, 6, 10, 40, "#FBBF24");
        Piece(80, 34, 5, 9, -15, "#34D399");
        Piece(108, 40, 6, 6, 0, "#A78BFA", round: true);
        Piece(73, 20, 4.5, 4.5, 0, "#FB923C", round: true);
        Piece(138, 44, 5, 5, 0, "#F472B6", round: true);
        Piece(40, 30, 4, 4, 0, "#60A5FA", round: true);
        var star = Icon(EventIcons.Star, Palette.Solid("#FBBF24"), 12);
        Canvas.SetLeft(star, 128);
        Canvas.SetTop(star, 5);
        canvas.Children.Add(star);
        return canvas;
    }

    /// <summary>Векторная иконка 24×24 (см. <see cref="EventIcons"/>), отмасштабированная до <paramref name="size"/>.</summary>
    public static Viewbox Icon(IReadOnlyList<IconLayer> layers, Brush brush, double size)
    {
        var canvas = new Canvas { Width = 24, Height = 24 };
        foreach (var layer in layers)
        {
            var path = new Path { Data = Geometry.Parse(layer.Data) };
            if (layer.Filled)
                path.Fill = brush;
            else
            {
                path.Stroke = brush;
                path.StrokeThickness = 1.9;
                path.StrokeStartLineCap = PenLineCap.Round;
                path.StrokeEndLineCap = PenLineCap.Round;
                path.StrokeLineJoin = PenLineJoin.Round;
            }
            canvas.Children.Add(path);
        }
        return new Viewbox
        {
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = canvas,
        };
    }

    /// <summary>Мягкая тень; цвет с прозрачностью из палитры.</summary>
    public static DropShadowEffect Shadow(Color color, double blur, double depth) => new()
    {
        Color = Color.FromRgb(color.R, color.G, color.B),
        Opacity = color.A / 255.0,
        BlurRadius = blur,
        ShadowDepth = depth,
        Direction = 270,
    };

    public static Grid Columns(params GridLength[] widths)
    {
        var grid = new Grid();
        foreach (var width in widths)
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = width });
        return grid;
    }

    /// <summary>Вертикальный список с одинаковыми промежутками между элементами (в WPF у StackPanel нет Spacing).</summary>
    public static StackPanel Stack(double spacing, params UIElement[] children)
    {
        var panel = new StackPanel();
        foreach (var child in children)
            Add(panel, spacing, child);
        return panel;
    }

    public static void Add(StackPanel panel, double spacing, UIElement child)
    {
        if (panel.Children.Count > 0 && child is FrameworkElement element)
        {
            var m = element.Margin;
            element.Margin = new Thickness(m.Left, m.Top + spacing, m.Right, m.Bottom);
        }
        panel.Children.Add(child);
    }
}

/// <summary>Слой иконки: путь в координатах 24×24, обводка или заливка.</summary>
internal sealed record IconLayer(string Data, bool Filled = false);

/// <summary>Иконки событий. Нарисованы векторно, чтобы одинаково выглядеть на любом размере шрифта и в обеих темах.</summary>
internal static class EventIcons
{
    /// <summary>Годовщина (день рождения): подарок.</summary>
    public static IReadOnlyList<IconLayer> Anniversary { get; } =
    [
        new("M4.5 8 H19.5 A1 1 0 0 1 20.5 9 V11 A1 1 0 0 1 19.5 12 H4.5 A1 1 0 0 1 3.5 11 V9 A1 1 0 0 1 4.5 8 Z"),
        new("M5 12 V19.5 A1.5 1.5 0 0 0 6.5 21 H17.5 A1.5 1.5 0 0 0 19 19.5 V12"),
        new("M12 8 V21"),
        new("M12 8 C10.5 5 7 4 7 6.2 C7 7.5 9 8 12 8 Z"),
        new("M12 8 C13.5 5 17 4 17 6.2 C17 7.5 15 8 12 8 Z"),
    ];

    /// <summary>Праздник: звезда.</summary>
    public static IReadOnlyList<IconLayer> Holiday { get; } =
    [
        new("M12 3.5 L14.6 8.8 L20.4 9.6 L16.2 13.7 L17.2 19.5 L12 16.8 L6.8 19.5 L7.8 13.7 L3.6 9.6 L9.4 8.8 Z"),
    ];

    /// <summary>Звёздочка для юбилея и конфетти.</summary>
    public static IReadOnlyList<IconLayer> Star { get; } =
    [
        new("M12 2.5 L14.9 8.5 L21.5 9.3 L16.6 13.9 L17.9 20.5 L12 17.3 L6.1 20.5 L7.4 13.9 L2.5 9.3 L9.1 8.5 Z", Filled: true),
    ];
}

/// <summary>Цвета светлой и тёмной темы.</summary>
internal sealed class Palette
{
    public required Brush WindowBackground { get; init; }
    public required Brush CardBackground { get; init; }
    public required Brush CardBorder { get; init; }
    public required Brush Text { get; init; }
    public required Brush SecondaryText { get; init; }

    /// <summary>Акцент дальних дней, ссылки и выделения.</summary>
    public required Brush Accent { get; init; }
    public required Brush TodayAccent { get; init; }
    public required Brush TomorrowAccent { get; init; }

    public required Brush TodayCardBackground { get; init; }
    public required Brush TodayCardBorder { get; init; }

    public required Brush AnniversaryIconBackground { get; init; }
    public required Brush AnniversaryIcon { get; init; }
    public required Brush HolidayIconBackground { get; init; }
    public required Brush HolidayIcon { get; init; }

    public required Brush BadgeBackground { get; init; }
    public required Brush BadgeText { get; init; }
    public required Brush TodayBadgeBackground { get; init; }
    public required Brush TodayBadgeText { get; init; }
    public required Brush JubileeBackground { get; init; }
    public required Brush JubileeText { get; init; }
    public required Color JubileeShadow { get; init; }

    public required Brush WarningBackground { get; init; }
    public required Brush WarningText { get; init; }
    public required Brush ButtonBackground { get; init; }
    public required Brush ButtonHover { get; init; }
    public required Brush ButtonPressed { get; init; }
    public required Color ButtonShadow { get; init; }
    public required Brush ScrollThumb { get; init; }
    public required Brush ScrollThumbHover { get; init; }

    /// <summary>Цвет заголовка и листка календаря: сегодня, завтра, дальше.</summary>
    public Brush AccentFor(int offset) => offset switch
    {
        0 => TodayAccent,
        1 => TomorrowAccent,
        _ => Accent,
    };

    /// <summary>Цвета для шаблонов стандартных элементов (<see cref="Styles"/>).</summary>
    public void ApplyTo(ResourceDictionary resources)
    {
        resources["Rh.Text"] = Text;
        resources["Rh.Secondary"] = SecondaryText;
        resources["Rh.Window"] = WindowBackground;
        resources["Rh.Card"] = CardBackground;
        resources["Rh.Border"] = CardBorder;
        resources["Rh.Accent"] = Accent;
        resources["Rh.Hover"] = BadgeBackground;
        resources["Rh.Button"] = ButtonBackground;
        resources["Rh.ButtonHover"] = ButtonHover;
        resources["Rh.ButtonPressed"] = ButtonPressed;
        resources["Rh.ScrollThumb"] = ScrollThumb;
        resources["Rh.ScrollThumbHover"] = ScrollThumbHover;
    }

    public static Palette Light { get; } = new()
    {
        WindowBackground = Solid("#F3F4F6"),
        CardBackground = Solid("#FFFFFF"),
        CardBorder = Solid("#E5E7EB"),
        Text = Solid("#1F2937"),
        SecondaryText = Solid("#6B7280"),
        Accent = Solid("#2563EB"),
        TodayAccent = Solid("#E11D48"),
        TomorrowAccent = Solid("#EA580C"),
        TodayCardBackground = Gradient("#FFF1F2", "#FFF7ED", "#F5F3FF"),
        TodayCardBorder = Solid("#FBC4D0"),
        AnniversaryIconBackground = Solid("#FCE7F3"),
        AnniversaryIcon = Solid("#DB2777"),
        HolidayIconBackground = Solid("#EDE9FE"),
        HolidayIcon = Solid("#7C3AED"),
        BadgeBackground = Solid("#EFF6FF"),
        BadgeText = Solid("#1D4ED8"),
        TodayBadgeBackground = Solid("#FFE4E6"),
        TodayBadgeText = Solid("#BE123C"),
        JubileeBackground = Gradient("#FDE68A", "#FBBF24"),
        JubileeText = Solid("#78350F"),
        JubileeShadow = ColorOf("#59D97706"),
        WarningBackground = Solid("#FEF3C7"),
        WarningText = Solid("#92400E"),
        ButtonBackground = Solid("#2563EB"),
        ButtonHover = Solid("#1D4ED8"),
        ButtonPressed = Solid("#1E40AF"),
        ButtonShadow = ColorOf("#552563EB"),
        ScrollThumb = Solid("#C9CDD4"),
        ScrollThumbHover = Solid("#9CA3AF"),
    };

    public static Palette Dark { get; } = new()
    {
        WindowBackground = Solid("#1E1F22"),
        CardBackground = Solid("#2B2D31"),
        CardBorder = Solid("#3A3C42"),
        Text = Solid("#E5E7EB"),
        SecondaryText = Solid("#9CA3AF"),
        Accent = Solid("#60A5FA"),
        TodayAccent = Solid("#FB7185"),
        TomorrowAccent = Solid("#FB923C"),
        TodayCardBackground = Gradient("#3B1D2A", "#3A2A1E", "#2A2542"),
        TodayCardBorder = Solid("#6B2440"),
        AnniversaryIconBackground = Solid("#4A1D35"),
        AnniversaryIcon = Solid("#F9A8D4"),
        HolidayIconBackground = Solid("#33275A"),
        HolidayIcon = Solid("#C4B5FD"),
        BadgeBackground = Solid("#1E3A5F"),
        BadgeText = Solid("#BFDBFE"),
        TodayBadgeBackground = Solid("#4C1D2A"),
        TodayBadgeText = Solid("#FECDD3"),
        JubileeBackground = Gradient("#B45309", "#D97706"),
        JubileeText = Solid("#FEF3C7"),
        JubileeShadow = ColorOf("#66000000"),
        WarningBackground = Solid("#3B2F14"),
        WarningText = Solid("#FCD34D"),
        ButtonBackground = Solid("#3B82F6"),
        ButtonHover = Solid("#2563EB"),
        ButtonPressed = Solid("#1D4ED8"),
        ButtonShadow = ColorOf("#66000000"),
        ScrollThumb = Solid("#4B4F57"),
        ScrollThumbHover = Solid("#6B7280"),
    };

    public static Palette For(bool dark) => dark ? Dark : Light;

    public static Color ColorOf(string color) => (Color)ColorConverter.ConvertFromString(color);

    public static Brush Solid(string color)
    {
        var brush = new SolidColorBrush(ColorOf(color));
        brush.Freeze();
        return brush;
    }

    /// <summary>Диагональный градиент из левого верхнего угла в правый нижний.</summary>
    private static Brush Gradient(params string[] colors)
    {
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        for (var i = 0; i < colors.Length; i++)
            brush.GradientStops.Add(new GradientStop(ColorOf(colors[i]), (double)i / (colors.Length - 1)));
        brush.Freeze();
        return brush;
    }
}
