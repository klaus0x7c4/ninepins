using Microsoft.Extensions.Logging;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;

namespace NinePins.Desktop.Documents;

/// <summary>
/// creates a document of a stored match report as PDF and opens it in the PDF program of the PC, where it can be
/// printed and saved; a failure is shown to the user
/// </summary>
public sealed class MatchDocumentOpener
{
    // the PDF program takes a while to start and does not tell when it is ready
    private static readonly TimeSpan OpeningTime = TimeSpan.FromSeconds(3);

    private static int _isPrepared;

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly ILauncherService _launcher;
    private readonly AppPaths _paths;
    private readonly TimeProvider _time;
    private readonly ILogger<MatchDocumentOpener> _log;

    public MatchDocumentOpener(Database database, IDialogService dialogs, ILauncherService launcher, AppPaths paths,
        TimeProvider time, ILogger<MatchDocumentOpener> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _dialogs = dialogs;
        _launcher = launcher;
        _paths = paths;
        _time = time;
        _log = log;
    }

    /// <summary>
    /// loads what the documents need in the background, once per start of the app: on a slow PC the first PDF
    /// would take several seconds
    /// </summary>
    public void Prepare()
    {
        if (Interlocked.Exchange(ref _isPrepared, 1) != 0)
        {
            return;
        }

        // a thread of its own for the low priority, the input of the user comes first
        new Thread(() =>
        {
            try
            {
                MatchDocument.RenderEmptyTemplate();
                _log.LogInformation("Creating documents prepared");
            }
            catch (Exception exception)
            {
                // nothing is lost: the first document only takes longer, and its own errors are shown
                _log.LogWarning(exception, "Creating documents not prepared");
            }
        })
        {
            IsBackground = true,
            Name = "Prepare documents",
            Priority = ThreadPriority.BelowNormal,
        }.Start();
    }

    /// <param name="showStatus">shows the progress to the user; called with null at the end</param>
    public async Task OpenAsync(MatchDocument document, Guid reportId, Action<ILocalizable?> showStatus)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(showStatus);

        showStatus(new Localized("Common.PdfCreating"));
        ILocalizable? error;
        try
        {
            error = await CreateAndOpenAsync(document, reportId);
            if (error is null)
            {
                // the button stays disabled: a second click would replace the file the PDF program is opening
                showStatus(new Localized("Common.PdfOpening"));
                await Task.Delay(OpeningTime, _time);
            }
        }
        finally
        {
            showStatus(null);
        }

        if (error is not null)
        {
            await _dialogs.ShowAsync(new MessageBoxViewModel(
                MessageBoxKind.Warning, new Localized("Common.PdfFailedTitle"), error, [MessageBoxButton.Ok()]));
        }
    }

    /// <returns>null if the PDF was opened, otherwise the message for the user</returns>
    private async Task<ILocalizable?> CreateAndOpenAsync(MatchDocument document, Guid reportId)
    {
        var documentType = document.GetType().Name;
        string file;
        try
        {
            // the first PDF takes several seconds on a slow PC
            file = await Task.Run(() =>
            {
                using var session = _database.OpenSession();
                var report = session.Get<MatchReport>(reportId)
                    ?? throw new InvalidOperationException($"Match report {reportId} not found");
                return document.SavePdf(report, _paths.DocumentDirectory);
            });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // only the type: the message contains the file name with the teams
            _log.LogWarning("{Document} of match report {Id} not written: {Error}", documentType, reportId, exception.GetType().Name);
            return new Localized("Common.PdfNotWritten");
        }

        _log.LogInformation("{Document} of match report {Id} created", documentType, reportId);
        return await _launcher.OpenFileAsync(file) ? null : new Localized("Common.PdfNotOpened", file);
    }
}
