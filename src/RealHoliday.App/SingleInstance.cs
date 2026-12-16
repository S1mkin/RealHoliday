namespace RealHoliday.App;

/// <summary>
/// Один экземпляр программы на пользователя. Повторный запуск просит первый экземпляр показать окно.
/// Сигнал активации — именованное событие Windows; на других ОС второй экземпляр просто завершается.
/// </summary>
internal sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\RealHoliday.SingleInstance";
    private const string ActivateEventName = @"Local\RealHoliday.Activate";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle? _activate;

    private SingleInstance(Mutex mutex, EventWaitHandle? activate)
    {
        _mutex = mutex;
        _activate = activate;
    }

    public static SingleInstance? TryAcquire()
    {
        var mutex = new Mutex(initiallyOwned: true, MutexName, out var created);
        if (!created)
        {
            mutex.Dispose();
            return null;
        }
        var activate = OperatingSystem.IsWindows()
            ? new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName)
            : null;
        return new SingleInstance(mutex, activate);
    }

    public static void SignalFirstInstance()
    {
        if (!OperatingSystem.IsWindows())
            return;
        if (EventWaitHandle.TryOpenExisting(ActivateEventName, out var handle))
        {
            using (handle)
                handle.Set();
        }
    }

    /// <summary>Вызывает <paramref name="onActivate"/> в фоновом потоке при каждом повторном запуске.</summary>
    public void ListenForActivation(Action onActivate)
    {
        if (_activate is null)
            return;
        var thread = new Thread(() =>
        {
            try
            {
                while (_activate.WaitOne())
                    onActivate();
            }
            catch (ObjectDisposedException)
            {
            }
        })
        { IsBackground = true, Name = "RealHoliday activation listener" };
        thread.Start();
    }

    public void Dispose()
    {
        _activate?.Dispose();
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
