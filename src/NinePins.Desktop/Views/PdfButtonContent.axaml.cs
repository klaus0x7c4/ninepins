using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace NinePins.Desktop.Views;

/// <summary>
/// content of a button that opens a PDF: icon and text, replaced by the progress while the PDF is created and opened
/// </summary>
public partial class PdfButtonContent : UserControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<PdfButtonContent, string?>(nameof(Text));

    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<PdfButtonContent, Geometry?>(nameof(Icon));

    public PdfButtonContent()
    {
        InitializeComponent();
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public Geometry? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }
}
