using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace NinePins.Desktop.Views;

/// <summary>
/// result entry; keyboard navigation of the cells only (ADR-0020): Enter and Tab jump to the next field, Shift+Tab to
/// the previous one, in the order of the view (host lanes, guest lanes, next duel; after the last field back to the
/// first one); ↑ and ↓ to the same value of the previous or next lane. Leaving a field hands its value to the view
/// model.
/// </summary>
/// <remarks>
/// the order is determined here instead of by the tab navigation of the nested lists (duels, sides, lanes), which
/// did not go through all lanes reliably
/// </remarks>
public partial class ResultsView : UserControl
{
    public ResultsView()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnCellKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnCellKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Source is not TextBox { Classes: var classes } cell || !classes.Contains("cell"))
        {
            return;
        }

        var target = e.Key switch
        {
            Key.Enter => NextCell(cell, +1),
            Key.Tab => NextCell(cell, e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : +1),
            Key.Up => CellOfLane(cell, -1),
            Key.Down => CellOfLane(cell, +1),
            _ => null,
        };
        if (target is not null)
        {
            target.Focus(NavigationMethod.Tab);
            e.Handled = true;
        }
    }

    /// <summary>
    /// the next or previous visible cell in the order of the view, wrapping around at the end
    /// </summary>
    /// <remarks>
    /// going forward from the last cell, its value is handed to the view model first: the last lane result can
    /// make the match a draw, so the card "Sudden Victory" appears and is the next cell (Q118)
    /// </remarks>
    private TextBox? NextCell(TextBox cell, int direction)
    {
        var cells = Cells();
        var index = cells.IndexOf(cell);
        if (index < 0)
        {
            return null;
        }
        if (direction > 0 && index == cells.Count - 1)
        {
            BindingOperations.GetBindingExpressionBase(cell, TextBox.TextProperty)?.UpdateSource();
            UpdateLayout();
            cells = Cells();
        }
        return cells[(index + direction + cells.Count) % cells.Count];
    }

    private List<TextBox> Cells() => [.. this.GetVisualDescendants()
        .OfType<TextBox>()
        .Where(other => other.Classes.Contains("cell") && other.IsEffectivelyVisible && other.IsEffectivelyEnabled)];

    /// <summary>
    /// the cell of the same value (full pins, total pins, misses) in the previous or next lane of the side
    /// </summary>
    private static TextBox? CellOfLane(TextBox cell, int offset)
    {
        var lanes = cell.FindAncestorOfType<ItemsControl>();
        var row = cell.FindAncestorOfType<Grid>();
        if (lanes is null || row is null)
        {
            return null;
        }

        var index = lanes.IndexFromContainer(row.FindAncestorOfType<ContentPresenter>() ?? (Control)row);
        if (index < 0 || lanes.ContainerFromIndex(index + offset) is not { } target)
        {
            return null;
        }
        return target.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(other => Equals(other.Tag, cell.Tag));
    }
}
