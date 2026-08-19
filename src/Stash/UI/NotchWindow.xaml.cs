using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Stash.UI;

/// <summary>
/// The always-on-top notch at the top-center of the primary screen.
/// Idle: a slim black pill. On capture (<see cref="FlashTick"/>): grows and
/// shows a spinning red eye for a moment, then collapses back. Never takes focus —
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
    private const double IdleWidth = 56;
    private const double PreviewHeight = 28;
    private const double PreviewPadding = 28;

    private static readonly System.Windows.Media.Color IdleColor = System.Windows.Media.Color.FromArgb(0x99, 0x11, 0x11, 0x11);
    private static readonly System.Windows.Media.Color ActiveColor = System.Windows.Media.Color.FromArgb(0xFF, 0x00, 0x00, 0x00);
    private const int PreviewEdgeChars = 20;

    private readonly DispatcherTimer _holdTimer;
    private bool _isHovering;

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

        Loaded += (_, _) => PositionTopCenter();
    }

    private static readonly Duration SpinCycle = new(TimeSpan.FromSeconds(1.6));

    /// <summary>Spinning-eye feedback for one capture. Safe to call rapidly —
    /// the hold timer restarts, so the eye just keeps spinning longer.</summary>
    public void FlashTick()
    {
        Shell.BeginAnimation(HeightProperty,
            new DoubleAnimation(TickHeight, Grow) { EasingFunction = new CubicEase() });
        Eye.BeginAnimation(OpacityProperty, new DoubleAnimation(1, Grow));
        EyeSpin.BeginAnimation(RotateTransform.AngleProperty,
            new DoubleAnimation(0, 360, SpinCycle) { RepeatBehavior = RepeatBehavior.Forever });
        ShellBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(ActiveColor, Grow));

        _holdTimer.Stop();
        _holdTimer.Start();
    }

    private void CollapseToNotch()
    {
        Shell.BeginAnimation(HeightProperty,
            new DoubleAnimation(IdleHeight, Collapse) { EasingFunction = new CubicEase() });
        Eye.BeginAnimation(OpacityProperty, new DoubleAnimation(0, Collapse));
        EyeSpin.BeginAnimation(RotateTransform.AngleProperty, null);

        if (!_isHovering)
            ShellBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(IdleColor, Collapse));
    }

    /// <summary>Sets the text shown when hovering the notch — the last
    /// captured clip's plain text, truncated to "start…end" if long.</summary>
    public void SetPreview(string? text)
    {
        PreviewText.Text = string.IsNullOrWhiteSpace(text) ? "No clips yet" : BuildPreview(text);
    }

    private static string BuildPreview(string text)
    {
        text = text.ReplaceLineEndings(" ").Trim();
        return text.Length <= PreviewEdgeChars * 2
            ? text
            : text[..PreviewEdgeChars] + " … " + text[^PreviewEdgeChars..];
    }

    private void OnNotchMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _isHovering = true;
        ShellBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(ActiveColor, Grow));

        PreviewText.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
        var targetWidth = Math.Max(IdleWidth, PreviewText.DesiredSize.Width + PreviewPadding);
        Shell.BeginAnimation(WidthProperty,
            new DoubleAnimation(targetWidth, Grow) { EasingFunction = new CubicEase() });
        Shell.BeginAnimation(HeightProperty,
            new DoubleAnimation(PreviewHeight, Grow) { EasingFunction = new CubicEase() });
        PreviewText.BeginAnimation(OpacityProperty, new DoubleAnimation(1, Grow));
        Eye.BeginAnimation(OpacityProperty, new DoubleAnimation(0, Grow));
    }

    private void OnNotchMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        _isHovering = false;
        var stillActive = _holdTimer.IsEnabled;

        if (!stillActive)
            ShellBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(IdleColor, Collapse));

        Shell.BeginAnimation(WidthProperty,
            new DoubleAnimation(IdleWidth, Collapse) { EasingFunction = new CubicEase() });
        Shell.BeginAnimation(HeightProperty,
            new DoubleAnimation(stillActive ? TickHeight : IdleHeight, Collapse) { EasingFunction = new CubicEase() });
        PreviewText.BeginAnimation(OpacityProperty, new DoubleAnimation(0, Collapse));
        Eye.BeginAnimation(OpacityProperty, new DoubleAnimation(stillActive ? 1 : 0, Collapse));
    }

    private void OnNotchClicked(object sender, MouseButtonEventArgs e)
        => NotchClicked?.Invoke();

    private const double TopGap = 8;

    private void PositionTopCenter()
    {
        // Float below the top edge of the primary screen, centered horizontally.
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        Top = TopGap;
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
