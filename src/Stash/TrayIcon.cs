using System.Windows.Forms;

namespace Stash;

/// <summary>
/// The system tray icon. This is the only piece of Stash that borrows from
/// WinForms — WPF has no built-in tray support, and NotifyIcon ships with
/// .NET so it costs no extra dependency. Placeholder system icon for now;
/// a proper icon comes with the notch slice.
/// </summary>
public sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _icon;

    public TrayIcon(Action onExit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Exit", null, (_, _) => onExit());

        _icon = new NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "Stash",
            ContextMenuStrip = menu,
            Visible = true,
        };
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
