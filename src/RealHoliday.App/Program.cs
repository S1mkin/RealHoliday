using Avalonia;

namespace RealHoliday.App;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Второй экземпляр не запускается, а выводит на передний план первый (как в legacy).
        using var instance = SingleInstance.TryAcquire();
        if (instance is null)
        {
            SingleInstance.SignalFirstInstance();
            return 0;
        }
        App.Instance = instance;
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>().UsePlatformDetect();
}
