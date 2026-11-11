using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// dialogs of the view models: message boxes as a modal overlay inside the main window (ADR-0016) and the
/// file dialogs of the operating system; view models depend on this interface only, so tests can choose
/// the answers
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// shows <paramref name="messageBox"/>; if another message box is open, it is shown after that one
    /// </summary>
    /// <returns>the button the user chose</returns>
    Task<MessageBoxButton> ShowAsync(MessageBoxViewModel messageBox);

    /// <summary>
    /// shows the open dialog of the operating system for image files
    /// </summary>
    /// <returns>the opened file, to be disposed by the caller; null if the user cancelled</returns>
    /// <exception cref="IOException">the chosen file cannot be opened, e.g. it is locked</exception>
    /// <exception cref="UnauthorizedAccessException">no read access to the chosen file</exception>
    Task<Stream?> OpenImageAsync(ILocalizable title);
}
