using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace NinePins.Desktop.Views;

public partial class MessageBoxView : UserControl
{
    public MessageBoxView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        // keyboard focus on the default button, so Enter, Escape and Tab work at once; the buttons
        // are created by the ItemsControl after this control is attached
        Dispatcher.UIThread.Post(
            () => (this.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsDefault)
                ?? this.GetVisualDescendants().OfType<Button>().LastOrDefault())?.Focus(),
            DispatcherPriority.Loaded);
    }
}
