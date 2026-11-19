using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace NinePins.Desktop.Views;

public partial class PlayerSelectionView : UserControl
{
    public PlayerSelectionView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // keyboard focus in the search box, so the user can type a name at once
        Dispatcher.UIThread.Post(() => Search.Focus(), DispatcherPriority.Loaded);
    }
}
