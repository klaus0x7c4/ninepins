using Avalonia;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

/// <summary>
/// a restored window must be completely visible, otherwise the default is used (ADR-0024)
/// </summary>
public class WindowPlacementTests
{
    private static readonly Size Frame = new(16, 39);
    private static readonly ScreenArea Main = new(new PixelRect(0, 0, 1920, 1040), 1);
    private static readonly ScreenArea Projector = new(new PixelRect(1920, 0, 3840, 2160), 2);

    [Theory]
    [InlineData(100, 100)]
    // completely in the corners
    [InlineData(0, 0)]
    [InlineData(1920 - 1016, 1040 - 739)]
    // snapped: the invisible borders are outside the screen
    [InlineData(-8, 0)]
    // on the second screen with a scaling of 200 %
    [InlineData(1920, 0)]
    [InlineData(1920 + 3840 - 2 * 1016, 2160 - 2 * 739)]
    public void FitTo_CompletelyVisible_Unchanged(int x, int y)
    {
        var placement = new WindowPlacement(x, y, 1000, 700, IsMaximized: false);

        Assert.Equal(placement, placement.FitTo([Main, Projector], Frame));
    }

    [Theory]
    // partly outside: left, top, bottom
    [InlineData(-9, 100)]
    [InlineData(100, -9)]
    [InlineData(100, 400)]
    // on both screens
    [InlineData(1500, 100)]
    // on no screen
    [InlineData(-3000, 100)]
    [InlineData(100, 5000)]
    [InlineData(int.MaxValue, int.MinValue)]
    public void FitTo_NotCompletelyVisible_Null(int x, int y)
    {
        Assert.Null(new WindowPlacement(x, y, 1000, 700, IsMaximized: false).FitTo([Main, Projector], Frame));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FitTo_ScreenMissing_Null(bool isMaximized)
    {
        Assert.Null(new WindowPlacement(2500, 100, 1000, 700, isMaximized).FitTo([Main], Frame));
        Assert.Null(new WindowPlacement(100, 100, 1000, 700, isMaximized).FitTo([], Frame));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1000, 700)]
    [InlineData(double.NaN, 700)]
    [InlineData(double.PositiveInfinity, 700)]
    public void FitTo_InvalidSize_Null(double width, double height)
    {
        Assert.Null(new WindowPlacement(100, 100, width, height, IsMaximized: true).FitTo([Main], Frame));
    }

    [Fact]
    public void FitTo_MaximizedTooLargeForScreen_StaysMaximizedWithVisibleNormalSize()
    {
        var small = new ScreenArea(new PixelRect(0, 0, 1366, 728), 1);

        var placement = new WindowPlacement(43, -36, 1280, 800, IsMaximized: true).FitTo([small], Frame);

        Assert.Equal(new WindowPlacement(35, 0, 1280, 689, IsMaximized: true), placement);
    }

    [Fact]
    public void Centered_ScaledScreen_WholeWindowCentered()
    {
        var placement = WindowPlacement.Centered(new Size(1000, 700), Frame, Projector);

        Assert.Equal(new WindowPlacement(1920 + (3840 - 2032) / 2, (2160 - 1478) / 2, 1000, 700, IsMaximized: false), placement);
    }
}
