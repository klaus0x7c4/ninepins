using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// page of a match report (ADR-0020) with the score bar and its numbered areas "Game", "Line-up", "Results" and
/// "Finish"; the title shows the teams, e.g. "Match report: KSV I – SG II". A change in one area updates the score
/// and the other areas.
/// </summary>
/// <remarks>
/// finishing, reopening and deleting the report are done in the area "Finish"; a finished report is read-only in
/// every area
/// </remarks>
public sealed partial class MatchReportViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("MatchReportView.Title");

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly NavigationService _navigation;
    private readonly MatchReportNotifier _notifier;
    private readonly ILiveScoreWindows _liveScoreWindows;
    private readonly MatchDocumentOpener _opener;
    // in the order of the tabs
    private readonly IReadOnlyList<MatchReportAreaViewModel> _areas;
    // the report was deleted on this page: it is left without asking for input that is not stored
    private bool _isDeleted;

    public MatchReportViewModel(
        Database database,
        IDialogService dialogs,
        NavigationService navigation,
        MatchReportNotifier notifier,
        ILiveScoreWindows liveScoreWindows,
        MatchDocumentOpener opener,
        GameDataViewModel game,
        LineUpViewModel lineUp,
        ResultsViewModel results,
        FinishViewModel finish)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(liveScoreWindows);
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(lineUp);
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(finish);

        _database = database;
        _dialogs = dialogs;
        _navigation = navigation;
        _notifier = notifier;
        _liveScoreWindows = liveScoreWindows;
        _opener = opener;
        Game = game;
        LineUp = lineUp;
        Results = results;
        Finish = finish;
        _areas = [game, lineUp, results, finish];
        foreach (var area in _areas)
        {
            // the area that changed the report has shown it already
            area.ReportChanged += (_, report) =>
            {
                ShowReport(report, except: area);
                // the live score windows show the stored report (ADR-0022)
                _notifier.NotifyChanged(report.Id);
            };
        }
        Results.LineUpRequested += (_, _) => SelectedArea = MatchReportArea.LineUp;
        Finish.AreaRequested += (_, area) => SelectedArea = area;
        Finish.GetAreasWithPendingInput = GetAreasWithPendingInput;
        Finish.Deleted += async (_, _) =>
        {
            _isDeleted = true;
            _notifier.NotifyDeleted(ReportId);
            await _navigation.GoBackAsync();
        };
    }

    /// <summary>
    /// score bar above the areas
    /// </summary>
    public ScoreBarViewModel ScoreBar { get; } = new();

    /// <summary>
    /// area "Game": header data and venue
    /// </summary>
    public GameDataViewModel Game { get; }

    /// <summary>
    /// area "Line-up"
    /// </summary>
    public LineUpViewModel LineUp { get; }

    /// <summary>
    /// area "Results"
    /// </summary>
    public ResultsViewModel Results { get; }

    /// <summary>
    /// area "Finish": checklist, team captains, remarks
    /// </summary>
    public FinishViewModel Finish { get; }

    public override ILocalizable Title => PageTitle;

    public override ILocalizable? Subtitle => Teams is null ? null : new NotLocalized(Teams);

    /// <summary>
    /// id of the report to show; set before the page is shown
    /// </summary>
    public Guid ReportId { get; set; }

    /// <summary>
    /// the shown area; a new report opens in the line-up (ADR-0020)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedAreaIndex))]
    public partial MatchReportArea SelectedArea { get; set; }

    /// <summary>
    /// <see cref="SelectedArea"/> as the index of its tab
    /// </summary>
    public int SelectedAreaIndex
    {
        get => (int)SelectedArea;
        set => SelectedArea = Enum.IsDefined((MatchReportArea)value) ? (MatchReportArea)value : MatchReportArea.Game;
    }

    /// <summary>
    /// "host – guest"
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Subtitle))]
    public partial string? Teams { get; private set; }

    protected internal override void OnNavigatedTo()
    {
        // reloaded every time, the report or the master data may have been changed on another page
        foreach (var area in _areas)
        {
            area.ForgetMasterData();
        }
        using var session = _database.OpenSession();
        var report = session.Get<MatchReport>(ReportId)
            ?? throw new InvalidOperationException($"Match report {ReportId} not found");
        ShowReport(report, except: null);
        // its documents are probably needed soon
        _opener.Prepare();
    }

    /// <summary>
    /// input that is incomplete or rejected by the report is not stored: <i>Correct</i> stays on the page and
    /// shows the first area with such input, <i>Discard</i> leaves the page without it (ADR-0020)
    /// </summary>
    protected internal override async Task<bool> OnNavigatingFromAsync()
    {
        if (_isDeleted)
        {
            return true;
        }

        var pending = _areas.Where(area => area.HasPendingInput).ToList();
        if (pending.Count == 0)
        {
            return true;
        }

        var messageBox = new UnsavedChangesMessageBox(pending.SelectMany(area => area.GetPendingInput()));
        if (await _dialogs.ShowAsync(messageBox.ViewModel) != messageBox.Discard)
        {
            SelectedArea = pending[0].Area;
            return false;
        }

        foreach (var area in pending)
        {
            area.DiscardPendingInput();
        }
        return true;
    }

    /// <summary>
    /// opens the live score window of this report for a projector, or brings it to the front (Q102); available in
    /// every state of the report
    /// </summary>
    [RelayCommand]
    private void ShowLiveScore() => _liveScoreWindows.Show(ReportId);

    /// <summary>
    /// the areas with input that is not stored, in the order of the tabs
    /// </summary>
    private IReadOnlyList<MatchReportArea> GetAreasWithPendingInput() =>
        [.. _areas.Where(area => area.HasPendingInput).Select(area => area.Area)];

    /// <param name="except">the area that has shown the report already; null for none</param>
    private void ShowReport(MatchReport report, MatchReportAreaViewModel? except)
    {
        Teams = $"{report.HostTeam.TeamName} – {report.GuestTeam.TeamName}";
        ScoreBar.Show(report);
        foreach (var area in _areas.Where(area => area != except))
        {
            area.Show(report);
        }
    }
}
