using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a dialog shown by the <see cref="IDialogService"/> as a modal overlay in the main window; its view is found
/// by the <see cref="ViewLocator"/> (ADR-0016, ADR-0020)
/// </summary>
/// <remarks>
/// derive from <see cref="DialogViewModel{TResult}"/>; this base only lets the overlay hold dialogs of any
/// result type
/// </remarks>
public abstract class DialogViewModel : ViewModelBase
{
    private protected DialogViewModel()
    {
    }

    /// <summary>
    /// completed when the dialog is closed
    /// </summary>
    public abstract Task Closed { get; }
}

/// <summary>
/// a dialog that completes <see cref="Result"/> when it is closed, e.g. the chosen button of a message box or
/// the chosen player (ADR-0020)
/// </summary>
public abstract class DialogViewModel<TResult> : DialogViewModel
{
    private readonly TaskCompletionSource<TResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// completed with the result when the dialog is closed
    /// </summary>
    public Task<TResult> Result => _result.Task;

    public override Task Closed => _result.Task;

    /// <summary>
    /// closes the dialog with <paramref name="result"/>; a dialog is closed only once, later calls are ignored
    /// </summary>
    protected void Close(TResult result) => _result.TrySetResult(result);
}
