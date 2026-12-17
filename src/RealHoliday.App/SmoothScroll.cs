using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace RealHoliday.App;

/// <summary>
/// Плавная прокрутка колесом: стандартный ScrollViewer перескакивает на три строки за щелчок,
/// здесь список доезжает до цели за несколько кадров.
/// </summary>
internal sealed class SmoothScroll
{
    // Сдвиг за один щелчок колеса (Delta = 120), в точках.
    private const double StepPerNotch = 64;
    // Доля оставшегося пути, которую список проходит за 1/60 секунды.
    private const double Speed = 0.22;

    private readonly ScrollViewer _viewer;
    private double _target;
    private bool _running;
    private TimeSpan _lastFrame;

    private SmoothScroll(ScrollViewer viewer)
    {
        _viewer = viewer;
        viewer.PreviewMouseWheel += OnWheel;
    }

    public static void Attach(ScrollViewer viewer) => _ = new SmoothScroll(viewer);

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        // Ctrl + колесо меняет шрифт: это обрабатывает окно.
        if (e.Handled || Keyboard.Modifiers != ModifierKeys.None || _viewer.ScrollableHeight <= 0)
            return;
        e.Handled = true;
        // Полосу прокрутки могли перетащить мышью: отсчёт — от текущего положения.
        if (!_running)
            _target = _viewer.VerticalOffset;
        _target = Math.Max(0, Math.Min(_viewer.ScrollableHeight, _target - e.Delta / 120.0 * StepPerNotch));
        if (_running)
            return;
        _running = true;
        _lastFrame = TimeSpan.Zero;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        // Скорость не зависит от частоты кадров монитора.
        var frames = _lastFrame == TimeSpan.Zero ? 1 : Math.Min(4, (now - _lastFrame).TotalMilliseconds / (1000.0 / 60));
        _lastFrame = now;
        if (frames <= 0)
            return;

        _target = Math.Min(_target, _viewer.ScrollableHeight);
        var offset = _viewer.VerticalOffset;
        var rest = _target - offset;
        if (Math.Abs(rest) < 0.5)
        {
            _viewer.ScrollToVerticalOffset(_target);
            CompositionTarget.Rendering -= OnFrame;
            _running = false;
            return;
        }
        _viewer.ScrollToVerticalOffset(offset + rest * (1 - Math.Pow(1 - Speed, frames)));
    }
}
