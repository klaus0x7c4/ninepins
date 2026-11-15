namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// why the application data is stored where it is (ADR-0019)
/// </summary>
public enum DataDirectorySource
{
    /// <summary>
    /// the per-user folder &lt;LocalApplicationData&gt;/NinePins
    /// </summary>
    Default,

    /// <summary>
    /// portable mode: a file portable.txt is next to the executable
    /// </summary>
    PortableFile,

    /// <summary>
    /// portable mode: the environment variable NINEPINS_DATA_DIR names the folder
    /// </summary>
    EnvironmentVariable,
}
