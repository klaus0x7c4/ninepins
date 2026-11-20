using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// page "Match reports" (Q91, ADR-0020): the reports in progress on top, each with <i>Delete</i> (Q69), below
/// them the finished reports, newest first, with a search (teams, league, date, match number) and a season
/// filter (default: the current season)
/// </summary>
public sealed partial class MatchReportsViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("MatchReportsView.Title");

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly NavigationService _navigation;
    private readonly MatchReportNotifier _notifier;
    private readonly Func<MatchReportViewModel> _reportPage;
    private readonly TimeProvider _time;
    private readonly ILogger<MatchReportsViewModel> _log;
    private IReadOnlyList<MatchReportListItem> _finished = [];
    private bool _isLoaded;

    public MatchReportsViewModel(
        Database database,
        IDialogService dialogs,
        NavigationService navigation,
        MatchReportNotifier notifier,
        Func<MatchReportViewModel> reportPage,
        TimeProvider time,
        ILogger<MatchReportsViewModel> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(reportPage);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _dialogs = dialogs;
        _navigation = navigation;
        _notifier = notifier;
        _reportPage = reportPage;
        _time = time;
        _log = log;
    }

    public override ILocalizable Title => PageTitle;

    /// <summary>
    /// the reports in progress, newest first
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoReportInProgress))]
    public partial IReadOnlyList<MatchReportListItem> ReportsInProgress { get; private set; } = [];

    public bool HasNoReportInProgress => ReportsInProgress.Count == 0;

    /// <summary>
    /// the seasons of the leagues, newest first, and "all seasons"
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<SeasonFilter> Seasons { get; private set; } = [];

    [ObservableProperty]
    public partial SeasonFilter? SelectedSeason { get; set; }

    /// <summary>
    /// team, league, date or match number
    /// </summary>
    [ObservableProperty]
    public partial string? SearchText { get; set; }

    /// <summary>
    /// the finished reports of <see cref="SelectedSeason"/> matching <see cref="SearchText"/>, newest first
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoFinishedReport))]
    public partial IReadOnlyList<MatchReportListItem> FinishedReports { get; private set; } = [];

    public bool HasNoFinishedReport => FinishedReports.Count == 0;

    protected internal override void OnNavigatedTo()
    {
        // reloaded every time, a report may have been changed or finished; search and season are kept
        Load();
    }

    partial void OnSelectedSeasonChanged(SeasonFilter? value) => Filter();

    partial void OnSearchTextChanged(string? value) => Filter();

    [RelayCommand]
    private Task OpenAsync(MatchReportListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var page = _reportPage();
        page.ReportId = item.Id;
        page.SelectedArea = item.StartArea;
        return _navigation.NavigateToAsync(page);
    }

    /// <summary>
    /// deletes a report in progress after a confirmation that it cannot be undone (Q69)
    /// </summary>
    [RelayCommand]
    private async Task DeleteAsync(MatchReportListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var question = new DeleteMatchReportMessageBox(item.Teams, item.DateText);
        if (await _dialogs.ShowAsync(question.ViewModel) != question.Delete)
        {
            return;
        }

        if (TryDelete(_database, item.Id))
        {
            _log.LogInformation("Match report {Id} deleted", item.Id);
            // closes its live score window (Q104)
            _notifier.NotifyDeleted(item.Id);
        }
        Load();
    }

    /// <summary>
    /// deletes the report in a transaction of its own if it may still be deleted (in progress, Q69); also used by
    /// the area "Finish"
    /// </summary>
    /// <returns>false if the report does not exist or may not be deleted anymore, e.g. it was finished meanwhile</returns>
    internal static bool TryDelete(Database database, Guid reportId)
    {
        using var session = database.OpenSession();
        using var transaction = session.BeginTransaction();
        if (session.Get<MatchReport>(reportId) is not { IsDeletable: true } report)
        {
            return false;
        }
        session.Delete(report);
        transaction.Commit();
        return true;
    }

    private void Load()
    {
        using var session = _database.OpenSession();
        var reports = MatchReportListItem.LoadAll(session);
        ReportsInProgress = [.. reports.Where(report => report.IsInProgress)];
        _finished = [.. reports.Where(report => !report.IsInProgress)];

        if (!_isLoaded)
        {
            _isLoaded = true;
            var seasons = session.Query<Season>().ToList();
            Seasons = [.. seasons.OrderByDescending(season => season.StartDate)
                .Select(season => SeasonFilter.For(season.Id, season.Name)), SeasonFilter.AllSeasons];
            var current = Season.FindCurrent(seasons, _time.GetLocalToday());
            SelectedSeason = Seasons.FirstOrDefault(filter => filter.SeasonId == current?.Id) ?? SeasonFilter.AllSeasons;
        }
        Filter();
    }

    private void Filter()
    {
        var search = SearchText?.Trim() ?? string.Empty;
        var seasonId = SelectedSeason?.SeasonId;
        FinishedReports = [.. _finished.Where(report => (seasonId is null || report.SeasonId == seasonId) && Matches(report, search))];
    }

    /// <summary>
    /// the search text is found in the teams, the league, the date in the regional format or the match number,
    /// ignoring case and accents
    /// </summary>
    private static bool Matches(MatchReportListItem report, string search)
    {
        if (search.Length == 0)
        {
            return true;
        }
        var culture = CultureInfo.CurrentCulture;
        var text = $"{report.Teams} {report.LeagueName} {report.Date.ToString("d", culture)} {report.MatchNumber}";
        return culture.CompareInfo.IndexOf(text, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
