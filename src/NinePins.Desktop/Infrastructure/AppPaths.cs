namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// folders and files of the application: by default in &lt;LocalApplicationData&gt;/NinePins
/// (Windows: %LOCALAPPDATA%\NinePins, Linux: ~/.local/share/NinePins; ADR-0004, ADR-0005), in
/// portable mode next to the file portable.txt or in the folder of an environment variable (ADR-0019)
/// </summary>
public sealed class AppPaths
{
    /// <summary>
    /// environment variable with the data folder; a relative path is relative to the folder of the
    /// <see cref="PortableFileName"/> that was found, without one to the program folder
    /// </summary>
    public const string DataDirectoryVariable = "NINEPINS_DATA_DIR";

    /// <summary>
    /// a file with this name in the program folder or its parent folder switches the portable mode on; its
    /// content is not read
    /// </summary>
    public const string PortableFileName = "portable.txt";

    /// <summary>
    /// data folder next to the <see cref="PortableFileName"/> that was found
    /// </summary>
    public const string PortableFolderName = "NinePinsData";

    private const string AppFolderName = "NinePins";

    public AppPaths(string dataDirectory, DataDirectorySource source = DataDirectorySource.Default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(dataDirectory);
        DataDirectory = dataDirectory;
        Source = source;
    }

    /// <summary>
    /// the paths of this process, detected once
    /// </summary>
    public static AppPaths Current { get; } = Detect(
        AppContext.BaseDirectory,
        Environment.GetEnvironmentVariable(DataDirectoryVariable),
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create));

    public string DataDirectory { get; }

    public DataDirectorySource Source { get; }

    /// <summary>
    /// the data is not in the per-user folder
    /// </summary>
    public bool IsPortable => Source != DataDirectorySource.Default;

    public string DatabaseFile => Path.Combine(DataDirectory, "ninepins.db");

    /// <summary>
    /// created PDFs, opened from here in the PDF program of the PC; created when the first one is saved
    /// </summary>
    public string DocumentDirectory => Path.Combine(DataDirectory, "documents");

    /// <summary>
    /// preferences of this PC (ADR-0024)
    /// </summary>
    public string SettingsFile => Path.Combine(DataDirectory, "settings.json");

    public string LogDirectory => Path.Combine(DataDirectory, "logs");

    /// <summary>
    /// decides where the data is stored: the environment variable wins over the portable file, which
    /// wins over the per-user folder
    /// </summary>
    /// <param name="programDirectory">folder of the executable</param>
    /// <param name="dataDirectoryVariable">value of <see cref="DataDirectoryVariable"/>; null or blank if not set</param>
    /// <param name="localApplicationData">per-user folder for application data</param>
    public static AppPaths Detect(string programDirectory, string? dataDirectoryVariable, string localApplicationData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(programDirectory);
        ArgumentNullException.ThrowIfNull(localApplicationData);

        // the portable packages have the program in app/ and the file next to it (ADR-0025)
        var program = new DirectoryInfo(programDirectory);
        var portable = new[] { program, program.Parent }
            .FirstOrDefault(directory => directory is not null && File.Exists(Path.Combine(directory.FullName, PortableFileName)));

        if (!string.IsNullOrWhiteSpace(dataDirectoryVariable))
        {
            // not relative to app/, which is deleted by an update
            return new AppPaths(
                Path.GetFullPath(dataDirectoryVariable.Trim(), (portable ?? program).FullName),
                DataDirectorySource.EnvironmentVariable);
        }

        return portable is null
            ? new AppPaths(Path.Combine(localApplicationData, AppFolderName))
            : new AppPaths(Path.Combine(portable.FullName, PortableFolderName), DataDirectorySource.PortableFile);
    }

    /// <summary>
    /// creates the data and the log folder and checks that the data folder can be written to; the app
    /// must not start without them
    /// </summary>
    /// <exception cref="IOException">a folder cannot be created or written to (also
    /// <see cref="UnauthorizedAccessException"/> and others, depending on the cause)</exception>
    public void CreateDirectories()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(LogDirectory);

        // an existing folder on a read-only medium is only noticed when writing
        var probeFile = Path.Combine(DataDirectory, $".write-test-{Guid.NewGuid():N}");
        using (new FileStream(probeFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
        {
        }
    }
}
