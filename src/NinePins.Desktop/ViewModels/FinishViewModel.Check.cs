using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the check of the report in the area "Finish" (Q61, Q65), finishing it (Q90), reopening a finished report and
/// deleting a report in progress (Q69)
/// </summary>
/// <remarks>
/// finishing: input of any area that is not stored and missing data prevent it, the message offers <i>Go to the
/// first one</i>; if only the end time is missing, the current time is offered (Q87); warnings only have to be
/// confirmed (<i>Check again</i> / <i>Finish anyway</i>). Afterwards the report is read-only and shows the result
/// and <i>Reopen</i>.
/// </remarks>
public sealed partial class FinishViewModel
{
    private static readonly ILocalizable CannotFinishTitle = new Localized("FinishView.CannotFinishTitle");

    // "host – guest" and the date of the shown report, for the question before deleting it
    private string _teams = string.Empty;
    private ILocalizable _dateText = new NotLocalized(string.Empty);

    /// <summary>
    /// a click on an entry of the check: the page shows the area
    /// </summary>
    public event EventHandler<MatchReportArea>? AreaRequested;

    /// <summary>
    /// "Enter reason" when aborting: the view puts the cursor into the remarks
    /// </summary>
    public event EventHandler? RemarksFocusRequested;

    /// <summary>
    /// the report was deleted: the page is left
    /// </summary>
    public event EventHandler? Deleted;

    /// <summary>
    /// the areas with input that is not stored, set by the page; finishing is not possible with such input
    /// </summary>
    public Func<IReadOnlyList<MatchReportArea>> GetAreasWithPendingInput { get; set; } = () => [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsInProgress), nameof(IsFinished), nameof(IsAborted), nameof(StateBanner))]
    public partial MatchReportState State { get; private set; } = MatchReportState.InProgress;

    public bool IsInProgress => State == MatchReportState.InProgress;

    public bool IsFinished => State == MatchReportState.Finished;

    /// <summary>
    /// the match was abandoned (Q94): read-only, the score at the abort, <i>Reopen</i>
    /// </summary>
    public bool IsAborted => State == MatchReportState.Aborted;

    /// <summary>
    /// banner above the areas of a finished or aborted report: read-only, reopen to change; null in progress
    /// </summary>
    public ILocalizable? StateBanner => State switch
    {
        MatchReportState.Finished => new Localized("MatchReportView.FinishedBanner"),
        MatchReportState.Aborted => new Localized("MatchReportView.AbortedBanner"),
        _ => null,
    };

    /// <summary>
    /// aborted: the score at the abort, e.g. "3 : 1" match points or the pins (Q94)
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? AbortedScore { get; private set; }

    /// <summary>
    /// aborted: e.g. "12 of 32 lanes entered"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? AbortedProgress { get; private set; }

    /// <summary>
    /// only a report in progress may be deleted (Q69)
    /// </summary>
    [ObservableProperty]
    public partial bool IsDeletable { get; private set; }

    /// <summary>
    /// what is missing to finish the report (Q61)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrors), nameof(IsReady), nameof(Badge))]
    public partial IReadOnlyList<FinishIssue> Errors { get; private set; } = [];

    public bool HasErrors => Errors.Count > 0;

    /// <summary>
    /// nothing is missing: the report can be finished
    /// </summary>
    public bool IsReady => !HasErrors;

    /// <summary>
    /// unusual values that have to be confirmed when finishing (Q65, Q90)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarnings))]
    public partial IReadOnlyList<FinishIssue> Warnings { get; private set; } = [];

    public bool HasWarnings => Warnings.Count > 0;

    /// <summary>
    /// badge of the area while in progress: "n open" or "ready"
    /// </summary>
    public ILocalizable Badge => HasErrors
        ? new LocalizedPlural("GameDataView.MissingCount", Errors.Count)
        : new Localized("FinishView.Ready");

    // the stored result of a finished report (Q52)

    [ObservableProperty]
    public partial ILocalizable? FinalScore { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? SetPoints { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? TablePoints { get; private set; }

    /// <summary>
    /// a draw decided by Sudden Victory: "25 : 22" (Q117, Q118)
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? SuddenVictory { get; private set; }

    /// <summary>
    /// "Winner by set points: …" of a match with Sudden Victory, instead of the table points (Q129)
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Winner { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? Pins { get; private set; }

    /// <summary>
    /// how often the report was reopened after it was finished; null if never
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Reopened { get; private set; }

    /// <summary>
    /// shows the area of the entry
    /// </summary>
    [RelayCommand]
    private void GoToIssue(FinishIssue issue)
    {
        ArgumentNullException.ThrowIfNull(issue);
        AreaRequested?.Invoke(this, issue.Area);
    }

    [RelayCommand]
    private async Task FinishAsync()
    {
        var pending = GetAreasWithPendingInput();
        if (pending.Count > 0)
        {
            await ShowMissingAsync(CannotFinishTitle, "FinishView.CannotFinishText", [.. pending.Select(PendingInputIssue)]);
            return;
        }

        IReadOnlyList<ValidationError> missing;
        IReadOnlyList<FinishIssue> errors;
        IReadOnlyList<FinishIssue> warnings;
        using (var session = Database.OpenSession())
        {
            var report = LoadReport(session);
            missing = report.GetFinishErrors();
            (errors, warnings) = FindIssues(report, _time.GetLocalToday());
        }

        if (missing is [ValidationError.EndTimeRequired])
        {
            await OfferEndTimeAsync();
            return;
        }
        if (errors.Count > 0)
        {
            await ShowMissingAsync(CannotFinishTitle, "FinishView.CannotFinishText", errors);
            return;
        }

        var finish = new MessageBoxButton(new Localized(warnings.Count > 0 ? "FinishView.FinishAnyway" : "FinishView.Finish"))
        {
            IsDefault = true,
        };
        var cancel = new MessageBoxButton(new Localized(warnings.Count > 0 ? "FinishView.CheckAgain" : "Common.Cancel"))
        {
            IsCancel = true,
        };
        var message = warnings.Count > 0
            ? new MessageBoxViewModel(MessageBoxKind.Question, new Localized("FinishView.FinishWithWarningsTitle"),
                List("FinishView.FinishWithWarningsText", warnings), [cancel, finish])
            : new MessageBoxViewModel(MessageBoxKind.Question, new Localized("FinishView.FinishTitle"),
                new Localized("FinishView.FinishQuestion"), [cancel, finish]);
        if (await _dialogs.ShowAsync(message) == finish)
        {
            await ChangeStateAsync("finished", CannotFinishTitle, report => report.Finish());
        }
    }

    /// <summary>
    /// creates the match report as PDF from the stored report and opens it in the PDF program of the PC, where it
    /// can be printed and saved
    /// </summary>
    [RelayCommand]
    private async Task OpenPdfAsync()
    {
        string file;
        try
        {
            // the first PDF takes about two seconds
            file = await Task.Run(() =>
            {
                using var session = Database.OpenSession();
                return _document.SavePdf(LoadReport(session), _paths.DocumentDirectory);
            });
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // only the type: the message contains the file name with the teams
            _log.LogWarning("PDF of match report {Id} not written: {Error}", ReportId, exception.GetType().Name);
            await ShowPdfFailedAsync(new Localized("FinishView.PdfNotWritten"));
            return;
        }

        _log.LogInformation("PDF of match report {Id} created", ReportId);
        if (!await _launcher.OpenFileAsync(file))
        {
            await ShowPdfFailedAsync(new Localized("FinishView.PdfNotOpened", file));
        }
    }

    private Task ShowPdfFailedAsync(ILocalizable text) => _dialogs.ShowAsync(new MessageBoxViewModel(
        MessageBoxKind.Warning, new Localized("FinishView.PdfFailedTitle"), text, [MessageBoxButton.Ok()]));

    [RelayCommand]
    private async Task ReopenAsync()
    {
        var reopen = new MessageBoxButton(new Localized("FinishView.Reopen")) { IsDefault = true };
        var question = new MessageBoxViewModel(
            MessageBoxKind.Question,
            new Localized("FinishView.ReopenTitle"),
            new Localized(IsAborted ? "FinishView.ReopenAbortedQuestion" : "FinishView.ReopenQuestion"),
            [new MessageBoxButton(new Localized("Common.Cancel")) { IsCancel = true }, reopen]);
        if (await _dialogs.ShowAsync(question) == reopen)
        {
            await ChangeStateAsync("reopened", new Localized("FinishView.CannotReopenTitle"), report => report.Reopen());
        }
    }

    /// <summary>
    /// records that the match was abandoned (Q94) after a confirmation; if the remarks are empty, the question
    /// suggests entering the reason there first (not required). Input that is not stored prevents it.
    /// </summary>
    [RelayCommand]
    private async Task AbortAsync()
    {
        var pending = GetAreasWithPendingInput();
        if (pending.Count > 0)
        {
            await ShowMissingAsync(new Localized("FinishView.CannotAbortTitle"), "FinishView.PendingInputText",
                [.. pending.Select(PendingInputIssue)]);
            return;
        }

        bool hasRemarks;
        using (var session = Database.OpenSession())
        {
            hasRemarks =!string.IsNullOrWhiteSpace(LoadReport(session).Remarks);
        }

        var abort = new MessageBoxButton(new Localized("FinishView.Abort")) { IsDestructive = true };
        var enterReason = new MessageBoxButton(new Localized("FinishView.EnterReason")) { IsDefault = true };
        var continuePlaying = new MessageBoxButton(new Localized("FinishView.ContinuePlaying")) { IsCancel = true, IsDefault = hasRemarks };
        var message = new LocalizedLines();
        message.Add("FinishView.AbortQuestion");
        if (!hasRemarks)
        {
            message.Add("FinishView.AbortWithoutReason");
        }
        var question = new MessageBoxViewModel(
            MessageBoxKind.Question,
            new Localized("FinishView.AbortTitle"),
            message,
            hasRemarks ? [continuePlaying, abort] : [continuePlaying, enterReason, abort]);

        var answer = await _dialogs.ShowAsync(question);
        if (answer == abort)
        {
            await ChangeStateAsync("aborted", new Localized("FinishView.CannotAbortTitle"), report => report.Abort());
        }
        else if (answer == enterReason)
        {
            AreaRequested?.Invoke(this, MatchReportArea.Finish);
            RemarksFocusRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// deletes the report in progress after a confirmation that it cannot be undone (Q69)
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync()
    {
        var question = new DeleteMatchReportMessageBox(_teams, _dateText);
        if (await _dialogs.ShowAsync(question.ViewModel) != question.Delete)
        {
            return;
        }

        if (!MatchReportsViewModel.TryDelete(Database, ReportId))
        {
            return;
        }
        _log.LogInformation("Match report {Id} deleted", ReportId);
        Deleted?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// only the end time is missing: offers the current time as end time and finishing (Q87, Q90)
    /// </summary>
    private async Task OfferEndTimeAsync()
    {
        var now = TimeOnly.FromDateTime(_time.GetLocalNow().DateTime);
        var endTime = new TimeOnly(now.Hour, now.Minute);
        var enter = new MessageBoxButton(new Localized("FinishView.EnterEndTime", TimeInput.Format(endTime))) { IsDefault = true };
        var question = new MessageBoxViewModel(
            MessageBoxKind.Question,
            new Localized("FinishView.EndTimeMissingTitle"),
            new Localized("FinishView.EndTimeMissingQuestion", TimeInput.Format(endTime)),
            [new MessageBoxButton(new Localized("Common.Cancel")) { IsCancel = true }, enter]);
        if (await _dialogs.ShowAsync(question) != enter)
        {
            return;
        }

        Change((_, report) => report.EndTime = endTime,
            () => _log.LogInformation("End time of match report {Id} entered when finishing", ReportId));
        // check again: the end time may cause a warning, e.g. a short duration
        await FinishAsync();
    }

    /// <summary>
    /// lists what is missing or not stored and offers to show the area of the first entry
    /// </summary>
    private async Task ShowMissingAsync(ILocalizable title, string textKey, IReadOnlyList<FinishIssue> errors)
    {
        var goToFirst = new MessageBoxButton(new Localized("FinishView.GoToFirst")) { IsDefault = true };
        var message = new MessageBoxViewModel(
            MessageBoxKind.Warning,
            title,
            List(textKey, errors),
            [new MessageBoxButton(new Localized("Common.Close")) { IsCancel = true }, goToFirst]);
        if (await _dialogs.ShowAsync(message) == goToFirst)
        {
            AreaRequested?.Invoke(this, errors[0].Area);
        }
    }

    private static FinishIssue PendingInputIssue(MatchReportArea area) =>
        new(new Localized("FinishView.PendingInput", new Localized($"MatchReportView.Area{area}")), area, true);

    /// <summary>
    /// finishes, aborts or reopens the stored report and shows it again
    /// </summary>
    /// <param name="errorTitle">title of the message box if the domain rejects the change</param>
    private async Task ChangeStateAsync(string change, ILocalizable errorTitle, Action<MatchReport> apply)
    {
        try
        {
            Change((_, report) => apply(report), () => _log.LogInformation("Match report {Id} {Change}", ReportId, change));
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Match report {Id} not {Change}: {Error}", ReportId, change, exception.Error);
            await _dialogs.ShowAsync(new MessageBoxViewModel(
                MessageBoxKind.Warning, errorTitle, exception.ToLocalizable(), [MessageBoxButton.Ok()]));
            // e.g. changed on another page meanwhile: the stored state is shown again
            Reload();
        }
    }

    /// <summary>
    /// the check and the stored result of <paramref name="report"/>; called by <see cref="Show"/>
    /// </summary>
    private void ShowCheck(MatchReport report)
    {
        _teams = $"{report.HostTeam.TeamName} – {report.GuestTeam.TeamName}";
        _dateText = new Localized("MatchReportView.DateValue", report.Date);
        State = report.State;
        IsDeletable = report.IsDeletable;
        var (errors, warnings) = report.State == MatchReportState.InProgress ? FindIssues(report, _time.GetLocalToday()) : ([], []);
        Errors = [.. errors.Select(issue => issue with { GoToCommand = GoToIssueCommand })];
        Warnings = [.. warnings.Select(issue => issue with { GoToCommand = GoToIssueCommand })];

        FinalScore = report is { HostMatchPoints: { } hostPoints, GuestMatchPoints: { } guestPoints }
            ? new Localized("MatchReportsView.MatchPointsResult", hostPoints, guestPoints)
            : null;
        SetPoints = report is { HostSetPoints: { } hostSetPoints, GuestSetPoints: { } guestSetPoints }
            ? new Localized("MatchReportsView.MatchPointsResult", hostSetPoints, guestSetPoints)
            : null;
        // reports finished before Q129 can have stored table points in spite of the Sudden Victory
        TablePoints = report is { SuddenVictory: false, HostTablePoints: { } hostTablePoints, GuestTablePoints: { } guestTablePoints }
            ? new Localized("FinishView.TablePointsValue", hostTablePoints, guestTablePoints)
            : null;
        Pins = report is { HostTotalPins: { } hostPins, GuestTotalPins: { } guestPins }
            ? new Localized("MatchReportsView.PinsResult", hostPins, guestPins)
            : null;
        SuddenVictory = report is { IsFinished: true, SuddenVictoryWinner: not null, SuddenVictoryPins: { } pins }
            ? new Localized("FinishView.SuddenVictoryValue", pins.Host, pins.Guest)
            : null;
        Winner = report.IsFinished ? ScoreBarViewModel.WinnerText(report, report.Score()) : null;
        Reopened = report.ReopenCount > 0 ? new Localized("FinishView.ReopenedValue", report.ReopenCount) : null;

        AbortedScore = null;
        AbortedProgress = null;
        if (report.IsAborted)
        {
            // no result is stored (Q94): the score at the abort
            var score = report.Score();
            AbortedScore = score.Host.SetPoints is not null
                ? new Localized("MatchReportsView.MatchPointsResult",
                    score.IsComplete ? score.Host.MatchPoints : score.Host.DuelMatchPoints,
                    score.IsComplete ? score.Guest.MatchPoints : score.Guest.DuelMatchPoints)
                : null;
            SetPoints = score.Host.SetPoints is { } hostSetPointsAtAbort
                ? new Localized("MatchReportsView.MatchPointsResult", hostSetPointsAtAbort, score.Guest.SetPoints)
                : null;
            Pins = new Localized("MatchReportsView.PinsResult", score.Host.Totals.TotalPins, score.Guest.Totals.TotalPins);
            var (entered, total) = report.LaneProgress();
            AbortedProgress = new Localized($"FinishView.LanesEntered.{report.GameSystem}", entered, total);
        }
    }

    /// <summary>
    /// what is missing (Q61) and the warnings (Q65), each with the area to show
    /// </summary>
    private static (IReadOnlyList<FinishIssue> Errors, IReadOnlyList<FinishIssue> Warnings) FindIssues(MatchReport report, DateOnly today)
    {
        var errors = report.GetFinishErrors()
            .Select(error => new FinishIssue(error.ToLocalizable(), AreaOf(error), true))
            .ToList();
        var warnings = MatchReportWarnings.Find(report, today)
            .Select(warning => new FinishIssue(WarningText(warning, report.GameSystem), AreaOf(warning), false))
            .ToList();
        return (errors, warnings);
    }

    private static MatchReportArea AreaOf(ValidationError error) => error switch
    {
        ValidationError.ResultsIncomplete or ValidationError.SuddenVictoryRequired => MatchReportArea.Results,
        ValidationError.StartTimeRequired or ValidationError.EndTimeRequired => MatchReportArea.Game,
        _ => MatchReportArea.Finish,
    };

    private static MatchReportArea AreaOf(MatchReportWarning warning) => warning switch
    {
        { Lane: not null } or { Code: WarningCode.SuddenVictoryNotNeeded or WarningCode.SuddenVictoryPinsTooHigh }
            => MatchReportArea.Results,
        { Code: WarningCode.PlayingRightMissing or WarningCode.TooManySubstitutions } => MatchReportArea.LineUp,
        _ => MatchReportArea.Game,
    };

    /// <summary>
    /// the warning text with the position and lane it belongs to, e.g. "Host 2, 3. Satz: …"
    /// </summary>
    private static ILocalizable WarningText(MatchReportWarning warning, GameSystem system)
    {
        var text = new Localized($"{nameof(WarningCode)}.{warning.Code}", [.. warning.Arguments]);
        var location = new List<ILocalizable>();
        if (warning.Side is { } side)
        {
            var sideText = new Localized($"MatchReportView.{side}");
            location.Add(warning.Position is { } position ? new Localized("ResultsView.SideTag", sideText, position) : sideText);
        }
        if (warning.Lane is { } lane)
        {
            location.Add(new Localized($"ResultsView.Lane.{system}", lane));
        }
        return location.Count == 0 ? text : new LocalizedJoin(": ", [new LocalizedJoin(", ", location), text]);
    }

    /// <summary>
    /// the text followed by the entries as bullets
    /// </summary>
    private static LocalizedLines List(string key, IEnumerable<FinishIssue> issues)
    {
        var lines = new LocalizedLines();
        lines.Add(key);
        foreach (var issue in issues)
        {
            lines.Add(new LocalizedJoin(string.Empty, [new NotLocalized("• "), issue.Text]));
        }
        return lines;
    }
}
