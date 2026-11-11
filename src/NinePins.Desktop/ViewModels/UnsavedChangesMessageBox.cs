using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// shown when a form is left with input that cannot be saved (ADR-0016): lists the errors and offers
/// <see cref="Correct"/> (stay, default and Escape) or <see cref="Discard"/> (leave without saving)
/// </summary>
public sealed class UnsavedChangesMessageBox
{
    private static readonly ILocalizable TitleText = new Localized("UnsavedChangesMessageBox.Title");

    public UnsavedChangesMessageBox(IEnumerable<ILocalizable> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var message = new LocalizedLines();
        message.Add("UnsavedChangesMessageBox.Text");
        foreach (var error in errors)
        {
            message.Add(new LocalizedJoin(string.Empty, [new NotLocalized("• "), error]));
        }

        ViewModel = new MessageBoxViewModel(MessageBoxKind.Warning, TitleText, message, [Discard, Correct]);
    }

    public MessageBoxButton Discard { get; } =
        new(new Localized("UnsavedChangesMessageBox.Discard")) { IsDestructive = true };

    public MessageBoxButton Correct { get; } =
        new(new Localized("UnsavedChangesMessageBox.Correct")) { IsDefault = true, IsCancel = true };

    public MessageBoxViewModel ViewModel { get; }
}
