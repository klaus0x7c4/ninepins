using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Styling;

namespace NinePins.Desktop.Views;

/// <summary>
/// window of the live score (ADR-0022); opened and closed by <see cref="Infrastructure.LiveScoreWindows"/>
/// </summary>
public partial class LiveScoreWindow : Window
{
    /// <summary>
    /// size the live score view is designed for, in device-independent pixels
    /// </summary>
    internal static readonly Size ReferenceSize = new(1600, 900);

    /// <summary>
    /// <see cref="ViewModels.LiveScoreViewModel.IsDarkLook"/> to the theme variant of the window
    /// </summary>
    public static readonly IValueConverter ThemeVariantOf =
        new FuncValueConverter<bool, ThemeVariant>(isDark => isDark ? ThemeVariant.Dark : ThemeVariant.Light);

    // the state to restore when the minimized window is brought to the front
    private WindowState _restoreState = WindowState.Normal;

    public LiveScoreWindow()
    {
        InitializeComponent();
        Host.SizeChanged += (_, e) => Scale(e.NewSize);
    }

    /// <summary>
    /// scale of the view in a window of <paramref name="size"/>: limited by the tighter direction compared with the
    /// reference size, so the view is laid out with the reference size in that direction and more in the other one,
    /// where the star-sized columns and the team totals take the spare space – no letterboxing (Q101)
    /// </summary>
    internal static double ScaleFor(Size size)
    {
        var scale = Math.Min(size.Width / ReferenceSize.Width, size.Height / ReferenceSize.Height);
        return double.IsFinite(scale) && scale > 0 ? scale : 1;
    }

    /// <summary>
    /// restores the window if it is minimized and activates it (Q102)
    /// </summary>
    public void BringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = _restoreState;
        }
        Activate();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == WindowStateProperty && change.GetNewValue<WindowState>() is var state and not WindowState.Minimized)
        {
            _restoreState = state;
        }
    }

    private void Scale(Size size)
    {
        var scale = ScaleFor(size);
        if (Scaler.LayoutTransform is ScaleTransform current && current.ScaleX.Equals(scale))
        {
            return;
        }
        Scaler.LayoutTransform = new ScaleTransform(scale, scale);
    }
}
