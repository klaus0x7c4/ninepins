namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// folders and files of the application in &lt;LocalApplicationData&gt;/NinePins
/// (Windows: %LOCALAPPDATA%\NinePins, Linux: ~/.local/share/NinePins; ADR-0004, ADR-0005)
/// </summary>
public sealed class AppPaths
{
    private const string AppFolderName = "NinePins";

    public AppPaths(string dataDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        DataDirectory = dataDirectory;
    }

    public static AppPaths Default { get; } = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create),
        AppFolderName));

    public string DataDirectory { get; }

    public string DatabaseFile => Path.Combine(DataDirectory, "ninepins.db");

    public string LogDirectory => Path.Combine(DataDirectory, "logs");
}
