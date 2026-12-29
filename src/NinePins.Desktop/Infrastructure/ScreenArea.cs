using Avalonia;
using Avalonia.Platform;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// the part of a screen windows can use; Avalonia's <see cref="Screen"/> cannot be created in tests
/// </summary>
/// <param name="WorkingArea">screen without the taskbar, in physical pixels of the desktop</param>
/// <param name="Scaling">physical pixels per device-independent pixel</param>
internal readonly record struct ScreenArea(PixelRect WorkingArea, double Scaling)
{
    public static ScreenArea Of(Screen screen) => new(screen.WorkingArea, screen.Scaling);
}
