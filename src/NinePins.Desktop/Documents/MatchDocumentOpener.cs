using Microsoft.Extensions.Logging;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;
using OfficeIMO;
using OfficeIMO.Printing;

namespace NinePins.Desktop.Documents;

/// <summary>
/// creates a document of a stored match report as PDF and prints it or opens it in the PDF program of the PC, where it
/// can be printed and saved; a failure is shown to the user
/// </summary>
public sealed class MatchDocumentOpener
{
    // the PDF program takes a while to start and does not tell when it is ready
    private static readonly TimeSpan OpeningTime = TimeSpan.FromSeconds(3);

    // much longer than printing takes on a slow PC
    private static readonly TimeSpan MaxClosingDelay = TimeSpan.FromMinutes(1);

    private static int _isPrepared;

    // the documents being sent to a printer; only used on the UI thread
    private readonly List<Task> _printing = [];

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly ILauncherService _launcher;
    private readonly IPrintService _printers;
    private readonly AppPaths _paths;
    private readonly TimeProvider _time;
    private readonly ILogger<MatchDocumentOpener> _log;

    public MatchDocumentOpener(Database database, IDialogService dialogs, ILauncherService launcher, IPrintService printers,
        AppPaths paths, TimeProvider time, ILogger<MatchDocumentOpener> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(printers);
        ArgumentNullException.ThrowIfNull(paths);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _dialogs = dialogs;
        _launcher = launcher;
        _printers = printers;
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
            file = await Task.Run(() => Read(reportId, report => document.SavePdf(report, _paths.DocumentDirectory)));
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

    /// <summary>
    /// asks for the printer and prints the document without another program, or opens it as PDF if the user prefers that
    /// </summary>
    /// <param name="heading">heading of the dialog</param>
    /// <param name="showStatus">shows the progress to the user; called with null at the end</param>
    /// <param name="asksCopies">the user can choose the number of copies; otherwise one</param>
    public async Task PrintAsync(
        MatchDocument document, Guid reportId, ILocalizable heading, Action<ILocalizable?> showStatus, bool asksCopies = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(showStatus);

        var choice = await _dialogs.ShowAsync(new PrintViewModel(heading, await GetPrintersAsync(), asksCopies));
        if (choice is null)
        {
            return;
        }
        if (choice.PrinterName is not { } printer)
        {
            await OpenAsync(document, reportId, showStatus);
            return;
        }

        showStatus(new Localized("Common.Printing"));
        PrinterException? error = null;
        try
        {
            var sending = Task.Run(() => SendAsync(document, reportId, printer, choice.Copies));
            _printing.RemoveAll(task => task.IsCompleted);
            _printing.Add(sending);
            await sending;
            // the printer takes a while: without the message the user might print again
            showStatus(new Localized("Common.PrintSent"));
            await Task.Delay(OpeningTime, _time);
        }
        catch (PrinterException exception)
        {
            _log.LogWarning(exception, "{Document} of match report {Id} not printed: {Reason}",
                document.GetType().Name, reportId, exception.Reason);
            error = exception;
        }
        finally
        {
            showStatus(null);
        }

        if (error is not null)
        {
            var message = error.Reason == PrinterFailureReason.DeliveryUncertain ? "Common.PrintUncertain" : "Common.PrintFailed";
            await _dialogs.ShowAsync(new MessageBoxViewModel(
                MessageBoxKind.Warning, new Localized("Common.PrintFailedTitle"), new Localized(message), [MessageBoxButton.Ok()])
            {
                Details = error.Message,
            });
        }
    }

    /// <summary>
    /// waits until the documents being printed are sent to the printer; called before the app is closed, which would
    /// end the printing without a message
    /// </summary>
    /// <returns>false if printing failed: the app has to stay open to show the message</returns>
    public async Task<bool> WaitForPrintingAsync()
    {
        while (_printing.Where(task => !task.IsCompleted).ToArray() is { Length: > 0 } running)
        {
            var printing = Task.WhenAll(running);
            await printing.WaitAsync(MaxClosingDelay, _time)
                .ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
            if (!printing.IsCompleted)
            {
                // shortcut: closes without a message, ask the user if printing really takes that long somewhere
                _log.LogWarning("Closing although {Count} documents are still being printed", running.Length);
                return true;
            }
            if (!printing.IsCompletedSuccessfully)
            {
                return false;
            }
        }
        return true;
    }

    private async Task<IReadOnlyList<PrinterInfo>> GetPrintersAsync()
    {
        try
        {
            var printers = await Task.Run(() => _printers.GetPrintersAsync());
            // without the ones that write a file, e.g. Microsoft Print to PDF: the dialog offers the PDF itself
            return [.. printers.Where(printer => !printer.RequiresOutputFile)];
        }
        catch (PrinterException exception)
        {
            // the dialog says that there is no printer and offers the PDF
            _log.LogWarning(exception, "Printers not found: {Reason}", exception.Reason);
            return [];
        }
    }

    private async Task SendAsync(MatchDocument document, Guid reportId, string printer, int copies)
    {
        // from memory: the saved PDF may be open in the PDF program and locked
        var (pdf, title) = Read(reportId, report => (document.CreatePdf(report), document.CreatePdfOptions(report).Properties?.Title));
        using var stream = new MemoryStream(pdf);
        var request = PrintRequest.FromStream(stream, printer);
        // the templates are A4 with margins of their own
        request.Layout.PaperSize = OfficePageSizes.A4;
        request.Layout.Margin = OfficeLength.Millimeters(0);
        request.Layout.ScaleMode = PrintScaleMode.ActualSize;
        request.Delivery.DocumentName = title;
        request.Delivery.Copies = copies;
        // the slips of the tally sheet are cut out, so a second page must not be on the back
        request.Delivery.Duplex = PrintDuplex.SingleSided;

        var submission = (await _printers.PrintAsync(request)).Submission;
        _log.LogInformation("{Document} of match report {Id} printed: {Copies} copies as {Format}, ignored settings: {Ignored}",
            document.GetType().Name, reportId, copies, submission.DeliveryFormat, submission.IgnoredSettings.Select(setting => setting.Kind));
    }

    private T Read<T>(Guid reportId, Func<MatchReport, T> read)
    {
        using var session = _database.OpenSession();
        return read(session.Get<MatchReport>(reportId)
            ?? throw new InvalidOperationException($"Match report {reportId} not found"));
    }
}
