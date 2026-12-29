using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// "New match report" with the minimal input and defaults (Q86, ADR-0020): the leagues of the current season,
/// preselected the league of the last report; host and guest from the teams registered in the league, the host
/// preselected from the last report of the league; date today; match day = last match day of the league + 1;
/// match type from the league; game system and players per team from the league, changeable only here. <i>Create</i> stores the report
/// with the venue of the installation and opens it instead of this page.
/// </summary>
/// <remarks>
/// the last report is the one with the latest date, of equal dates the one created last (time-ordered ids,
/// ADR-0012)
/// </remarks>
public sealed partial class NewMatchReportViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("NewMatchReportView.Title");
    private static readonly ILocalizable CannotCreateTitle = new Localized("NewMatchReportView.CannotCreate");

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly NavigationService _navigation;
    private readonly Func<MatchReportViewModel> _reportPage;
    private readonly TimeProvider _time;
    private readonly ILogger<NewMatchReportViewModel> _log;
    private Dictionary<Guid, LeagueDefaults> _leagues = [];
    private bool _isLoaded;

    public NewMatchReportViewModel(
        Database database,
        IDialogService dialogs,
        NavigationService navigation,
        Func<MatchReportViewModel> reportPage,
        TimeProvider time,
        ILogger<NewMatchReportViewModel> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(reportPage);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _dialogs = dialogs;
        _navigation = navigation;
        _reportPage = reportPage;
        _time = time;
        _log = log;
    }

    public override ILocalizable Title => PageTitle;

    public static IReadOnlyList<Choice<MatchKind>> MatchTypes => Choice<MatchKind>.Values;

    public static IReadOnlyList<Choice<GameSystem>> GameSystems => Choice<GameSystem>.Values;

    public static int MaxMatchNumberLength => MatchReport.MaxMatchNumberLength;

    /// <summary>
    /// the leagues of the current season, sorted by name, shown with the association
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<EntityChoice> Leagues { get; private set; } = [];

    /// <summary>
    /// null only if the current season has no league
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LeagueHint))]
    public partial EntityChoice? League { get; set; }

    /// <summary>
    /// name of the season whose leagues are offered; null if there is no season
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LeagueHint))]
    public partial string? SeasonName { get; private set; }

    /// <summary>
    /// whether <see cref="League"/> is still the league of the last report
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LeagueHint))]
    public partial bool IsLeagueFromLastReport { get; private set; }

    /// <summary>
    /// below the league: the season of the leagues and whether the league comes from the last report
    /// </summary>
    public ILocalizable? LeagueHint
    {
        get
        {
            var parts = new List<ILocalizable>();
            if (SeasonName is not null)
            {
                parts.Add(new Localized("NewMatchReportView.LeagueSeason", SeasonName));
            }
            if (IsLeagueFromLastReport)
            {
                parts.Add(new Localized("NewMatchReportView.LeagueFromLastReport"));
            }
            return parts.Count == 0 ? null : new LocalizedJoin(" · ", parts);
        }
    }

    /// <summary>
    /// the active teams registered in <see cref="League"/>, sorted by name
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTooFewTeams))]
    public partial IReadOnlyList<LeagueTeamInfo> Teams { get; private set; } = [];

    /// <summary>
    /// fewer than two teams are registered in the league: a report cannot be created for it
    /// </summary>
    public bool HasTooFewTeams => League is not null && Teams.Count < 2;

    [ObservableProperty]
    public partial LeagueTeamInfo? HostTeam { get; set; }

    /// <summary>
    /// whether <see cref="HostTeam"/> is still the host team of the last report of the league
    /// </summary>
    [ObservableProperty]
    public partial bool IsHostTeamFromLastReport { get; private set; }

    [ObservableProperty]
    public partial LeagueTeamInfo? GuestTeam { get; set; }

    /// <summary>
    /// DateTime, because the date picker works with DateTime; only the date is used
    /// </summary>
    [ObservableProperty]
    public partial DateTime? Date { get; set; }

    /// <summary>
    /// typed time, e.g. "13:05" (<see cref="TimeInput"/>); optional, can be entered later in the report
    /// </summary>
    [ObservableProperty]
    public partial string? StartTime { get; set; }

    [ObservableProperty]
    public partial Choice<MatchKind> MatchType { get; set; } = Choice<MatchKind>.For(MatchKind.LeagueMatch);

    [ObservableProperty]
    public partial string? MatchNumber { get; set; }

    /// <summary>
    /// decimal, because the NumericUpDown control works with decimals
    /// </summary>
    [ObservableProperty]
    public partial decimal? MatchDay { get; set; }

    /// <summary>
    /// the highest match day of the reports of the league; null if none has one
    /// </summary>
    [ObservableProperty]
    public partial int? LastMatchDay { get; private set; }

    /// <summary>
    /// whether game system and players per team are set differently from the league
    /// </summary>
    [ObservableProperty]
    public partial bool IsGameSystemCustomized { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayersPerTeamChoices), nameof(GameSystemSummary))]
    public partial Choice<GameSystem> GameSystem { get; set; } = Choice<GameSystem>.For(Contracts.GameSystem.Throws120);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameSystemSummary))]
    public partial int PlayersPerTeam { get; set; } = DefaultLeague.FriendlyMatchPlayersPerTeam;

    /// <summary>
    /// the numbers of players the chosen game system allows, e.g. only 6 with 200 throws
    /// </summary>
    public IReadOnlyList<int> PlayersPerTeamChoices => GameSystemRules.For(GameSystem.RequiredValue).SupportedPlayersPerTeam;

    /// <summary>
    /// e.g. "120 throws · 6 players per team"
    /// </summary>
    public ILocalizable GameSystemSummary => new Localized("NewMatchReportView.GameSystemSummary", GameSystem.Text, PlayersPerTeam);

    // errors of the last Create, shown below the fields; cleared when the field is changed

    [ObservableProperty]
    public partial ILocalizable? LeagueError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? HostTeamError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GuestTeamError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? DateError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? StartTimeError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? MatchNumberError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? MatchDayError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? PlayersPerTeamError { get; private set; }

    protected internal override void OnNavigatedTo()
    {
        // loaded once: returning to this page (e.g. from a message) keeps the input
        if (_isLoaded)
        {
            return;
        }
        _isLoaded = true;
        Load();
    }

    partial void OnLeagueChanged(EntityChoice? value)
    {
        LeagueError = null;
        IsLeagueFromLastReport = false;
        ApplyLeagueDefaults();
    }

    partial void OnHostTeamChanged(LeagueTeamInfo? value)
    {
        HostTeamError = null;
        IsHostTeamFromLastReport = false;
        // the guest error may be "host and guest are the same"
        GuestTeamError = null;
    }

    partial void OnGuestTeamChanged(LeagueTeamInfo? value) => GuestTeamError = null;

    partial void OnDateChanged(DateTime? value) => DateError = null;

    partial void OnStartTimeChanged(string? value) => StartTimeError = null;

    partial void OnMatchNumberChanged(string? value) => MatchNumberError = null;

    partial void OnMatchDayChanged(decimal? value) => MatchDayError = null;

    partial void OnPlayersPerTeamChanged(int value) => PlayersPerTeamError = null;

    partial void OnGameSystemChanging(Choice<GameSystem> value)
    {
        // keep the number of players if the new game system allows it, e.g. 4 from 120 to 100 throws;
        // set before the choices change, so the selection of the list stays valid
        var supported = GameSystemRules.For(value.RequiredValue).SupportedPlayersPerTeam;
        if (!supported.Contains(PlayersPerTeam))
        {
            PlayersPerTeam = supported[^1];
        }
    }

    /// <summary>
    /// shows the fields for game system and players per team
    /// </summary>
    [RelayCommand]
    private void CustomizeGameSystem() => IsGameSystemCustomized = true;

    [RelayCommand]
    private Task CancelAsync() => _navigation.GoBackAsync();

    /// <summary>
    /// stores the new report and opens it instead of this page; invalid input is shown at the fields
    /// </summary>
    [RelayCommand]
    private async Task CreateAsync()
    {
        if (!Validate())
        {
            return;
        }

        Guid id;
        try
        {
            id = Save();
        }
        catch (DomainValidationException exception)
        {
            if (!ShowAtField(exception))
            {
                _log.LogWarning("Match report not created: {Error}", exception.Error);
                await _dialogs.ShowAsync(new MessageBoxViewModel(
                    MessageBoxKind.Warning, CannotCreateTitle, exception.ToLocalizable(), [MessageBoxButton.Ok()]));
            }
            return;
        }

        var report = _reportPage();
        report.ReportId = id;
        report.SelectedArea = MatchReportArea.LineUp;
        await _navigation.ReplaceAsync(report);
    }

    private void Load()
    {
        using var session = _database.OpenSession();
        var today = _time.GetLocalToday();
        var season = Season.FindCurrent(session.Query<Season>().ToList(), today);
        SeasonName = season?.Name;
        Date = today.ToDateTime(TimeOnly.MinValue);

        _leagues = LoadLeagues(session, season);
        Leagues = _leagues.Values.Select(league => league.Choice).OrderBy(choice => choice.Name, LeagueChoices.ByName).ToList();

        var last = FindLastReportLeague(session);
        // a league of an earlier season: the league of the current season with the same name
        var preselected = last is null
            ? null
            : Leagues.FirstOrDefault(choice => choice.Id == last.Value.Id)
                ?? Leagues.FirstOrDefault(choice => _leagues[choice.Id].Name == last.Value.Name);
        League = preselected ?? Leagues.FirstOrDefault();
        IsLeagueFromLastReport = preselected is not null;
    }

    /// <summary>
    /// the leagues of <paramref name="season"/> with their registered teams and the defaults from their reports
    /// </summary>
    private static Dictionary<Guid, LeagueDefaults> LoadLeagues(ISession session, Season? season)
    {
        // NHibernate evaluates captured values in advance, a null check in the query would not protect season.Id;
        // without a season no league matches
        var seasonId = season?.Id;
        var teamsByLeague = LeagueChoices.LoadTeams(session, seasonId);
        var hostTeams = session.Query<MatchTeam>()
            .Where(team => team.Side == MatchSide.Host && team.Report.League.Season.Id == seasonId)
            .Select(team => new { ReportId = team.Report.Id, TeamId = team.Team.Id })
            .ToList()
            .ToDictionary(team => team.ReportId, team => team.TeamId);
        var reportsByLeague = session.Query<MatchReport>()
            .Where(report => report.League.Season.Id == seasonId)
            .Select(report => new { report.Id, LeagueId = report.League.Id, report.Date, report.MatchDay })
            .ToList()
            .ToLookup(report => report.LeagueId);

        return session.Query<League>()
            .Where(league => league.Season.Id == seasonId)
            .Select(league => new
            {
                league.Id,
                league.Name,
                AssociationName = league.Association.Abbreviation ?? league.Association.Name,
                league.MatchType,
                league.GameSystem,
                league.PlayersPerTeam,
            })
            .ToList()
            .ToDictionary(league => league.Id, league =>
            {
                var reports = reportsByLeague[league.Id].ToList();
                var last = reports.OrderByDescending(report => report.Date).ThenByDescending(report => report.Id).FirstOrDefault();
                return new LeagueDefaults(
                    LeagueChoices.Create(league.Id, league.Name, league.AssociationName),
                    league.Name,
                    league.MatchType,
                    league.GameSystem,
                    league.PlayersPerTeam,
                    [.. teamsByLeague[league.Id]],
                    last is null ? null : hostTeams.GetValueOrDefault(last.Id),
                    reports.Max(report => report.MatchDay));
            });
    }

    /// <summary>
    /// id and name of the league of the last report of all seasons
    /// </summary>
    /// <returns>null if there is no report</returns>
    private static (Guid Id, string Name)? FindLastReportLeague(ISession session)
    {
        var last = session.Query<MatchReport>()
            .Select(report => new { report.Id, report.Date, LeagueId = report.League.Id, LeagueName = report.League.Name })
            .ToList()
            .OrderByDescending(report => report.Date)
            .ThenByDescending(report => report.Id)
            .FirstOrDefault();
        return last is null ? null : (last.LeagueId, last.LeagueName);
    }

    /// <summary>
    /// teams, host team, match day, match type and game system of the chosen league
    /// </summary>
    private void ApplyLeagueDefaults()
    {
        var league = League is { } choice ? _leagues[choice.Id] : null;
        Teams = league?.Teams ?? [];
        HostTeam = Teams.FirstOrDefault(team => team.Id == league?.LastHostTeamId);
        IsHostTeamFromLastReport = HostTeam is not null;
        GuestTeam = null;
        LastMatchDay = league?.LastMatchDay;
        MatchDay = LastMatchDay + 1;
        IsGameSystemCustomized = false;
        if (league is not null)
        {
            MatchType = Choice<MatchKind>.For(league.MatchType);
            GameSystem = Choice<GameSystem>.For(league.GameSystem);
            PlayersPerTeam = league.PlayersPerTeam;
        }
        OnPropertyChanged(nameof(HasTooFewTeams));
        ClearErrors();
    }

    /// <summary>
    /// checks the required fields, the start time and that host and guest differ; the other rules are checked by the report
    /// when it is created
    /// </summary>
    private bool Validate()
    {
        LeagueError = League is null ? ValidationError.MatchReportLeagueRequired.ToLocalizable() : null;
        HostTeamError = HostTeam is null ? ValidationError.MatchReportHostTeamRequired.ToLocalizable() : null;
        GuestTeamError = GuestTeam is null
            ? ValidationError.MatchReportGuestTeamRequired.ToLocalizable()
            : GuestTeam.Id == HostTeam?.Id ? ValidationError.HostAndGuestTeamSame.ToLocalizable() : null;
        DateError = Date is null ? ValidationError.MatchReportDateRequired.ToLocalizable() : null;
        StartTimeError = TimeInput.TryParse(StartTime, out _) ? null : new Localized("GameDataView.TimeInvalid");
        return LeagueError is null && HostTeamError is null && GuestTeamError is null && DateError is null
            && StartTimeError is null;
    }

    /// <returns>the id of the stored report</returns>
    /// <exception cref="DomainValidationException">the input is invalid</exception>
    private Guid Save()
    {
        if (League is not { } leagueChoice || HostTeam is not { } host || GuestTeam is not { } guest || Date is not { } date
            || !TimeInput.TryParse(StartTime, out var startTime))
        {
            throw new InvalidOperationException("Validate must succeed before the report is saved");
        }

        using var session = _database.OpenSession();
        using var transaction = session.BeginTransaction();

        var report = new MatchReport(
            session.Get<League>(leagueChoice.Id),
            GameSystem.RequiredValue,
            PlayersPerTeam,
            session.Get<Team>(host.Id),
            session.Get<Team>(guest.Id),
            DateOnly.FromDateTime(date))
        {
            StartTime = startTime,
            MatchType = MatchType.RequiredValue,
            MatchNumber = MatchNumber,
            MatchDay = MatchDay is { } day ? (int)decimal.Round(day) : null,
        };
        if (session.Query<Venue>().FirstOrDefault() is { } venue)
        {
            report.CopyVenue(venue);
        }
        session.Save(report);

        transaction.Commit();
        _log.LogInformation("Match report {Id} created", report.Id);
        return report.Id;
    }

    /// <summary>
    /// shows an error of the report at its field
    /// </summary>
    /// <returns>false if the error belongs to no field</returns>
    private bool ShowAtField(DomainValidationException exception)
    {
        var text = exception.ToLocalizable();
        switch (exception.Error)
        {
            case ValidationError.HostAndGuestTeamSame:
                GuestTeamError = text;
                return true;
            case ValidationError.MatchNumberTooLong:
                MatchNumberError = text;
                return true;
            case ValidationError.MatchDayInvalid:
                MatchDayError = text;
                return true;
            case ValidationError.PlayersPerTeamNotSupported:
                IsGameSystemCustomized = true;
                PlayersPerTeamError = text;
                return true;
            default:
                return false;
        }
    }

    private void ClearErrors()
    {
        LeagueError = null;
        HostTeamError = null;
        GuestTeamError = null;
        DateError = null;
        StartTimeError = null;
        MatchNumberError = null;
        MatchDayError = null;
        PlayersPerTeamError = null;
    }

    /// <param name="LastHostTeamId">host team of the last report of the league</param>
    /// <param name="LastMatchDay">highest match day of the reports of the league</param>
    private sealed record LeagueDefaults(
        EntityChoice Choice,
        string Name,
        MatchKind MatchType,
        GameSystem GameSystem,
        int PlayersPerTeam,
        IReadOnlyList<LeagueTeamInfo> Teams,
        Guid? LastHostTeamId,
        int? LastMatchDay);
}
