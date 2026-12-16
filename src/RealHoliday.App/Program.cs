using System.Windows;

namespace RealHoliday.App;

internal static class Program
{
    [STAThread]
    public static int Main()
    {
        // Второй экземпляр не запускается, а выводит на передний план первый (как в legacy).
        using var instance = SingleInstance.TryAcquire();
        if (instance is null)
        {
            SingleInstance.SignalFirstInstance();
            return 0;
        }

        // Окно спрятано в трей — программа продолжает работать; завершается только закрытием окна или «Выходом».
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Styles.Load(app);
        var window = new MainWindow();
        using var tray = new Tray(window);
        window.Closed += (_, _) => app.Shutdown();
        instance.ListenForActivation(() => window.Dispatcher.BeginInvoke(new Action(window.ShowFromTray)));
        window.Show();
        return app.Run();
    }
}
