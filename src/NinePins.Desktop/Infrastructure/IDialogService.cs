using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// dialogs of the view models: message boxes and other dialogs with a result as a modal overlay inside the main
/// window (ADR-0016, ADR-0020) and the file dialogs of the operating system; view models depend on this
/// interface only, so tests can choose the answers
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// shows <paramref name="dialog"/>, e.g. a <see cref="MessageBoxViewModel"/>; if another dialog is open, it is
    /// shown after that one
    /// </summary>
    /// <returns>the result of the dialog, e.g. the button the user chose</returns>
    Task<TResult> ShowAsync<TResult>(DialogViewModel<TResult> dialog);

    /// <summary>
    /// shows the open dialog of the operating system for image files
    /// </summary>
    /// <returns>the opened file, to be disposed by the caller; null if the user cancelled</returns>
    /// <exception cref="IOException">the chosen file cannot be opened, e.g. it is locked</exception>
    /// <exception cref="UnauthorizedAccessException">no read access to the chosen file</exception>
    Task<Stream?> OpenImageAsync(ILocalizable title);
}
