using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a message box shown by the <see cref="IDialogService"/> as an overlay in the main window (ADR-0016)
/// </summary>
public sealed partial class MessageBoxViewModel : ViewModelBase
{
    private static readonly ILocalizable CopyDetailsText = new Localized("MessageBoxView.CopyDetails");
    private static readonly ILocalizable DetailsCopiedText = new Localized("MessageBoxView.DetailsCopied");

    private readonly TaskCompletionSource<MessageBoxButton> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <param name="buttons">at least one; at most one default and one cancel button</param>
    public MessageBoxViewModel(MessageBoxKind kind, ILocalizable title, ILocalizable message, IReadOnlyList<MessageBoxButton> buttons)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(buttons);
        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown message box kind");
        }
        if (buttons.Count == 0)
        {
            throw new ArgumentException("A message box needs at least one button", nameof(buttons));
        }
        if (buttons.Count(b => b.IsDefault) > 1 || buttons.Count(b => b.IsCancel) > 1)
        {
            throw new ArgumentException("At most one default and one cancel button are allowed", nameof(buttons));
        }

        Kind = kind;
        Title = title;
        Message = message;
        Buttons = [.. buttons];
    }

    public MessageBoxKind Kind { get; }

    public bool IsInformation => Kind == MessageBoxKind.Information;

    public bool IsQuestion => Kind == MessageBoxKind.Question;

    public bool IsWarning => Kind == MessageBoxKind.Warning;

    public bool IsError => Kind == MessageBoxKind.Error;

    public ILocalizable Title { get; }

    public ILocalizable Message { get; }

    public IReadOnlyList<MessageBoxButton> Buttons { get; }

    /// <summary>
    /// technical details (e.g. an exception), not localized; shown in an expander and can be copied
    /// </summary>
    public string? Details { get; init; }

    /// <summary>
    /// small text below the message, e.g. the version and time of an error (ADR-0018)
    /// </summary>
    public string? Footnote { get; init; }

    /// <summary>
    /// text of the copy button: "Copy details", after copying "Copied"
    /// </summary>
    public ILocalizable CopyDetailsButtonText => DetailsCopied ? DetailsCopiedText : CopyDetailsText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CopyDetailsButtonText))]
    public partial bool DetailsCopied { get; private set; }

    /// <summary>
    /// completed with the chosen button
    /// </summary>
    public Task<MessageBoxButton> Result => _result.Task;

    /// <summary>
    /// set by the dialog service when the message box is shown
    /// </summary>
    internal IClipboardService? Clipboard { get; set; }

    [RelayCommand]
    private void Choose(MessageBoxButton button)
    {
        ArgumentNullException.ThrowIfNull(button);
        if (!Buttons.Contains(button))
        {
            throw new ArgumentException("The button does not belong to this message box", nameof(button));
        }

        _result.TrySetResult(button);
    }

    [RelayCommand]
    private async Task CopyDetailsAsync()
    {
        if (Details is null || Clipboard is null)
        {
            return;
        }

        await Clipboard.SetTextAsync(Details);
        DetailsCopied = true;
    }
}
