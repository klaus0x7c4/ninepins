using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace NinePins.Desktop.Themes;

/// <summary>
/// draws an icon of <c>Icons.axaml</c> (ADR-0016): the geometry is drawn with round line caps in the
/// foreground color and scaled from a square grid of <see cref="GridSize"/> units to the size of the control
/// </summary>
/// <remarks>
/// <see cref="PathIcon"/> only fills geometries, so line icons need their own control
/// </remarks>
public sealed class LineIcon : Control
{
    public static readonly StyledProperty<Geometry?> DataProperty =
        AvaloniaProperty.Register<LineIcon, Geometry?>(nameof(Data));

    public static readonly StyledProperty<IBrush?> ForegroundProperty =
        TextElement.ForegroundProperty.AddOwner<LineIcon>();

    /// <summary>
    /// line width in grid units
    /// </summary>
    public static readonly StyledProperty<double> StrokeThicknessProperty =
        AvaloniaProperty.Register<LineIcon, double>(nameof(StrokeThickness), 1.5);

    /// <summary>
    /// size of the square grid of the geometry; 24 for the line icons
    /// </summary>
    public static readonly StyledProperty<double> GridSizeProperty =
        AvaloniaProperty.Register<LineIcon, double>(nameof(GridSize), 24);

    /// <summary>
    /// fills the geometry instead of drawing its lines (e.g. the logo)
    /// </summary>
    public static readonly StyledProperty<bool> IsFilledProperty =
        AvaloniaProperty.Register<LineIcon, bool>(nameof(IsFilled));

    static LineIcon()
    {
        AffectsRender<LineIcon>(DataProperty, ForegroundProperty, StrokeThicknessProperty, GridSizeProperty, IsFilledProperty);
        AffectsMeasure<LineIcon>(GridSizeProperty);
    }

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public double StrokeThickness
    {
        get => GetValue(StrokeThicknessProperty);
        set => SetValue(StrokeThicknessProperty, value);
    }

    public double GridSize
    {
        get => GetValue(GridSizeProperty);
        set => SetValue(GridSizeProperty, value);
    }

    public bool IsFilled
    {
        get => GetValue(IsFilledProperty);
        set => SetValue(IsFilledProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        // without Width/Height the icon has its grid size in device-independent pixels
        return new Size(Math.Min(GridSize, availableSize.Width), Math.Min(GridSize, availableSize.Height));
    }

    public override void Render(DrawingContext context)
    {
        if (Data is null || Foreground is null || GridSize <= 0)
        {
            return;
        }

        var size = Math.Min(Bounds.Width, Bounds.Height);
        var scale = size / GridSize;
        var transform = Matrix.CreateScale(scale, scale)
            * Matrix.CreateTranslation((Bounds.Width - size) / 2, (Bounds.Height - size) / 2);

        using (context.PushTransform(transform))
        {
            if (IsFilled)
            {
                context.DrawGeometry(Foreground, null, Data);
            }
            else
            {
                var pen = new Pen(Foreground, StrokeThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
                context.DrawGeometry(null, pen, Data);
            }
        }
    }
}
