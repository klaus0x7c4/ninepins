using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using NinePins.Desktop.Themes;

namespace NinePins.Tests.Desktop;

/// <summary>
/// names on the live score window: shrunk to fit, at most to the minimum scale (Q106)
/// </summary>
public class ShrinkToFitTests
{
    [Fact]
    public void Measure_ChildFits_NaturalSize()
    {
        var shrink = Create(childWidth: 200);

        shrink.Measure(new Size(300, 100));

        Assert.Equal(1, shrink.Scale);
        Assert.Equal(new Size(200, 40), shrink.DesiredSize);
    }

    [Fact]
    public void Measure_ChildTooWide_ScaledToAvailableWidth()
    {
        var shrink = Create(childWidth: 400);

        shrink.Measure(new Size(320, 100));

        Assert.Equal(0.8, shrink.Scale, 6);
        Assert.Equal(320, shrink.DesiredSize.Width, 6);
        Assert.Equal(32, shrink.DesiredSize.Height, 6);
    }

    [Fact]
    public void Arrange_ChildTooWide_DrawnScaled()
    {
        var shrink = Create(childWidth: 400);
        shrink.Measure(new Size(320, 100));

        shrink.Arrange(new Rect(0, 0, 320, 32));

        var transform = Assert.IsType<ScaleTransform>(shrink.Child!.RenderTransform);
        Assert.Equal(0.8, transform.ScaleX, 6);
        Assert.Equal(400, shrink.Child.Bounds.Width, 6);
    }

    [Fact]
    public void Measure_ChildFarTooWide_MinimumScaleAndLimitedWidth()
    {
        var shrink = Create(childWidth: 1000);

        shrink.Measure(new Size(350, 100));

        Assert.Equal(0.7, shrink.Scale, 6);
        Assert.Equal(350, shrink.DesiredSize.Width, 6);
    }

    /// <summary>
    /// a child that takes at most its width, like a text that is trimmed
    /// </summary>
    private static ShrinkToFit Create(double childWidth) =>
        new() { Child = new Border { MaxWidth = childWidth, MinWidth = 0, Height = 40, Child = new Border { Width = childWidth } } };
}
