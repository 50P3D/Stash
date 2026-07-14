using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Stash.Clipboard;

/// <summary>
/// Raises <see cref="ClipboardChanged"/> whenever the Windows clipboard
/// content changes. Purely event-driven: registers a clipboard format
/// listener with the OS, which then pushes WM_CLIPBOARDUPDATE messages to a
/// hidden message-only window. No polling, zero CPU while idle.
/// </summary>
public sealed class ClipboardMonitor : IDisposable
{
    private const int WM_CLIPBOARDUPDATE = 0x031D;
    private static readonly IntPtr HWND_MESSAGE = new(-3);

    private readonly HwndSource _source;
    private readonly DispatcherTimer _debounce;
    private bool _disposed;

    /// <summary>
    /// Fires on the UI thread after the clipboard changes and has been quiet
    /// for a moment. One copy often produces several WM_CLIPBOARDUPDATE
    /// messages (apps write each format as a separate clipboard update), so
    /// events are coalesced: the timer restarts on every message and fires
    /// once 150ms after the last one, when the format set is complete.
    /// </summary>
    public event Action? ClipboardChanged;

    /// <summary>
    /// When true, the next clipboard change is swallowed instead of raised.
    /// Needed later so Stash ignores clipboard writes it makes itself
    /// (e.g. during drag-out).
    /// </summary>
    public bool IgnoreNextChange { get; set; }

    public ClipboardMonitor()
    {
        // Message-only window: invisible, no taskbar entry, exists solely to
        // receive window messages. HWND_MESSAGE as parent is what makes it so.
        var parameters = new HwndSourceParameters("StashClipboardMonitor")
        {
            ParentWindow = HWND_MESSAGE,
            WindowStyle = 0,
        };
        _source = new HwndSource(parameters);
        _source.AddHook(WndProc);

        _debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
        _debounce.Tick += (_, _) =>
        {
            _debounce.Stop();
            ClipboardChanged?.Invoke();
        };

        if (!AddClipboardFormatListener(_source.Handle))
            throw new InvalidOperationException(
                $"AddClipboardFormatListener failed (error {Marshal.GetLastWin32Error()}).");
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_CLIPBOARDUPDATE)
        {
            if (IgnoreNextChange)
            {
                IgnoreNextChange = false;
            }
            else
            {
                // Restart the quiet-period timer; capture happens on Tick.
                _debounce.Stop();
                _debounce.Start();
            }
            handled = true;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _debounce.Stop();
        RemoveClipboardFormatListener(_source.Handle);
        _source.Dispose();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
}
