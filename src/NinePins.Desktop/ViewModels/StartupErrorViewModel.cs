using CommunityToolkit.Mvvm.Input;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// shown instead of the main window if the app cannot start, e.g. because the database cannot be
/// upgraded or the data folder cannot be created; the details are only in the log files
/// </summary>
public partial class StartupErrorViewModel : ViewModelBase
{
    public const string DatabaseFailedKey = "StartupErrorWindow.DatabaseFailed";
    public const string UnknownSchemaVersionKey = "StartupErrorWindow.UnknownSchemaVersion";

    /// <summary>
    /// the data folder cannot be created or written to, so there are no log files either (ADR-0019)
    /// </summary>
    public const string DataDirectoryFailedKey = "StartupErrorWindow.DataDirectoryFailed";

    private const string PortableHintKeyPrefix = "StartupErrorWindow.PortableHint";

    private readonly Action _close;

    /// <summary>
    /// for the designer only (Design.DataContext)
    /// </summary>
    public StartupErrorViewModel() : this(DatabaseFailedKey, new AppPaths("data"), () => { }) { }

    /// <param name="messageKey">resource key of the message</param>
    /// <param name="paths">the folders are shown, so the person looking after the PC finds the cause</param>
    /// <param name="close">ends the app</param>
    public StartupErrorViewModel(string messageKey, AppPaths paths, Action close)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageKey);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(close);

        MessageKey = messageKey;
        DataDirectory = paths.DataDirectory;
        LogDirectory = paths.LogDirectory;
        DataDirectorySource = paths.Source;
        _close = close;
    }

    public string MessageKey { get; }

    /// <summary>
    /// the message; it names the data folder if that is the cause
    /// </summary>
    public ILocalizable Message => new Localized(MessageKey, DataDirectory);

    public string DataDirectory { get; }

    public string LogDirectory { get; }

    public DataDirectorySource DataDirectorySource { get; }

    /// <summary>
    /// false if the data folder is the cause: the log files would be inside it
    /// </summary>
    public bool HasLogFiles => MessageKey != DataDirectoryFailedKey;

    /// <summary>
    /// tells why the data folder is not the per-user folder; null unless the data folder is the
    /// cause and the portable mode is on
    /// </summary>
    public ILocalizable? PortableHint => !HasLogFiles && DataDirectorySource != DataDirectorySource.Default
        ? new Localized($"{PortableHintKeyPrefix}.{DataDirectorySource}")
        : null;

    [RelayCommand]
    private void Close() => _close();
}
