using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

namespace RealHoliday.App;

/// <summary>
/// Гирлянда вдоль верхнего края окна (docs/SPEC.md, 4.8). Лампочки переключаются по таймеру раз в секунду,
/// а не непрерывной анимацией: программа висит на экране весь день и не должна занимать процессор.
/// </summary>
internal sealed class Garland : FrameworkElement
{
    private const double SwagWidth = 116;
    private const double Sag = 9;
    private const int BulbsPerSwag = 4;

    private static readonly Color[] Colors =
        [Palette.ColorOf("#EF4444"), Palette.ColorOf("#F59E0B"), Palette.ColorOf("#22C55E"), Palette.ColorOf("#3B82F6"), Palette.ColorOf("#A855F7")];

    private static readonly Brush[] Lit = Colors.Select(c => Frozen(c, 255)).ToArray();
    private static readonly Brush[] Dim = Colors.Select(c => Frozen(c, 110)).ToArray();
    private static readonly Brush[] Glow = Colors.Select(c => Frozen(c, 50)).ToArray();

    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private int _phase;
    private Brush _wire = Brushes.Gray;

    public Garland()
    {
        Height = 26;
        IsHitTestVisible = false;
        _timer.Tick += (_, _) =>
        {
            _phase++;
            InvalidateVisual();
        };
        // Окно в трее или оформление выключено — таймер не нужен.
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && SystemParameters.ClientAreaAnimation)
                _timer.Start();
            else
                _timer.Stop();
        };
    }

    public Brush Wire
    {
        get => _wire;
        set
        {
            _wire = value;
            InvalidateVisual();
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        var width = ActualWidth;
        if (width <= 0)
            return;
        // Целое число провисов: гирлянда закреплена в обоих углах окна.
        var swags = Math.Max(1, (int)Math.Round(width / SwagWidth));
        var step = width / swags;
        var pen = new Pen(_wire, 1.4);
        var bulb = 0;
        for (var i = 0; i < swags; i++)
        {
            var x = i * step;
            var wire = new StreamGeometry();
            using (var g = wire.Open())
            {
                g.BeginFigure(new Point(x, 1), isFilled: false, isClosed: false);
                // Управляющая точка вдвое ниже нижней точки кривой.
                g.QuadraticBezierTo(new Point(x + step / 2, 1 + 2 * Sag), new Point(x + step, 1), isStroked: true, isSmoothJoin: true);
            }
            dc.DrawGeometry(null, pen, wire);
            for (var k = 0; k < BulbsPerSwag; k++, bulb++)
            {
                var t = (k + 0.5) / BulbsPerSwag;
                DrawBulb(dc, x + t * step, 1 + 4 * Sag * t * (1 - t), bulb);
            }
        }
    }

    private void DrawBulb(DrawingContext dc, double x, double y, int index)
    {
        var color = index % Colors.Length;
        // Каждая третья лампочка гаснет, и погасшие «бегут» вдоль провода.
        var lit = (index + _phase) % 3 != 0;
        var center = new Point(x, y + 7);
        if (lit)
            dc.DrawEllipse(Glow[color], null, center, 7.5, 7.5);
        dc.DrawRectangle(_wire, null, new Rect(x - 1.7, y, 3.4, 3.4));
        dc.DrawEllipse(lit ? Lit[color] : Dim[color], null, center, 3.4, 4.6);
    }

    private static Brush Frozen(Color color, byte alpha)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }
}

/// <summary>Короткий снегопад при открытии окна: снежинки один раз пролетают сверху вниз и исчезают.</summary>
internal sealed class Snowfall : Canvas
{
    private const int Flakes = 12;
    private static readonly Geometry Shape = CreateShape();
    private readonly Random _random = new();
    private int _run;

    public Snowfall()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
    }

    public void Start(Brush brush)
    {
        Stop();
        if (!SystemParameters.ClientAreaAnimation || ActualWidth <= 0 || ActualHeight <= 0)
            return;
        var run = _run;
        var left = Flakes;
        for (var i = 0; i < Flakes; i++)
        {
            var size = 8 + _random.NextDouble() * 9;
            var shift = new TranslateTransform(0, -size - 4);
            var spin = new RotateTransform(0, size / 2, size / 2);
            var flake = new Path
            {
                Data = Shape,
                Stroke = brush,
                StrokeThickness = 1.1,
                Stretch = Stretch.Uniform,
                Width = size,
                Height = size,
                Opacity = 0.45 + _random.NextDouble() * 0.4,
                RenderTransform = new TransformGroup { Children = { spin, shift } },
                // Готовая картинка вместо перерисовки контуров в каждом кадре.
                CacheMode = new BitmapCache(2),
            };
            // Снежинки распределены по ширине равномерно, а не кучками.
            SetLeft(flake, (i + _random.NextDouble()) / Flakes * ActualWidth - size / 2);
            Children.Add(flake);

            var delay = TimeSpan.FromSeconds(_random.NextDouble() * 3);
            var time = TimeSpan.FromSeconds(9 + _random.NextDouble() * 4);
            var fall = new DoubleAnimation(-size - 4, ActualHeight + size, time) { BeginTime = delay };
            fall.Completed += (_, _) =>
            {
                // Последняя снежинка долетела: анимации больше не нужны.
                if (run == _run && --left == 0)
                    Stop();
            };
            var sway = new DoubleAnimation(-10, 10, TimeSpan.FromSeconds(2.6 + _random.NextDouble() * 1.4))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            };
            var turn = new DoubleAnimation(0, _random.Next(2) == 0 ? 180 : -180, time) { BeginTime = delay };
            // 24 кадра в секунду хватает, а нагрузка заметно меньше.
            foreach (var animation in new[] { fall, sway, turn })
                Timeline.SetDesiredFrameRate(animation, 24);
            shift.BeginAnimation(TranslateTransform.YProperty, fall);
            shift.BeginAnimation(TranslateTransform.XProperty, sway);
            spin.BeginAnimation(RotateTransform.AngleProperty, turn);
        }
    }

    public void Stop()
    {
        _run++;
        // Бесконечное покачивание само не закончится: снимаем анимации вместе со снежинками.
        foreach (var flake in Children.OfType<Path>())
        {
            foreach (var transform in ((TransformGroup)flake.RenderTransform).Children)
            {
                transform.BeginAnimation(TranslateTransform.XProperty, null);
                transform.BeginAnimation(TranslateTransform.YProperty, null);
                transform.BeginAnimation(RotateTransform.AngleProperty, null);
            }
        }
        Children.Clear();
    }

    /// <summary>Снежинка 20×20: шесть лучей с веточками.</summary>
    private static Geometry CreateShape()
    {
        var group = new GeometryGroup();
        for (var i = 0; i < 6; i++)
        {
            var ray = Geometry.Parse("M10,10 V0.5 M7.4,2 L10,4.6 L12.6,2").Clone();
            ray.Transform = new RotateTransform(i * 60, 10, 10);
            group.Children.Add(ray);
        }
        group.Freeze();
        return group;
    }
}
