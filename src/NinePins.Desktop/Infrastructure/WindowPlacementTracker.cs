using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// places a window where it was closed last and reports its placement when it is closed again (ADR-0024)
/// </summary>
internal sealed class WindowPlacementTracker
{
    private readonly Window _window;
    private readonly WindowPlacement? _saved;
    private readonly Func<Size, WindowPlacement?> _getDefault;

    /// <summary>
    /// the last placement in which the window was not minimized
    /// </summary>
    private WindowPlacement? _current;

    private WindowPlacementTracker(Window window, WindowPlacement? saved, Func<Size, WindowPlacement?> getDefault)
    {
        _window = window;
        _saved = saved;
        _getDefault = getDefault;
    }

    /// <summary>
    /// must be called before the window is shown
    /// </summary>
    /// <param name="saved">placement of the last time; null if there is none</param>
    /// <param name="getDefault">placement if the window would not be completely visible at the saved one, called with
    /// the size of title bar and borders; null if the system has to decide</param>
    /// <param name="closing">receives the placement when the window is closed</param>
    public static void Attach(
        Window window, WindowPlacement? saved, Func<Size, WindowPlacement?> getDefault, Action<WindowPlacement> closing)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(getDefault);
        ArgumentNullException.ThrowIfNull(closing);

        var tracker = new WindowPlacementTracker(window, saved, getDefault);
        window.WindowStartupLocation =
            tracker.Place() is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.Manual;
        window.Opened += (_, _) => tracker.OnOpened();
        window.Closing += (_, _) =>
        {
            tracker.Record();
            if (tracker._current is { } placement)
            {
                closing(placement);
            }
        };
    }

    private void OnOpened()
    {
        // again once shown: the size was applied with the scaling of the screen the window was created on, which
        // differs on PCs with screens of different scaling, and only now the size of the frame is reliable
        var placement = Place();
        if (placement is { IsMaximized: true })
        {
            // the size is applied by the layout; it is the one the window gets back when it is no longer maximized
            _window.UpdateLayout();
            _window.WindowState = WindowState.Maximized;
        }
        _current = placement;
        if (placement is null)
        {
            // placed by the system: maximizing the window needs a normal placement to go back to
            Record();
        }

        _window.PositionChanged += (_, _) => RecordLater();
        _window.Resized += (_, _) => RecordLater();
        _window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.WindowStateProperty)
            {
                RecordLater();
            }
        };
    }

    private WindowPlacement? Place()
    {
        var frame = _window.FrameSize is { } frameSize
            ? new Size(
                Math.Max(0, frameSize.Width - _window.ClientSize.Width),
                Math.Max(0, frameSize.Height - _window.ClientSize.Height))
            : default;
        // the window never gets smaller than its minimum, so a smaller size would be checked wrongly
        var saved = _saved is null
            ? null
            : _saved with
            {
                Width = Math.Max(_saved.Width, _window.MinWidth),
                Height = Math.Max(_saved.Height, _window.MinHeight),
            };
        var placement = saved?.FitTo(_window.Screens.All.Select(ScreenArea.Of), frame) ?? _getDefault(frame);
        if (placement is null)
        {
            return null;
        }

        // the position first: the window moves to the screen and takes over its scaling for the size
        _window.Position = new PixelPoint(placement.X, placement.Y);
        _window.Width = placement.Width;
        _window.Height = placement.Height;
        return placement;
    }

    /// <summary>
    /// when a window is maximized, its new position and size are reported before its new state; afterwards they fit
    /// together
    /// </summary>
    private void RecordLater() => Dispatcher.UIThread.Post(Record);

    private void Record()
    {
        if (_window.PlatformImpl is null || _window.WindowState == WindowState.Minimized)
        {
            // closed meanwhile, or minimized: the placement before counts
            return;
        }

        if (_window.WindowState == WindowState.Normal)
        {
            _current = new WindowPlacement(
                _window.Position.X, _window.Position.Y, _window.ClientSize.Width, _window.ClientSize.Height, IsMaximized: false);
        }
        else if (_current is not null)
        {
            _current = _current with { IsMaximized = true };
            // maximized on another screen than the one of the normal position: that screen counts
            if (_window.Screens.ScreenFromWindow(_window) is { } screen
                && _current.FitTo([ScreenArea.Of(screen)], default) is null)
            {
                _current = WindowPlacement.Centered(new Size(_current.Width, _current.Height), default, ScreenArea.Of(screen))
                    with { IsMaximized = true };
            }
        }
    }
}
