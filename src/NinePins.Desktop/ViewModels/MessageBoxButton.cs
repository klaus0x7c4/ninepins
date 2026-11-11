using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// button of a message box; <see cref="IDialogService.ShowAsync"/> returns the chosen instance, so the
/// caller compares it with the buttons it created (reference equality)
/// </summary>
public sealed class MessageBoxButton
{
    public MessageBoxButton(ILocalizable text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
    }

    public ILocalizable Text { get; }

    /// <summary>
    /// highlighted, chosen with Enter and focused when the message box opens
    /// </summary>
    public bool IsDefault { get; init; }

    /// <summary>
    /// chosen with Escape
    /// </summary>
    public bool IsCancel { get; init; }

    /// <summary>
    /// shown as a dangerous action, e.g. "Delete" or "Discard changes"
    /// </summary>
    public bool IsDestructive { get; init; }

    /// <summary>
    /// "OK", default and cancel button
    /// </summary>
    public static MessageBoxButton Ok() => new(new Localized("Common.Ok")) { IsDefault = true, IsCancel = true };
}
