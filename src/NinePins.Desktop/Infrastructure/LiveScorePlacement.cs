using Avalonia;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// default size and position of a live score window (ADR-0022, Q103): 16:9, centered on the working area of the
/// screen of the main window, filling a part of it, so the user sees it is a window to be moved and maximized
/// </summary>
internal static class LiveScorePlacement
{
    /// <summary>
    /// part of the working area the window fills in its tighter direction
    /// </summary>
    internal const double Fill = 0.8;

    private const double AspectRatio = 16.0 / 9.0;

    /// <param name="frame">size of title bar and borders in device-independent pixels</param>
    /// <exception cref="ArgumentOutOfRangeException">scaling of the screen not positive</exception>
    public static WindowPlacement Calculate(ScreenArea screen, Size frame)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(screen.Scaling);

        var width = screen.WorkingArea.Width * Fill;
        var height = screen.WorkingArea.Height * Fill;
        if (width / height > AspectRatio)
        {
            width = height * AspectRatio;
        }
        else
        {
            height = width / AspectRatio;
        }

        var size = new Size(Math.Round(width / screen.Scaling), Math.Round(height / screen.Scaling));
        return WindowPlacement.Centered(size, frame, screen);
    }
}
