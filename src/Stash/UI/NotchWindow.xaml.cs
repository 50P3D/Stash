using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Stash.UI;

/// <summary>
/// The always-on-top notch in the top-right corner of the primary screen.
/// Idle: a slim black pill. On capture (<see cref="FlashTick"/>): grows and
/// shows a green tick for a moment, then collapses back. Never takes focus —
/// the WS_EX_NOACTIVATE style means clicking it won't steal the keyboard
/// from whatever app the user is working in.
/// </summary>
public partial class NotchWindow : Window
{
    private const double IdleHeight = 14;
    private const double TickHeight = 30;
    private static readonly TimeSpan TickHold = TimeSpan.FromMilliseconds(900);
    private static readonly Duration Grow = new(TimeSpan.FromMilliseconds(120));
    private static readonly Duration Collapse = new(TimeSpan.FromMilliseconds(250));

    private readonly DispatcherTimer _holdTimer;

    /// <summary>Raised when the notch is clicked. Opens the pool in slice 3.</summary>
    public event Action? NotchClicked;

    public NotchWindow()
    {
        InitializeComponent();

        _holdTimer = new DispatcherTimer { Interval = TickHold };
        _holdTimer.Tick += (_, _) =>
        {
            _holdTimer.Stop();
            CollapseToNotch();
        };

        Loaded += (_, _) => PositionTopRight();
    }

    /// <summary>Green tick feedback for one capture. Safe to call rapidly —
    /// the hold timer restarts, so the tick just stays up longer.</summary>
    public void FlashTick()
    {
        Shell.BeginAnimation(HeightProperty,
            new DoubleAnimation(TickHeight, Grow) { EasingFunction = new CubicEase() });
        Tick.BeginAnimation(OpacityProperty, new DoubleAnimation(1, Grow));

        _holdTimer.Stop();
        _holdTimer.Start();
    }

    private void CollapseToNotch()
    {
        Shell.BeginAnimation(HeightProperty,
            new DoubleAnimation(IdleHeight, Collapse) { EasingFunction = new CubicEase() });
        Tick.BeginAnimation(OpacityProperty, new DoubleAnimation(0, Collapse));
    }

    private void OnNotchClicked(object sender, MouseButtonEventArgs e)
        => NotchClicked?.Invoke();

    private void PositionTopRight()
    {
        // Hug the very top of the primary screen, inset from the right edge.
        Left = SystemParameters.PrimaryScreenWidth - Width - 16;
        Top = 0;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // WS_EX_NOACTIVATE: clicking never steals focus from the user's app.
        // WS_EX_TOOLWINDOW: keeps the notch out of Alt+Tab.
        var hwnd = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
    }

    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);
}
