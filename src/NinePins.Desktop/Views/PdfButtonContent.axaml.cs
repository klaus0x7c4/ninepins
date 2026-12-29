using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.Views;

/// <summary>
/// content of a button that prints a document or opens it as PDF: icon and text, replaced by the progress meanwhile
/// </summary>
public partial class PdfButtonContent : UserControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<PdfButtonContent, string?>(nameof(Text));

    public static readonly StyledProperty<Geometry?> IconProperty =
        AvaloniaProperty.Register<PdfButtonContent, Geometry?>(nameof(Icon));

    public static readonly StyledProperty<ILocalizable?> StatusProperty =
        AvaloniaProperty.Register<PdfButtonContent, ILocalizable?>(nameof(Status));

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

    /// <summary>
    /// the progress; null: icon and text are shown
    /// </summary>
    public ILocalizable? Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }
}
