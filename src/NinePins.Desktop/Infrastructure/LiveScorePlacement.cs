using Avalonia;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// size and position of a new live score window (ADR-0022, Q103): 16:9, centered on the working area of the
/// screen of the main window, filling a part of it, so the user sees it is a window to be moved and maximized
/// </summary>
internal static class LiveScorePlacement
{
    /// <summary>
    /// part of the working area the window fills in its tighter direction
    /// </summary>
    internal const double Fill = 0.8;

    private const double AspectRatio = 16.0 / 9.0;

    /// <param name="workingArea">working area of the screen in physical pixels</param>
    /// <param name="scaling">pixels per device-independent pixel of the screen</param>
    /// <returns>the client size in device-independent pixels and the top left corner in physical pixels</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scaling"/> not positive</exception>
    public static (Size Size, PixelPoint Position) Calculate(PixelRect workingArea, double scaling)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(scaling);

        var width = workingArea.Width * Fill;
        var height = workingArea.Height * Fill;
        if (width / height > AspectRatio)
        {
            width = height * AspectRatio;
        }
        else
        {
            height = width / AspectRatio;
        }

        var position = new PixelPoint(
            workingArea.X + (int)Math.Round((workingArea.Width - width) / 2),
            workingArea.Y + (int)Math.Round((workingArea.Height - height) / 2));
        return (new Size(Math.Round(width / scaling), Math.Round(height / scaling)), position);
    }
}
