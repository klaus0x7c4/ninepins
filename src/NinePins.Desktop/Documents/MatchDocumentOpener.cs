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
    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly ILauncherService _launcher;
    private readonly AppPaths _paths;
    private readonly ILogger<MatchDocumentOpener> _log;

    public MatchDocumentOpener(Database database, IDialogService dialogs, ILauncherService launcher, AppPaths paths,
        ILogger<MatchDocumentOpener> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _dialogs = dialogs;
        _launcher = launcher;
        _paths = paths;
        _log = log;
    }

    public async Task OpenAsync(MatchDocument document, Guid reportId)
    {
        ArgumentNullException.ThrowIfNull(document);

        var documentType = document.GetType().Name;
        string file;
        try
        {
            // the first PDF takes about two seconds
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
            await ShowFailedAsync(new Localized("Common.PdfNotWritten"));
            return;
        }

        _log.LogInformation("{Document} of match report {Id} created", documentType, reportId);
        if (!await _launcher.OpenFileAsync(file))
        {
            await ShowFailedAsync(new Localized("Common.PdfNotOpened", file));
        }
    }

    private Task ShowFailedAsync(ILocalizable text) => _dialogs.ShowAsync(new MessageBoxViewModel(
        MessageBoxKind.Warning, new Localized("Common.PdfFailedTitle"), text, [MessageBoxButton.Ok()]));
}
