using System.Globalization;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// global handler for exceptions nobody else handled (Q75): logs them and shows a localized error
/// message with the version (ADR-0018) and the exception details, which can be copied
/// </summary>
public sealed class UnexpectedErrorHandler
{
    private static readonly ILocalizable Title = new Localized("ErrorMessageBox.Title");
    private static readonly ILocalizable Text = new Localized("ErrorMessageBox.Text");

    private readonly IDialogService _dialogs;
    private readonly AppVersion _version;
    private readonly SupportInfo _supportInfo;
    private readonly TimeProvider _time;
    private readonly ILogger<UnexpectedErrorHandler> _log;
    private bool _isShowing;

    public UnexpectedErrorHandler(
        IDialogService dialogs,
        AppVersion version,
        SupportInfo supportInfo,
        TimeProvider time,
        ILogger<UnexpectedErrorHandler> log)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(supportInfo);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _dialogs = dialogs;
        _version = version;
        _supportInfo = supportInfo;
        _time = time;
        _log = log;
    }

    /// <summary>
    /// logs <paramref name="exception"/> and shows it to the user
    /// </summary>
    public Task HandleAsync(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        _log.LogError(exception, "Unexpected exception");
        return ShowAsync(exception);
    }

    /// <summary>
    /// shows <paramref name="exception"/> to the user, for exceptions that are already logged; while an
    /// error message is open, further errors are only logged, so a repeating error cannot flood the screen
    /// </summary>
    public async Task ShowAsync(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (_isShowing)
        {
            return;
        }

        _isShowing = true;
        try
        {
            await _dialogs.ShowAsync(CreateMessageBox(exception));
        }
        catch (Exception ex)
        {
            // the handler must never throw itself, it would be called again for its own exception
            _log.LogError(ex, "Cannot show the error message");
        }
        finally
        {
            _isShowing = false;
        }
    }

    internal MessageBoxViewModel CreateMessageBox(Exception exception)
    {
        var now = _time.GetLocalNow();
        return new MessageBoxViewModel(MessageBoxKind.Error, Title, Text, [MessageBoxButton.Ok()])
        {
            // regional format for the user, ISO format in the details for the developer
            Footnote = $"{_version.DisplayText} · {now.ToString("g", CultureInfo.CurrentCulture)}",
            Details = string.Join(
                Environment.NewLine,
                _supportInfo.GetText(),
                string.Create(CultureInfo.InvariantCulture, $"Time: {now:yyyy-MM-dd HH:mm:ss zzz}"),
                string.Empty,
                exception.ToString()),
        };
    }
}
