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

    public Tray(MainWindow window)
    {
        var strings = window.Strings;
        var fontItems = new List<(Forms.MenuItem Item, int Size)>();
        var fontMenu = new Forms.MenuItem(strings.MenuFontSize);
        for (var i = 0; i < WindowSettings.FontPresets.Count; i++)
        {
            var size = WindowSettings.FontPresets[i];
            var item = new Forms.MenuItem(strings.FontPresetName(i)) { RadioCheck = true };
            item.Click += (_, _) => window.SetListFontSize(size);
            fontMenu.MenuItems.Add(item);
            fontItems.Add((item, size));
        }

        var notifications = new Forms.MenuItem(strings.MenuNotifications);
        notifications.Click += (_, _) => window.NotificationsEnabled = !window.NotificationsEnabled;
        var preview = new Forms.MenuItem(strings.MenuShowNotification);
        preview.Click += (_, _) => window.ShowNotificationNow();
        var exit = new Forms.MenuItem(strings.MenuExit);
        exit.Click += (_, _) => window.Close();

        var menu = new Forms.ContextMenu();
        menu.MenuItems.AddRange([fontMenu, notifications, preview]);
        Forms.MenuItem? autostart = null;
        if (Autostart.ExePath is not null)
        {
            autostart = new Forms.MenuItem(strings.MenuAutostart);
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
            notifications.Checked = window.NotificationsEnabled;
            if (autostart is not null)
                autostart.Checked = Autostart.IsEnabled;
            // Если размер промежуточный, не отмечен ни один пункт.
            foreach (var (item, size) in fontItems)
                item.Checked = window.ListFontSize == size;
        };

        _image = Native.LoadSmallAppIcon();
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
    }

    public void Dispose()
    {
        // Без этого значок остаётся в трее до наведения мыши.
        _icon.Visible = false;
        _icon.Dispose();
        _image.Dispose();
    }
}
