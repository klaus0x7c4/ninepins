using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace NinePins.Desktop.Themes;

/// <summary>
/// shows its child at its natural size if it fits, otherwise scaled down to the available width, but not below
/// <see cref="MinScale"/>; below that the child gets the width it can have at that scale, so a text trims with
/// "…" (names on the live score window, Q106)
/// </summary>
/// <remarks>
/// unlike a <c>Viewbox</c>, a child that fits keeps its size, and the scale has a lower limit; the child is laid
/// out at its unscaled size and drawn scaled from its top left corner
/// </remarks>
public sealed class ShrinkToFit : Decorator
{
    public static readonly StyledProperty<double> MinScaleProperty =
        AvaloniaProperty.Register<ShrinkToFit, double>(nameof(MinScale), 0.7,
            validate: value => value is > 0 and <= 1);

    private double _scale = 1;

    static ShrinkToFit()
    {
        AffectsMeasure<ShrinkToFit>(MinScaleProperty);
    }

    /// <summary>
    /// the smallest scale, between 0 (exclusive) and 1; default 0.7
    /// </summary>
    public double MinScale
    {
        get => GetValue(MinScaleProperty);
        set => SetValue(MinScaleProperty, value);
    }

    /// <summary>
    /// the scale of the last layout; 1 if the child fits
    /// </summary>
    internal double Scale => _scale;

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Child is not { } child)
        {
            _scale = 1;
            return default;
        }

        child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var natural = child.DesiredSize;
        var fitScale = natural.Width <= availableSize.Width ? 1 : availableSize.Width / natural.Width;
        _scale = Math.Max(fitScale, MinScale);
        // decided on the scale: natural width × scale can exceed the available width by rounding
        if (fitScale < MinScale)
        {
            // too long even at the smallest scale: the child gets the width that is left at that scale
            child.Measure(new Size(availableSize.Width / _scale, double.PositiveInfinity));
        }

        var desired = child.DesiredSize;
        return new Size(Math.Min(desired.Width * _scale, availableSize.Width), desired.Height * _scale);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Child is not { } child)
        {
            return finalSize;
        }

        child.Arrange(new Rect(0, 0, finalSize.Width / _scale, finalSize.Height / _scale));
        if (_scale == 1)
        {
            child.RenderTransform = null;
        }
        else if (child.RenderTransform is not ScaleTransform current || current.ScaleX != _scale)
        {
            child.RenderTransformOrigin = RelativePoint.TopLeft;
            child.RenderTransform = new ScaleTransform(_scale, _scale);
        }
        return finalSize;
    }
}
