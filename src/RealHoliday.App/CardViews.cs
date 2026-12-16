using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using RealHoliday.Core;

namespace RealHoliday.App;

/// <summary>Общие элементы оформления главного окна и уведомления.</summary>
internal static class CardViews
{
    /// <param name="selectable">Текст можно выделить и скопировать; в уведомлении щелчок по нему открывает окно.</param>
    public static Grid EventRow(Palette palette, UiText strings, ShownEvent shown, bool isToday, double fontSize, bool selectable = true)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        row.Children.Add(EventIcon(palette, shown.IsAnniversary, fontSize));

        var text = selectable ? new SelectableTextBlock() : new TextBlock();
        text.Text = shown.Record.Text;
        text.FontSize = fontSize;
        text.Foreground = palette.Text;
        text.TextWrapping = TextWrapping.Wrap;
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

    private static Border AgeBadge(Palette palette, string text, bool jubilee, bool isToday, double fontSize)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = Math.Max(11, fontSize * 0.75),
            FontWeight = FontWeight.SemiBold,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var badge = new Border
        {
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(8, 2),
            Margin = new Thickness(10, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (jubilee)
        {
            label.Foreground = palette.JubileeText;
            badge.Background = palette.JubileeBackground;
            badge.BoxShadow = new BoxShadows(new BoxShadow { OffsetY = 1, Blur = 4, Color = palette.JubileeShadow });
            var star = Icon(EventIcons.Star, palette.JubileeText, label.FontSize * 0.85);
            star.Margin = new Thickness(0, 0, 4, 0);
            badge.Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { star, label } };
        }
        else
        {
            label.Foreground = isToday ? palette.TodayBadgeText : palette.BadgeText;
            badge.Background = isToday ? palette.TodayBadgeBackground : palette.BadgeBackground;
            badge.Child = label;
        }
        return badge;
    }

    /// <summary>Заголовок карточки дня: листок календаря, «Завтра» и день недели под ним.</summary>
    public static Grid DayHeader(Palette palette, UiText strings, DateOnly date, int offset, double fontSize)
    {
        var accent = palette.AccentFor(offset);
        var header = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Margin = new Thickness(0, 0, 0, 4) };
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
                    FontWeight = FontWeight.Bold,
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
        ToolTip.SetTip(header, strings.DateCaption(date));
        return header;
    }

    /// <summary>Листок отрывного календаря: цветная полоска с месяцем и число.</summary>
    private static Border CalendarLeaf(Palette palette, UiText strings, DateOnly date, IBrush accent, double fontSize)
    {
        var width = Math.Round(fontSize * 2.5);
        return new Border
        {
            Width = width,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            BorderBrush = palette.CardBorder,
            BorderThickness = new Thickness(1),
            Background = palette.CardBackground,
            Margin = new Thickness(0, 0, Math.Round(fontSize * 0.7), 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel
            {
                Children =
                {
                    new Border
                    {
                        Background = accent,
                        Padding = new Thickness(0, 1),
                        Child = new TextBlock
                        {
                            Text = strings.MonthShort(date.Month),
                            FontSize = Math.Max(9, fontSize * 0.5),
                            FontWeight = FontWeight.Bold,
                            Foreground = Brushes.White,
                            HorizontalAlignment = HorizontalAlignment.Center,
                        },
                    },
                    new TextBlock
                    {
                        Text = date.Day.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        FontSize = fontSize * 1.1,
                        FontWeight = FontWeight.Bold,
                        Foreground = palette.Text,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 2),
                    },
                },
            },
        };
    }

    /// <param name="decorate">Конфетти в углу праздничной карточки; в уведомлении там кнопка закрытия.</param>
    public static Border Card(Palette palette, bool isToday, Control child, bool decorate = true)
    {
        var padding = new Thickness(16, 12);
        Control body = child;
        if (isToday && decorate)
        {
            var confetti = Confetti();
            confetti.Margin = new Thickness(0, -padding.Top, -padding.Right, 0);
            body = new Panel { Children = { confetti, child } };
        }
        return new Border
        {
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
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
                : new Rectangle { Width = w, Height = h, RadiusX = 1.5, RadiusY = 1.5, RenderTransform = new RotateTransform(angle) };
            shape.Fill = new SolidColorBrush(Color.Parse(color));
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
        var star = Icon(EventIcons.Star, new SolidColorBrush(Color.Parse("#FBBF24")), 12);
        Canvas.SetLeft(star, 130);
        Canvas.SetTop(star, 4);
        canvas.Children.Add(star);
        return canvas;
    }

    /// <summary>Векторная иконка 24×24 (см. <see cref="EventIcons"/>), отмасштабированная до <paramref name="size"/>.</summary>
    public static Viewbox Icon(IReadOnlyList<IconLayer> layers, IBrush brush, double size)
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
                path.StrokeLineCap = PenLineCap.Round;
                path.StrokeJoin = PenLineJoin.Round;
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
    public required IBrush WindowBackground { get; init; }
    public required IBrush CardBackground { get; init; }
    public required IBrush CardBorder { get; init; }
    public required IBrush Text { get; init; }
    public required IBrush SecondaryText { get; init; }

    /// <summary>Акцент дальних дней, ссылки и выделения.</summary>
    public required IBrush Accent { get; init; }
    public required IBrush TodayAccent { get; init; }
    public required IBrush TomorrowAccent { get; init; }

    public required IBrush TodayCardBackground { get; init; }
    public required IBrush TodayCardBorder { get; init; }

    public required IBrush AnniversaryIconBackground { get; init; }
    public required IBrush AnniversaryIcon { get; init; }
    public required IBrush HolidayIconBackground { get; init; }
    public required IBrush HolidayIcon { get; init; }

    public required IBrush BadgeBackground { get; init; }
    public required IBrush BadgeText { get; init; }
    public required IBrush TodayBadgeBackground { get; init; }
    public required IBrush TodayBadgeText { get; init; }
    public required IBrush JubileeBackground { get; init; }
    public required IBrush JubileeText { get; init; }
    public required Color JubileeShadow { get; init; }

    public required IBrush WarningBackground { get; init; }
    public required IBrush WarningText { get; init; }
    public required IBrush ButtonBackground { get; init; }
    public required IBrush ButtonHover { get; init; }
    public required IBrush ButtonPressed { get; init; }
    public required Color ButtonShadow { get; init; }

    /// <summary>Цвет заголовка и листка календаря: сегодня, завтра, дальше.</summary>
    public IBrush AccentFor(int offset) => offset switch
    {
        0 => TodayAccent,
        1 => TomorrowAccent,
        _ => Accent,
    };

    public static Palette Light { get; } = new()
    {
        WindowBackground = B("#F3F4F6"),
        CardBackground = B("#FFFFFF"),
        CardBorder = B("#E5E7EB"),
        Text = B("#1F2937"),
        SecondaryText = B("#6B7280"),
        Accent = B("#2563EB"),
        TodayAccent = B("#E11D48"),
        TomorrowAccent = B("#EA580C"),
        TodayCardBackground = Gradient("#FFF1F2", "#FFF7ED", "#F5F3FF"),
        TodayCardBorder = B("#FBC4D0"),
        AnniversaryIconBackground = B("#FCE7F3"),
        AnniversaryIcon = B("#DB2777"),
        HolidayIconBackground = B("#EDE9FE"),
        HolidayIcon = B("#7C3AED"),
        BadgeBackground = B("#EFF6FF"),
        BadgeText = B("#1D4ED8"),
        TodayBadgeBackground = B("#FFE4E6"),
        TodayBadgeText = B("#BE123C"),
        JubileeBackground = Gradient("#FDE68A", "#FBBF24"),
        JubileeText = B("#78350F"),
        JubileeShadow = Color.Parse("#59D97706"),
        WarningBackground = B("#FEF3C7"),
        WarningText = B("#92400E"),
        ButtonBackground = B("#2563EB"),
        ButtonHover = B("#1D4ED8"),
        ButtonPressed = B("#1E40AF"),
        ButtonShadow = Color.Parse("#552563EB"),
    };

    public static Palette Dark { get; } = new()
    {
        WindowBackground = B("#1E1F22"),
        CardBackground = B("#2B2D31"),
        CardBorder = B("#3A3C42"),
        Text = B("#E5E7EB"),
        SecondaryText = B("#9CA3AF"),
        Accent = B("#60A5FA"),
        TodayAccent = B("#FB7185"),
        TomorrowAccent = B("#FB923C"),
        TodayCardBackground = Gradient("#3B1D2A", "#3A2A1E", "#2A2542"),
        TodayCardBorder = B("#6B2440"),
        AnniversaryIconBackground = B("#4A1D35"),
        AnniversaryIcon = B("#F9A8D4"),
        HolidayIconBackground = B("#33275A"),
        HolidayIcon = B("#C4B5FD"),
        BadgeBackground = B("#1E3A5F"),
        BadgeText = B("#BFDBFE"),
        TodayBadgeBackground = B("#4C1D2A"),
        TodayBadgeText = B("#FECDD3"),
        JubileeBackground = Gradient("#B45309", "#D97706"),
        JubileeText = B("#FEF3C7"),
        JubileeShadow = Color.Parse("#66000000"),
        WarningBackground = B("#3B2F14"),
        WarningText = B("#FCD34D"),
        ButtonBackground = B("#3B82F6"),
        ButtonHover = B("#2563EB"),
        ButtonPressed = B("#1D4ED8"),
        ButtonShadow = Color.Parse("#66000000"),
    };

    public static Palette For(ThemeVariant variant) => variant == ThemeVariant.Dark ? Dark : Light;

    private static IBrush B(string color) => new SolidColorBrush(Color.Parse(color));

    /// <summary>Диагональный градиент из левого верхнего угла в правый нижний.</summary>
    private static IBrush Gradient(params string[] colors)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        };
        for (var i = 0; i < colors.Length; i++)
            brush.GradientStops.Add(new GradientStop(Color.Parse(colors[i]), (double)i / (colors.Length - 1)));
        return brush;
    }
}
