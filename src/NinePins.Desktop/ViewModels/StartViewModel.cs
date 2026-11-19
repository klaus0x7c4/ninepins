using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// start page with large tiles for the main functions (ADR-0016) and the last edited match reports (Q91)
/// </summary>
public sealed partial class StartViewModel : PageViewModel
{
    /// <summary>
    /// reports shown below the tiles
    /// </summary>
    public const int RecentReportCount = 5;

    private static readonly ILocalizable PageTitle = new Localized("ProgramName");

    private readonly Database _database;
    private readonly NavigationService _navigation;
    private readonly Func<NewMatchReportViewModel> _newMatchReportPage;
    private readonly Func<MatchReportsViewModel> _matchReportsPage;
    private readonly Func<MatchReportViewModel> _matchReportPage;
    private readonly Func<MasterDataViewModel> _masterDataPage;
    private readonly Func<SettingsViewModel> _settingsPage;

    public StartViewModel(
        Database database,
        NavigationService navigation,
        Func<NewMatchReportViewModel> newMatchReportPage,
        Func<MatchReportsViewModel> matchReportsPage,
        Func<MatchReportViewModel> matchReportPage,
        Func<MasterDataViewModel> masterDataPage,
        Func<SettingsViewModel> settingsPage)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(newMatchReportPage);
        ArgumentNullException.ThrowIfNull(matchReportsPage);
        ArgumentNullException.ThrowIfNull(matchReportPage);
        ArgumentNullException.ThrowIfNull(masterDataPage);
        ArgumentNullException.ThrowIfNull(settingsPage);

        _database = database;
        _navigation = navigation;
        _newMatchReportPage = newMatchReportPage;
        _matchReportsPage = matchReportsPage;
        _matchReportPage = matchReportPage;
        _masterDataPage = masterDataPage;
        _settingsPage = settingsPage;
    }

    public override ILocalizable Title => PageTitle;

    public override bool ShowsLanguageSelection => true;

    /// <summary>
    /// name of the bowling alley of this installation; null if it is not entered yet
    /// </summary>
    [ObservableProperty]
    public partial string? VenueName { get; private set; }

    /// <summary>
    /// town, number of lanes, lane surface and certification of the venue, as far as entered
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? VenueDetails { get; private set; }

    /// <summary>
    /// subtitle of the tile "Continue match report", e.g. "2 reports in progress · search finished reports"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? ContinueDescription { get; private set; }

    /// <summary>
    /// the last <see cref="RecentReportCount"/> reports, the reports in progress first, then newest first
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRecentReports))]
    public partial IReadOnlyList<MatchReportListItem> RecentReports { get; private set; } = [];

    public bool HasRecentReports => RecentReports.Count > 0;

    protected internal override void OnNavigatedTo()
    {
        // reloaded every time, the venue may have been changed in the settings, a report changed or finished
        LoadVenue();
        LoadReports();
    }

    [RelayCommand]
    private Task NewMatchReportAsync() => _navigation.NavigateToAsync(_newMatchReportPage());

    /// <summary>
    /// opens the list of reports, also if only one report is in progress (Q91)
    /// </summary>
    [RelayCommand]
    private Task ContinueMatchReportAsync() => _navigation.NavigateToAsync(_matchReportsPage());

    [RelayCommand]
    private Task OpenReportAsync(MatchReportListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var page = _matchReportPage();
        page.ReportId = item.Id;
        page.SelectedArea = item.StartArea;
        return _navigation.NavigateToAsync(page);
    }

    [RelayCommand]
    private Task OpenMasterDataAsync() => _navigation.NavigateToAsync(_masterDataPage());

    [RelayCommand]
    private Task OpenSettingsAsync() => _navigation.NavigateToAsync(_settingsPage());

    private void LoadVenue()
    {
        using var session = _database.OpenSession();
        var venue = session.Query<Venue>().FirstOrDefault();

        VenueName = venue?.Name;
        VenueDetails = venue is null ? null : new LocalizedJoin(" · ", GetVenueDetails(venue));
    }

    /// <summary>
    /// the reports in progress, then the newest of the others; only these are loaded, not all reports
    /// </summary>
    private void LoadReports()
    {
        using var session = _database.OpenSession();
        var inProgress = MatchReportListItem.Load(session,
            reports => reports.Where(report => report.State == MatchReportState.InProgress));
        var others = inProgress.Count >= RecentReportCount ? [] : MatchReportListItem.Load(session, reports => reports
            .Where(report => report.State != MatchReportState.InProgress)
            // newest first as in the list: by date, of equal dates the one created last (time-ordered ids, ADR-0012)
            .OrderByDescending(report => report.Date)
            .ThenByDescending(report => report.Id)
            .Take(RecentReportCount - inProgress.Count));

        RecentReports = [.. inProgress.Concat(others).Take(RecentReportCount)];
        ContinueDescription = new LocalizedPlural("StartView.ContinueMatchReport.Description", inProgress.Count);
    }

    private static IEnumerable<ILocalizable> GetVenueDetails(Venue venue)
    {
        yield return new NotLocalized(venue.Town);
        if (venue.LaneCount is { } laneCount)
        {
            yield return new Localized("StartView.LaneCount", laneCount);
        }
        if (venue.LaneSurface is { } laneSurface)
        {
            yield return new Localized($"{nameof(LaneSurface)}.{laneSurface}");
        }
        if (venue.LaneCertificationValidUntil is { } validUntil)
        {
            yield return new Localized("StartView.LaneCertificationValidUntil", validUntil);
        }
    }
}
