using RealHoliday.Core;
using Forms = System.Windows.Forms;

namespace RealHoliday.App;

/// <summary>
/// Значок в трее: щелчок показывает окно, меню — размер шрифта, уведомления, автозапуск, выход.
/// Меню — системное меню Windows (WinForms ContextMenu), как у Проводника и других программ.
/// </summary>
internal sealed class Tray : IDisposable
{
    private readonly Forms.NotifyIcon _icon;
    private readonly System.Drawing.Icon _image;
    private readonly System.Drawing.Icon _imageToday;
    private readonly MainWindow _window;

    public Tray(MainWindow window)
    {
        _window = window;
        var fontItems = new List<(Forms.MenuItem Item, int Size)>();
        var fontMenu = new Forms.MenuItem();
        for (var i = 0; i < WindowSettings.FontPresets.Count; i++)
        {
            var size = WindowSettings.FontPresets[i];
            var item = new Forms.MenuItem { RadioCheck = true };
            item.Click += (_, _) => window.SetListFontSize(size);
            fontMenu.MenuItems.Add(item);
            fontItems.Add((item, size));
        }

        var notifications = new Forms.MenuItem();
        notifications.Click += (_, _) => window.NotificationsEnabled = !window.NotificationsEnabled;
        var preview = new Forms.MenuItem();
        preview.Click += (_, _) => window.ShowNotificationNow();
        var exit = new Forms.MenuItem();
        exit.Click += (_, _) => window.Close();
        var settings = new Forms.MenuItem();
        settings.Click += (_, _) => window.OpenSettings();

        var menu = new Forms.ContextMenu();
        menu.MenuItems.AddRange([settings, new Forms.MenuItem("-"), fontMenu, notifications, preview]);
        Forms.MenuItem? autostart = null;
        if (Autostart.ExePath is not null)
        {
            autostart = new Forms.MenuItem();
            // Галочка показывает то, что действительно записано в реестре.
            autostart.Click += (_, _) => Autostart.TrySet(!Autostart.IsEnabled);
            menu.MenuItems.Add(autostart);
        }
        menu.MenuItems.Add("-");
        menu.MenuItems.Add(exit);

        // Галочки обновляются при каждом открытии меню: шрифт мог смениться колесом,
        // запись автозапуска — снаружи.
        menu.Popup += (_, _) =>
        {
            // Тексты — тоже здесь: язык мог смениться в окне настроек.
            var strings = window.Strings;
            settings.Text = strings.MenuSettings;
            fontMenu.Text = strings.MenuFontSize;
            for (var i = 0; i < fontItems.Count; i++)
                fontItems[i].Item.Text = strings.FontPresetName(i);
            notifications.Text = strings.MenuNotifications;
            preview.Text = strings.MenuShowNotification;
            exit.Text = strings.MenuExit;
            if (autostart is not null)
                autostart.Text = strings.MenuAutostart;
            notifications.Checked = window.NotificationsEnabled;
            if (autostart is not null)
                autostart.Checked = Autostart.IsEnabled;
            // Если размер промежуточный, не отмечен ни один пункт.
            foreach (var (item, size) in fontItems)
                item.Checked = window.ListFontSize == size;
        };

        _image = Native.LoadSmallAppIcon();
        try
        {
            _imageToday = Native.WithDot(_image);
        }
        catch (Exception e) when (e is System.Runtime.InteropServices.ExternalException or ArgumentException)
        {
            // GDI+ не смог нарисовать точку: значок остаётся обычным, программа работает.
            _imageToday = _image;
        }
        _icon = new Forms.NotifyIcon
        {
            Icon = _image,
            Text = "RealHoliday",
            ContextMenu = menu,
            Visible = true,
        };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                window.ShowFromTray();
        };
        Update();
        window.EventsReloaded += Update;
    }

    /// <summary>Точка на значке — сегодня есть события; подсказка называет их.</summary>
    private void Update()
    {
        var day = _window.Day;
        _icon.Icon = day.Today.Count > 0 ? _imageToday : _image;
        _icon.Text = _window.Strings.TrayTip(day);
    }

    public void Dispose()
    {
        _window.EventsReloaded -= Update;
        // Без этого значок остаётся в трее до наведения мыши.
        _icon.Visible = false;
        _icon.Dispose();
        _image.Dispose();
        _imageToday.Dispose();
    }
}
