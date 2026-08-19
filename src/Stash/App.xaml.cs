using System.Windows;
using Stash.Clipboard;
using Stash.UI;

namespace Stash;

public partial class App : System.Windows.Application
{
    private ClipboardMonitor? _monitor;
    private TrayIcon? _tray;
    private NotchWindow? _notch;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _monitor = new ClipboardMonitor();
        _monitor.ClipboardChanged += OnClipboardChanged;
        _tray = new TrayIcon(onExit: Shutdown);

        _notch = new NotchWindow();
        _notch.NotchClicked += () => Console.WriteLine("Notch clicked — pool opens here in slice 3.");
        _notch.Show();

        Console.WriteLine("Stash is running. Copy something anywhere to see it captured.");
        Console.WriteLine("Exit via the tray icon's right-click menu.");
    }

    private void OnClipboardChanged()
    {
        var clip = Clip.Capture();
        if (clip is null)
            return;

        _notch?.FlashTick();
        _notch?.SetPreview(clip.PlainText);

        Console.WriteLine();
        Console.WriteLine($"[{clip.CapturedAt:HH:mm:ss}] captured {clip.Formats.Count} format(s): "
                          + string.Join(", ", clip.Formats.Keys));

        if (clip.PlainText is { } text)
        {
            var preview = text.ReplaceLineEndings(" ");
            if (preview.Length > 80)
                preview = preview[..80] + "…";
            Console.WriteLine($"  text: {preview}");
        }
        else
        {
            Console.WriteLine("  (no plain text — formats captured but unused in v1)");
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _monitor?.Dispose();
        base.OnExit(e);
    }
}
