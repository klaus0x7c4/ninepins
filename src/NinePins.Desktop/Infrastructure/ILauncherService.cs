using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// opens folders in the file manager of the operating system; an interface, so view models can be
/// tested without a window
/// </summary>
public interface ILauncherService
{
    /// <returns>false if the folder could not be opened</returns>
    Task<bool> OpenFolderAsync(string path);
}

/// <summary>
/// opens folders with the launcher of the main window
/// </summary>
internal sealed class AvaloniaLauncherService : ILauncherService
{
    public Task<bool> OpenFolderAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window }
            ? window.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path))
            : Task.FromResult(false);
    }
}
