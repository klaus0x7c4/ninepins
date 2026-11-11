using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input.Platform;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// puts text on the clipboard; keeps view models free of Avalonia types
/// </summary>
public interface IClipboardService
{
    Task SetTextAsync(string text);
}

/// <summary>
/// uses the clipboard of the main window
/// </summary>
internal sealed class AvaloniaClipboardService : IClipboardService
{
    public async Task SetTextAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow.Clipboard: { } clipboard })
        {
            await clipboard.SetTextAsync(text);
        }
    }
}
