using Avalonia;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.Views;

namespace NinePins.Tests.Desktop;

/// <summary>
/// size, position and scaling of the live score window (ADR-0022, Q101, Q103)
/// </summary>
public class LiveScoreWindowTests
{
    [Fact]
    public void Calculate_FullHdScreen_CenteredSixteenToNine()
    {
        var placement = LiveScorePlacement.Calculate(new ScreenArea(new PixelRect(0, 0, 1920, 1040), 1), default);

        // the height limits: 1040 × 0.8 = 832 → 1479 × 832
        Assert.Equal(new WindowPlacement(220, 104, 1479, 832, IsMaximized: false), placement);
    }

    [Fact]
    public void Calculate_ScaledSecondScreen_SizeInDeviceIndependentPixels()
    {
        var placement = LiveScorePlacement.Calculate(new ScreenArea(new PixelRect(1920, 0, 2560, 1600), 2), default);

        // the width limits: 2560 × 0.8 = 2048 × 1152 pixels = 1024 × 576
        Assert.Equal(new WindowPlacement(1920 + 256, 224, 1024, 576, IsMaximized: false), placement);
    }

    [Fact]
    public void Calculate_ScalingZero_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LiveScorePlacement.Calculate(new ScreenArea(new PixelRect(0, 0, 100, 100), 0), default));
    }

    [Theory]
    [InlineData(1600, 900, 1)]
    [InlineData(3200, 1800, 2)]
    // 16:10 and 4:3: the width limits, the view gets more height
    [InlineData(1920, 1200, 1.2)]
    [InlineData(800, 600, 0.5)]
    // 21:9: the height limits, the view gets more width
    [InlineData(2560, 1080, 1.2)]
    [InlineData(0, 0, 1)]
    public void ScaleFor_WindowSize_TighterDirection(double width, double height, double expected)
    {
        Assert.Equal(expected, LiveScoreWindow.ScaleFor(new Size(width, height)), 6);
    }
}
