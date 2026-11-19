using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

/// <summary>
/// records the shown message boxes and answers with the button chosen by <see cref="Answer"/>
/// (default: the default button); other dialogs are recorded in <see cref="ShownDialogs"/> and answered by
/// <see cref="DialogAnswer"/>; the image dialog returns <see cref="ImageFile"/> (null: cancelled)
/// </summary>
internal sealed class FakeDialogs : IDialogService
{
    public List<MessageBoxViewModel> Shown { get; } = [];

    /// <summary>
    /// the shown dialogs that are no message boxes
    /// </summary>
    public List<DialogViewModel> ShownDialogs { get; } = [];

    /// <summary>
    /// result of a dialog that is no message box; default: none, the test must set it
    /// </summary>
    public Func<DialogViewModel, object?> DialogAnswer { get; set; } =
        dialog => throw new InvalidOperationException($"No answer for {dialog.GetType().Name}");

    public Func<MessageBoxViewModel, MessageBoxButton> Answer { get; set; } =
        messageBox => messageBox.Buttons.First(button => button.IsDefault);

    /// <summary>
    /// set: the next message box stays open until the test completes this source (then it is reset);
    /// replaces <see cref="Answer"/> for that message box
    /// </summary>
    public TaskCompletionSource<MessageBoxButton>? PendingAnswer { get; set; }

    /// <summary>
    /// content of the file the user chooses in the image dialog; null: the user cancels
    /// </summary>
    public byte[]? ImageFile { get; set; }

    /// <summary>
    /// set: the image dialog stays open until the test completes this source; replaces <see cref="ImageFile"/>
    /// </summary>
    public TaskCompletionSource<Stream?>? PendingImageDialog { get; set; }

    public int ImageDialogsOpened { get; private set; }

    public Task<TResult> ShowAsync<TResult>(DialogViewModel<TResult> dialog)
    {
        if (dialog is MessageBoxViewModel messageBox)
        {
            return (Task<TResult>)(object)ShowMessageBox(messageBox);
        }

        ShownDialogs.Add(dialog);
        return Task.FromResult((TResult)DialogAnswer(dialog)!);
    }

    private Task<MessageBoxButton> ShowMessageBox(MessageBoxViewModel messageBox)
    {
        Shown.Add(messageBox);
        if (PendingAnswer is { } pending)
        {
            PendingAnswer = null;
            return pending.Task;
        }

        return Task.FromResult(Answer(messageBox));
    }

    public Task<Stream?> OpenImageAsync(ILocalizable title)
    {
        ImageDialogsOpened++;
        if (PendingImageDialog is not null)
        {
            return PendingImageDialog.Task;
        }

        return Task.FromResult<Stream?>(ImageFile is null ? null : new MemoryStream(ImageFile));
    }
}
