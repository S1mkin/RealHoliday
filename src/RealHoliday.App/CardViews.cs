using Avalonia;
using Avalonia.Controls;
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
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var text = selectable ? new SelectableTextBlock() : new TextBlock();
        text.Text = shown.Record.Text;
        text.FontSize = fontSize;
        text.Foreground = palette.Text;
        text.TextWrapping = TextWrapping.Wrap;
        text.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(text);
        if (shown.Age is { } age)
        {
            var badge = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 2),
                Margin = new Thickness(10, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Background = isToday ? palette.TodayBadgeBackground : palette.BadgeBackground,
                Child = new TextBlock
                {
                    Text = strings.Age(age),
                    FontSize = Math.Max(11, fontSize * 0.75),
                    FontWeight = FontWeight.SemiBold,
                    Foreground = isToday ? palette.TodayBadgeText : palette.BadgeText,
                },
            };
            Grid.SetColumn(badge, 1);
            row.Children.Add(badge);
        }
        return row;
    }

    public static Border Card(Palette palette, bool isToday, Control child) => new()
    {
        CornerRadius = new CornerRadius(12),
        Padding = new Thickness(16, 12),
        Background = palette.CardBackground,
        BorderBrush = isToday ? palette.TodayAccent : palette.CardBorder,
        BorderThickness = new Thickness(isToday ? 1.5 : 1),
        Child = child,
    };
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
    IBrush WarningText,
    IBrush ButtonBackground,
    IBrush ButtonHover,
    IBrush ButtonPressed,
    Color ButtonShadow)
{
    public static Palette Light { get; } = new(
        B("#F3F4F6"), B("#FFFFFF"), B("#E5E7EB"), B("#1F2937"), B("#6B7280"),
        B("#2563EB"), B("#E11D48"), B("#EFF6FF"), B("#1D4ED8"), B("#FFE4E6"), B("#BE123C"),
        B("#FEF3C7"), B("#92400E"),
        B("#2563EB"), B("#1D4ED8"), B("#1E40AF"), Color.Parse("#552563EB"));

    public static Palette Dark { get; } = new(
        B("#1E1F22"), B("#2B2D31"), B("#3A3C42"), B("#E5E7EB"), B("#9CA3AF"),
        B("#60A5FA"), B("#FB7185"), B("#1E3A5F"), B("#BFDBFE"), B("#4C1D2A"), B("#FECDD3"),
        B("#3B2F14"), B("#FCD34D"),
        B("#3B82F6"), B("#2563EB"), B("#1D4ED8"), Color.Parse("#66000000"));

    public static Palette For(ThemeVariant variant) => variant == ThemeVariant.Dark ? Dark : Light;

    private static IBrush B(string color) => new SolidColorBrush(Color.Parse(color));
}
