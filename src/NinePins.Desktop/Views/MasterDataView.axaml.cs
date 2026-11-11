using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace NinePins.Desktop.Views;

public partial class MasterDataView : UserControl
{
    public MasterDataView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// puts the cursor into the first input field of the new entry, so typing can start at once
    /// </summary>
    private void OnNewClick(object? sender, RoutedEventArgs e)
    {
        // after the command has shown the new entry and the form is laid out
        Dispatcher.UIThread.Post(
            () => FormHost.GetVisualDescendants()
                .OfType<TextBox>()
                .FirstOrDefault(textBox => textBox.IsEffectivelyVisible && textBox.IsEffectivelyEnabled && !textBox.IsReadOnly)
                ?.Focus(),
            DispatcherPriority.Background);
    }
}
