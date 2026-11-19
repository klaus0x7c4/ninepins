using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// shows one dialog (message box or other <see cref="DialogViewModel{TResult}"/>) at a time as an overlay in the
/// main window (bound to <see cref="Current"/>); further dialogs wait until the current one is closed. File
/// dialogs are the ones of the operating system, opened by the main window. Must be used on the UI thread.
/// </summary>
public sealed partial class DialogService : ObservableObject, IDialogService
{
    // formats SkiaSharp decodes (ADR-0017); "All files" allows other extensions as well
    private static readonly string[] ImagePatterns = ["*.png", "*.jpg", "*.jpeg", "*.bmp", "*.gif", "*.webp"];

    private readonly Queue<DialogViewModel> _waiting = new();
    private readonly IClipboardService _clipboard;
    private readonly ILocalizer _localizer;

    public DialogService(IClipboardService clipboard, ILocalizer localizer)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        ArgumentNullException.ThrowIfNull(localizer);

        _clipboard = clipboard;
        _localizer = localizer;
    }

    /// <summary>
    /// the dialog that is shown; null if none
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOpen))]
    public partial DialogViewModel? Current { get; private set; }

    /// <summary>
    /// a dialog is shown; the page behind it is disabled
    /// </summary>
    public bool IsOpen => Current is not null;

    public async Task<TResult> ShowAsync<TResult>(DialogViewModel<TResult> dialog)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        if (dialog is MessageBoxViewModel messageBox)
        {
            messageBox.Clipboard = _clipboard;
        }
        if (Current is null)
        {
            Current = dialog;
        }
        else
        {
            _waiting.Enqueue(dialog);
        }

        var result = await dialog.Result;

        Current = _waiting.Count > 0 ? _waiting.Dequeue() : null;
        return result;
    }

    public async Task<Stream?> OpenImageAsync(ILocalizable title)
    {
        ArgumentNullException.ThrowIfNull(title);

        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
        {
            return null;
        }

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title.Get(_localizer),
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType(_localizer["FilePicker.Images"]) { Patterns = ImagePatterns, MimeTypes = ["image/*"] },
                new FilePickerFileType(_localizer["FilePicker.AllFiles"]) { Patterns = ["*"] },
            ],
        });
        if (files.Count == 0)
        {
            return null;
        }

        using var file = files[0];
        return await file.OpenReadAsync();
    }
}
