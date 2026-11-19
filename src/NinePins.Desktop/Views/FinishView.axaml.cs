using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Views;

/// <summary>
/// area "Finish"; puts the cursor into the remarks when the view model asks for it; the boxes of the team captains (side in <c>Tag</c>) show their suggestions when the user enters
/// them and hand their text to the view model only when the focus leaves the box or a suggestion is chosen – not
/// when the focus moves into their own suggestion list, which would store the typed part of the name (Q89)
/// </summary>
public partial class FinishView : UserControl
{
    // the suggestion list was just closed: the box takes the focus back and must not open the list again
    private bool _dropDownJustClosed;

    // the view model whose RemarksFocusRequested is subscribed
    private FinishViewModel? _finish;

    public FinishView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_finish is not null)
        {
            _finish.RemarksFocusRequested -= OnRemarksFocusRequested;
        }
        _finish = DataContext as FinishViewModel;
        if (_finish is not null)
        {
            _finish.RemarksFocusRequested += OnRemarksFocusRequested;
        }
    }

    /// <summary>
    /// "Enter reason" when aborting a match: the cursor at the end of the remarks (Q94)
    /// </summary>
    private void OnRemarksFocusRequested(object? sender, EventArgs e)
    {
        RemarksBox.Focus(NavigationMethod.Tab);
        RemarksBox.CaretIndex = RemarksBox.Text?.Length ?? 0;
    }

    private void OnCaptainGotFocus(object? sender, FocusChangedEventArgs e)
    {
        // only when the user enters the box, not when it takes the focus back after a suggestion was chosen
        var justClosed = _dropDownJustClosed;
        _dropDownJustClosed = false;
        if (sender is AutoCompleteBox box && e.Source is TextBox && !justClosed
            && e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Pointer)
        {
            box.IsDropDownOpen = true;
        }
    }

    private void OnCaptainLostFocus(object? sender, RoutedEventArgs e)
    {
        if (sender is AutoCompleteBox box && !box.IsKeyboardFocusWithin && !box.IsDropDownOpen)
        {
            _dropDownJustClosed = false;
            Store(box);
        }
    }

    private void OnCaptainDropDownClosed(object? sender, EventArgs e)
    {
        _dropDownJustClosed = true;
        // a suggestion was chosen (click or Enter); Escape restores the typed text
        if (sender is AutoCompleteBox { SelectedItem: string chosen } box && box.Text == chosen)
        {
            Store(box);
        }
    }

    private void Store(AutoCompleteBox box)
    {
        if (DataContext is FinishViewModel finish && box.Tag is MatchSide side)
        {
            finish.StoreCaptainCommand.Execute(side);
        }
    }
}
