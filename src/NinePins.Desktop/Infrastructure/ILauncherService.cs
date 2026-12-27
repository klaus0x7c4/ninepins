using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// opens folders and files with the program the operating system uses for them; an interface, so view models can be
/// tested without a window
/// </summary>
public interface ILauncherService
{
    /// <returns>false if the folder could not be opened</returns>
    Task<bool> OpenFolderAsync(string path);

    /// <returns>false if the file could not be opened, e.g. no program for its type is installed</returns>
    Task<bool> OpenFileAsync(string path);
}

/// <summary>
/// opens folders and files with the launcher of the main window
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

    public Task<bool> OpenFileAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        return Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: { } window }
            ? window.Launcher.LaunchFileInfoAsync(new FileInfo(path))
            : Task.FromResult(false);
    }
}
