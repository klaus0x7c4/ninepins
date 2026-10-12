using CommunityToolkit.Mvvm.Input;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// shown instead of the main window if the app cannot start, e.g. because the database cannot be
/// upgraded; the details are only in the log files
/// </summary>
public partial class StartupErrorViewModel : ViewModelBase
{
    public const string DatabaseFailedKey = "StartupErrorWindow.DatabaseFailed";
    public const string UnknownSchemaVersionKey = "StartupErrorWindow.UnknownSchemaVersion";

    private readonly Action _close;

    /// <summary>
    /// for the designer only (Design.DataContext)
    /// </summary>
    public StartupErrorViewModel() : this(DatabaseFailedKey, "logs", () => { }) { }

    /// <param name="messageKey">resource key of the message</param>
    /// <param name="logDirectory">shown, so the person looking after the PC finds the details</param>
    /// <param name="close">ends the app</param>
    public StartupErrorViewModel(string messageKey, string logDirectory, Action close)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(messageKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);
        ArgumentNullException.ThrowIfNull(close);

        MessageKey = messageKey;
        LogDirectory = logDirectory;
        _close = close;
    }

    public string MessageKey { get; }

    public string LogDirectory { get; }

    [RelayCommand]
    private void Close() => _close();
}
