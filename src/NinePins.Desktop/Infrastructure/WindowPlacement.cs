using Avalonia;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// where a window is when it is neither maximized nor minimized, and whether it is maximized (ADR-0024)
/// </summary>
/// <param name="X">left edge of the window in physical pixels of the desktop</param>
/// <param name="Y">top edge of the window in physical pixels of the desktop</param>
/// <param name="Width">width of the content in device-independent pixels</param>
/// <param name="Height">height of the content in device-independent pixels</param>
/// <param name="IsMaximized">maximized on the screen the position is on</param>
public sealed record WindowPlacement(int X, int Y, double Width, double Height, bool IsMaximized)
{
    /// <summary>
    /// part of a window that may be outside the working area, in device-independent pixels: the invisible borders of
    /// Windows, which a window snapped to the edge of the screen has outside of it
    /// </summary>
    internal const double Tolerance = 8;

    /// <summary>
    /// the placement if the whole window is visible on one of the <paramref name="screens"/>. In doubt the default
    /// is used rather than a window that is partly or completely invisible. A maximized window is always visible,
    /// so only its screen has to exist; if the size after maximizing does not fit, it is centered.
    /// </summary>
    /// <param name="frame">size of title bar and borders in device-independent pixels</param>
    /// <returns>null if the default has to be used</returns>
    internal WindowPlacement? FitTo(IEnumerable<ScreenArea> screens, Size frame)
    {
        // not positive: edited by hand or incomplete file
        if (!(Width > 0 && Height > 0))
        {
            return null;
        }

        foreach (var screen in screens)
        {
            var area = screen.WorkingArea;
            // double: positions of an edited file must not overflow
            var width = (Width + frame.Width) * screen.Scaling;
            var height = (Height + frame.Height) * screen.Scaling;
            var centerX = X + width / 2;
            var centerY = Y + height / 2;
            if (centerX < area.X || centerX >= area.Right || centerY < area.Y || centerY >= area.Bottom)
            {
                continue;
            }

            var tolerance = Tolerance * screen.Scaling;
            if (X >= area.X - tolerance && X + width <= area.Right + tolerance
                && Y >= area.Y - tolerance && Y + height <= area.Bottom + tolerance)
            {
                return this;
            }
            return IsMaximized ? Centered(new Size(Width, Height), frame, screen) with { IsMaximized = true } : null;
        }
        return null;
    }

    /// <summary>
    /// the whole window centered on the working area of <paramref name="screen"/>, made smaller if it does not fit
    /// </summary>
    /// <param name="size">size of the content in device-independent pixels</param>
    /// <param name="frame">size of title bar and borders in device-independent pixels</param>
    internal static WindowPlacement Centered(Size size, Size frame, ScreenArea screen)
    {
        var area = screen.WorkingArea;
        var width = Math.Min(size.Width, area.Width / screen.Scaling - frame.Width);
        var height = Math.Min(size.Height, area.Height / screen.Scaling - frame.Height);
        return new WindowPlacement(
            area.X + (int)Math.Round((area.Width - (width + frame.Width) * screen.Scaling) / 2),
            area.Y + (int)Math.Round((area.Height - (height + frame.Height) * screen.Scaling) / 2),
            width,
            height,
            IsMaximized: false);
    }
}
