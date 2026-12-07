using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// area "Game" of the report page (ADR-0020): the header data of the report and the venue data copied from the
/// settings. Every accepted value is stored at once in a session of its own; a value the report rejects (e.g. a
/// time that is no time) stays at its field, marked, and is not stored. Host and guest team can only be changed
/// while no player of the team is lined up (Q92). After a change of the date or the league the page suggests
/// copying the master data again (<see cref="MatchReport.RefreshMasterData"/>).
/// </summary>
public sealed partial class GameDataViewModel : MatchReportAreaViewModel
{
    private static readonly ILocalizable CannotRefreshTitle = new Localized("GameDataView.CannotRefresh");

    /// <summary>
    /// warnings of the report shown in this area
    /// </summary>
    private static readonly HashSet<WarningCode> AreaWarnings =
    [
        WarningCode.MatchDateInFuture,
        WarningCode.MatchDateOutsideSeason,
        WarningCode.LaneCertificationExpired,
        WarningCode.MatchDurationTooShort,
        WarningCode.MatchDurationTooLong,
        WarningCode.MatchEndsNextDay,
    ];

    private readonly IDialogService _dialogs;
    private readonly TimeProvider _time;
    private readonly ILogger<GameDataViewModel> _log;

    // set while a report is shown, so the change handlers do not store the shown values
    // the choices of the league shown last (LoadChoices)
    private (Guid LeagueId, IReadOnlyList<EntityChoice> Leagues, IReadOnlyList<LeagueTeamInfo> Teams)? _choices;

    public GameDataViewModel(Database database, IDialogService dialogs, TimeProvider time, ILogger<GameDataViewModel> log)
        : base(database, log)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _dialogs = dialogs;
        _time = time;
        _log = log;
    }

    public static IReadOnlyList<Choice<MatchKind>> MatchTypes => Choice<MatchKind>.Values;

    public static IReadOnlyList<Choice<LaneSurface>> LaneSurfaces => Choice<LaneSurface>.All;

    public static IReadOnlyList<Choice<LaneClassification>> LaneClassifications => Choice<LaneClassification>.All;

    public static int MaxMatchNumberLength => MatchReport.MaxMatchNumberLength;

    public static int MaxRefereeNameLength => MatchReport.MaxRefereeNameLength;

    public static int MaxVenueNameLength => MatchReport.MaxVenueNameLength;

    public static int MaxTownLength => MatchReport.MaxTownLength;

    public static int MaxPinMaterialLength => MatchReport.MaxPinMaterialLength;

    public override MatchReportArea Area => MatchReportArea.Game;

    /// <summary>
    /// false for a finished report: read-only
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeHostTeam), nameof(CanChangeGuestTeam), nameof(ShowsRefreshSuggestion))]
    public partial bool IsEditable { get; private set; }

    /// <summary>
    /// the leagues of the season of the report's league, shown with the association
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<EntityChoice> Leagues { get; private set; } = [];

    [ObservableProperty]
    public partial EntityChoice? League { get; set; }

    [ObservableProperty]
    public partial ILocalizable? LeagueError { get; private set; }

    /// <summary>
    /// the active teams registered in the league and the current host team, without the guest team
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<LeagueTeamInfo> HostTeams { get; private set; } = [];

    [ObservableProperty]
    public partial LeagueTeamInfo? HostTeam { get; set; }

    /// <summary>
    /// a player of the host team is lined up: the team cannot be changed any more (Q92)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeHostTeam))]
    public partial bool IsHostTeamFixed { get; private set; }

    public bool CanChangeHostTeam => IsEditable && !IsHostTeamFixed;

    /// <summary>
    /// printed name of the host team, shown when it cannot be changed
    /// </summary>
    [ObservableProperty]
    public partial string? HostTeamName { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? HostTeamError { get; private set; }

    /// <inheritdoc cref="HostTeams"/>
    [ObservableProperty]
    public partial IReadOnlyList<LeagueTeamInfo> GuestTeams { get; private set; } = [];

    [ObservableProperty]
    public partial LeagueTeamInfo? GuestTeam { get; set; }

    /// <inheritdoc cref="IsHostTeamFixed"/>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChangeGuestTeam))]
    public partial bool IsGuestTeamFixed { get; private set; }

    public bool CanChangeGuestTeam => IsEditable && !IsGuestTeamFixed;

    [ObservableProperty]
    public partial string? GuestTeamName { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GuestTeamError { get; private set; }

    /// <summary>
    /// DateTime, because the date picker works with DateTime; only the date is used
    /// </summary>
    [ObservableProperty]
    public partial DateTime? Date { get; set; }

    [ObservableProperty]
    public partial ILocalizable? DateError { get; private set; }

    [ObservableProperty]
    public partial string? MatchNumber { get; set; }

    [ObservableProperty]
    public partial ILocalizable? MatchNumberError { get; private set; }

    /// <summary>
    /// decimal, because the NumericUpDown control works with decimals
    /// </summary>
    [ObservableProperty]
    public partial decimal? MatchDay { get; set; }

    [ObservableProperty]
    public partial ILocalizable? MatchDayError { get; private set; }

    /// <summary>
    /// typed time, e.g. "13:05" (<see cref="TimeInput"/>)
    /// </summary>
    [ObservableProperty]
    public partial string? StartTime { get; set; }

    [ObservableProperty]
    public partial ILocalizable? StartTimeError { get; private set; }

    /// <inheritdoc cref="StartTime"/>
    [ObservableProperty]
    public partial string? EndTime { get; set; }

    [ObservableProperty]
    public partial ILocalizable? EndTimeError { get; private set; }

    /// <summary>
    /// below the end time: the duration of the match and the estimated pure playing time; null while a time is
    /// missing
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? DurationHint { get; private set; }

    [ObservableProperty]
    public partial Choice<MatchKind> MatchType { get; set; } = Choice<MatchKind>.For(MatchKind.LeagueMatch);

    /// <summary>
    /// a draw is decided by a Sudden Victory (Q115); copied from the league, changeable while in progress
    /// </summary>
    [ObservableProperty]
    public partial bool SuddenVictory { get; set; }

    /// <summary>
    /// the game system of the report has a Sudden Victory (120 throws)
    /// </summary>
    [ObservableProperty]
    public partial bool CanHaveSuddenVictory { get; private set; }

    [ObservableProperty]
    public partial string? RefereeName { get; set; }

    [ObservableProperty]
    public partial ILocalizable? RefereeNameError { get; private set; }

    /// <summary>
    /// e.g. "120 throws · 6 players per team"; fixed when the report was created
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? GameSystemSummary { get; private set; }

    /// <summary>
    /// association whose header and checklist the report uses
    /// </summary>
    [ObservableProperty]
    public partial string? AssociationName { get; private set; }

    /// <summary>
    /// header of the venue section, e.g. "Kegelsportzentrum, 4 lanes"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? VenueSummary { get; private set; }

    [ObservableProperty]
    public partial string? VenueName { get; set; }

    [ObservableProperty]
    public partial ILocalizable? VenueNameError { get; private set; }

    [ObservableProperty]
    public partial string? Town { get; set; }

    [ObservableProperty]
    public partial ILocalizable? TownError { get; private set; }

    /// <summary>
    /// decimal, because the NumericUpDown control works with decimals
    /// </summary>
    [ObservableProperty]
    public partial decimal? LaneCount { get; set; }

    [ObservableProperty]
    public partial ILocalizable? LaneCountError { get; private set; }

    /// <summary>
    /// DateTime, because the date picker works with DateTime; only the date is used
    /// </summary>
    [ObservableProperty]
    public partial DateTime? LaneCertificationValidUntil { get; set; }

    [ObservableProperty]
    public partial Choice<LaneClassification> LaneClassification { get; set; } = Choice<LaneClassification>.For(null);

    [ObservableProperty]
    public partial Choice<LaneSurface> LaneSurface { get; set; } = Choice<LaneSurface>.For(null);

    [ObservableProperty]
    public partial string? PinMaterial { get; set; }

    [ObservableProperty]
    public partial ILocalizable? PinMaterialError { get; private set; }

    /// <summary>
    /// unusual values of the header data, e.g. a date outside the season (Q65)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarnings), nameof(WarningText))]
    public partial IReadOnlyList<ILocalizable> Warnings { get; private set; } = [];

    public bool HasWarnings => Warnings.Count > 0;

    /// <summary>
    /// badge of the area, e.g. "1 hint"
    /// </summary>
    public ILocalizable WarningText => new LocalizedPlural("ResultsView.WarningCount", Warnings.Count);

    /// <summary>
    /// how many of start and end time are missing; they are needed to finish the report (Q61)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsComplete), nameof(MissingText))]
    public partial int MissingCount { get; private set; }

    /// <summary>
    /// start and end time are entered: the tab shows a check mark
    /// </summary>
    public bool IsComplete => MissingCount == 0;

    /// <summary>
    /// badge of the area, e.g. "2 open"
    /// </summary>
    public ILocalizable MissingText => new LocalizedPlural("GameDataView.MissingCount", MissingCount);

    /// <summary>
    /// the date or the league was changed: the page offers to copy the master data again
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowsRefreshSuggestion))]
    public partial bool IsRefreshSuggested { get; private set; }

    public bool ShowsRefreshSuggestion => IsEditable && IsRefreshSuggested;

    /// <summary>
    /// result of the last action shown above the fields, e.g. that the master data were copied again
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Notice { get; private set; }

    public override bool HasPendingInput => PendingFields().Any();

    public override IReadOnlyList<ILocalizable> GetPendingInput()
    {
        return [.. PendingFields().Select(field => new LocalizedJoin(": ", [new Localized(field.Label), field.Error]))];
    }

    public override void DiscardPendingInput()
    {
        ClearErrors();
        ShowStored();
    }

    public override void ForgetMasterData() => _choices = null;

    /// <summary>
    /// shows the header data of <paramref name="report"/>; a field with input that is not stored keeps it
    /// </summary>
    public override void Show(MatchReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        ShowStoredValues(() => ShowReport(report));
    }

    partial void OnLeagueChanged(EntityChoice? value)
    {
        if (IsShowing || value is null)
        {
            return;
        }
        Store(nameof(League), (session, report) => report.League = session.Get<League>(value.Id), error => LeagueError = error,
            committed: SuggestRefresh);
    }

    partial void OnHostTeamChanged(LeagueTeamInfo? value) => StoreTeam(MatchSide.Host, value, error => HostTeamError = error);

    partial void OnGuestTeamChanged(LeagueTeamInfo? value) => StoreTeam(MatchSide.Guest, value, error => GuestTeamError = error);

    partial void OnDateChanged(DateTime? value)
    {
        if (IsShowing)
        {
            return;
        }
        if (value is not { } date)
        {
            DateError = ValidationError.MatchReportDateRequired.ToLocalizable();
            return;
        }
        Store(nameof(Date), (_, report) => report.Date = DateOnly.FromDateTime(date), error => DateError = error, committed: SuggestRefresh);
    }

    partial void OnMatchNumberChanged(string? value) =>
        StoreUnlessShowing(nameof(MatchNumber), report => report.MatchNumber = value, error => MatchNumberError = error);

    partial void OnMatchDayChanged(decimal? value) =>
        StoreUnlessShowing(nameof(MatchDay), report => report.MatchDay = ToInt(value), error => MatchDayError = error);

    partial void OnStartTimeChanged(string? value) =>
        StoreTime(nameof(StartTime), value, (report, time) => report.StartTime = time, error => StartTimeError = error);

    partial void OnEndTimeChanged(string? value) =>
        StoreTime(nameof(EndTime), value, (report, time) => report.EndTime = time, error => EndTimeError = error);

    partial void OnMatchTypeChanged(Choice<MatchKind> value)
    {
        if (value.Value is { } matchType)
        {
            StoreUnlessShowing(nameof(MatchType), report => report.MatchType = matchType, ShowStoredOnError);
        }
    }

    partial void OnSuddenVictoryChanged(bool value) =>
        StoreUnlessShowing(nameof(SuddenVictory), report => report.SuddenVictory = value, ShowStoredOnError);

    partial void OnRefereeNameChanged(string? value) =>
        StoreUnlessShowing(nameof(RefereeName), report => report.RefereeName = value, error => RefereeNameError = error);

    partial void OnVenueNameChanged(string? value) =>
        StoreUnlessShowing(nameof(VenueName), report => report.VenueName = value, error => VenueNameError = error);

    partial void OnTownChanged(string? value) =>
        StoreUnlessShowing(nameof(Town), report => report.Town = value, error => TownError = error);

    partial void OnLaneCountChanged(decimal? value) =>
        StoreUnlessShowing(nameof(LaneCount), report => report.LaneCount = ToInt(value), error => LaneCountError = error);

    partial void OnLaneCertificationValidUntilChanged(DateTime? value) =>
        StoreUnlessShowing(nameof(LaneCertificationValidUntil),
            report => report.LaneCertificationValidUntil = value is { } date ? DateOnly.FromDateTime(date) : null, _ => { });

    partial void OnLaneClassificationChanged(Choice<LaneClassification> value) =>
        StoreUnlessShowing(nameof(LaneClassification), report => report.LaneClassification = value.Value, _ => { });

    partial void OnLaneSurfaceChanged(Choice<LaneSurface> value) =>
        StoreUnlessShowing(nameof(LaneSurface), report => report.LaneSurface = value.Value, _ => { });

    partial void OnPinMaterialChanged(string? value) =>
        StoreUnlessShowing(nameof(PinMaterial), report => report.PinMaterial = value, error => PinMaterialError = error);

    /// <summary>
    /// "Now": the time of the PC as start time, as in the Excel tool (Q87)
    /// </summary>
    [RelayCommand]
    private void SetStartTimeNow() => StartTime = TimeInput.Format(Now());

    [RelayCommand]
    private void SetEndTimeNow() => EndTime = TimeInput.Format(Now());

    /// <summary>
    /// copies names, age groups and league data again from the master data (Q53)
    /// </summary>
    [RelayCommand]
    private async Task RefreshMasterDataAsync()
    {
        IsRefreshSuggested = false;
        Notice = null;
        try
        {
            Change((session, report) => report.RefreshMasterData(session.Query<AgeGroup>().ToList()), () =>
            {
                _log.LogInformation("Master data of match report {Id} copied again", ReportId);
                Notice = new Localized("GameDataView.MasterDataRefreshed");
            });
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Master data of match report {Id} not copied again: {Error}", ReportId, exception.Error);
            await _dialogs.ShowAsync(new MessageBoxViewModel(
                MessageBoxKind.Warning, CannotRefreshTitle, exception.ToLocalizable(), [MessageBoxButton.Ok()]));
            Reload();
        }
    }

    /// <summary>
    /// "Not now": hides the suggestion; the action stays available in the area
    /// </summary>
    [RelayCommand]
    private void DismissRefresh() => IsRefreshSuggested = false;

    private void ShowReport(MatchReport report)
    {
        ReportId = report.Id;
        IsEditable = report.State == MatchReportState.InProgress;

        var host = report.HostTeam;
        var guest = report.GuestTeam;
        var choices = LoadChoices(report.League.Season.Id, report.League.Id);
        var teams = choices.Teams.ToList();
        foreach (var team in new[] { host.Team, guest.Team })
        {
            if (teams.All(choice => choice.Id != team.Id))
            {
                teams.Add(new LeagueTeamInfo(team.Id, team.Name, team.Club.Name));
            }
        }

        if (LeagueError is null)
        {
            Leagues = Same(Leagues, choices.Leagues);
            League = Leagues.FirstOrDefault(choice => choice.Id == report.League.Id);
        }
        if (HostTeamError is null)
        {
            HostTeams = Same(HostTeams, [.. teams.Where(team => team.Id != guest.Team.Id)]);
            HostTeam = HostTeams.FirstOrDefault(team => team.Id == host.Team.Id);
        }
        if (GuestTeamError is null)
        {
            GuestTeams = Same(GuestTeams, [.. teams.Where(team => team.Id != host.Team.Id)]);
            GuestTeam = GuestTeams.FirstOrDefault(team => team.Id == guest.Team.Id);
        }
        HostTeamName = host.TeamName;
        GuestTeamName = guest.TeamName;
        IsHostTeamFixed = host.Positions.Any(position => !position.IsEmpty);
        IsGuestTeamFixed = guest.Positions.Any(position => !position.IsEmpty);

        if (DateError is null)
        {
            Date = report.Date.ToDateTime(TimeOnly.MinValue);
        }
        if (MatchNumberError is null)
        {
            MatchNumber = report.MatchNumber;
        }
        if (MatchDayError is null)
        {
            MatchDay = report.MatchDay;
        }
        if (StartTimeError is null)
        {
            StartTime = TimeInput.Format(report.StartTime);
        }
        if (EndTimeError is null)
        {
            EndTime = TimeInput.Format(report.EndTime);
        }
        MatchType = Choice<MatchKind>.For(report.MatchType);
        CanHaveSuddenVictory = report.Rules.HasSuddenVictory;
        SuddenVictory = report.SuddenVictory;
        if (RefereeNameError is null)
        {
            RefereeName = report.RefereeName;
        }
        GameSystemSummary = new Localized(
            "NewMatchReportView.GameSystemSummary", new Localized($"GameSystem.{report.GameSystem}"), report.PlayersPerTeam);
        AssociationName = report.AssociationName;

        if (VenueNameError is null)
        {
            VenueName = report.VenueName;
        }
        if (TownError is null)
        {
            Town = report.Town;
        }
        if (LaneCountError is null)
        {
            LaneCount = report.LaneCount;
        }
        LaneCertificationValidUntil = report.LaneCertificationValidUntil?.ToDateTime(TimeOnly.MinValue);
        LaneClassification = Choice<LaneClassification>.For(report.LaneClassification);
        LaneSurface = Choice<LaneSurface>.For(report.LaneSurface);
        if (PinMaterialError is null)
        {
            PinMaterial = report.PinMaterial;
        }
        VenueSummary = GetVenueSummary(report);

        DurationHint = GetDurationHint(report);
        MissingCount = (report.StartTime is null ? 1 : 0) + (report.EndTime is null ? 1 : 0);
        Warnings = [.. MatchReportWarnings.Find(report, _time.GetLocalToday())
            .Where(warning => AreaWarnings.Contains(warning.Code))
            .Select(warning => new Localized($"{nameof(WarningCode)}.{warning.Code}", [.. warning.Arguments]))];
    }

    /// <summary>
    /// the leagues of the season and the active teams registered in the league; loaded again only when the league
    /// changes
    /// </summary>
    private (IReadOnlyList<EntityChoice> Leagues, IReadOnlyList<LeagueTeamInfo> Teams) LoadChoices(Guid seasonId, Guid leagueId)
    {
        if (_choices is { } cached && cached.LeagueId == leagueId)
        {
            return (cached.Leagues, cached.Teams);
        }

        using var session = Database.OpenSession();
        var leagues = session.Query<League>()
            .Where(league => league.Season.Id == seasonId)
            .Select(league => new
            {
                league.Id,
                league.Name,
                AssociationName = league.Association.Abbreviation ?? league.Association.Name,
            })
            .ToList()
            .Select(league => LeagueChoices.Create(league.Id, league.Name, league.AssociationName))
            .OrderBy(choice => choice.Name, LeagueChoices.ByName)
            .ToList();
        IReadOnlyList<LeagueTeamInfo> teams = [.. LeagueChoices.LoadTeams(session, seasonId)[leagueId]];
        _choices = (leagueId, leagues, teams);
        return (leagues, teams);
    }

    private static ILocalizable? GetVenueSummary(MatchReport report)
    {
        var parts = new List<ILocalizable>();
        if (report.VenueName is { } name)
        {
            parts.Add(new NotLocalized(name));
        }
        if (report.LaneCount is { } lanes)
        {
            parts.Add(new LocalizedPlural("GameDataView.LaneCount", lanes));
        }
        return parts.Count == 0 ? null : new LocalizedJoin(", ", parts);
    }

    /// <summary>
    /// e.g. "Duration 2:35 h · pure playing time about 2:08 h"
    /// </summary>
    private static ILocalizable? GetDurationHint(MatchReport report)
    {
        if (report.Duration is not { } duration)
        {
            return null;
        }

        var parts = new List<ILocalizable>
        {
            report.EndsNextDay
                ? new Localized("GameDataView.DurationNextDay", FormatDuration(duration))
                : new Localized("GameDataView.Duration", FormatDuration(duration)),
        };
        if (report.LaneCount is { } lanes)
        {
            parts.Add(new Localized("GameDataView.PlayingTime",
                FormatDuration(report.Rules.EstimatePlayingTime(report.PlayersPerTeam, lanes))));
        }
        return new LocalizedJoin(" · ", parts);
    }

    private static string FormatDuration(TimeSpan duration) =>
        string.Create(CultureInfo.InvariantCulture, $"{(int)duration.TotalHours}:{duration.Minutes:00}");

    private static int? ToInt(decimal? value) => value is { } number ? (int)decimal.Round(number) : null;

    /// <summary>
    /// keeps the shown list if its entries did not change, so a selection list does not lose its selection
    /// </summary>
    private static IReadOnlyList<T> Same<T>(IReadOnlyList<T> shown, IReadOnlyList<T> loaded) =>
        shown.SequenceEqual(loaded) ? shown : loaded;

    private TimeOnly Now()
    {
        var now = TimeOnly.FromDateTime(_time.GetLocalNow().DateTime);
        return new TimeOnly(now.Hour, now.Minute);
    }

    private void StoreTeam(MatchSide side, LeagueTeamInfo? value, Action<ILocalizable?> setError)
    {
        if (IsShowing || value is null)
        {
            return;
        }
        Store($"{side}Team", (session, report) => report.GetTeam(side).Team = session.Get<Team>(value.Id), setError);
    }

    private void StoreTime(string field, string? text, Action<MatchReport, TimeOnly?> assign, Action<ILocalizable?> setError)
    {
        if (IsShowing)
        {
            return;
        }
        if (!TimeInput.TryParse(text, out var time))
        {
            setError(new Localized("GameDataView.TimeInvalid"));
            return;
        }
        Store(field, (_, report) => assign(report, time), setError);
    }

    /// <summary>
    /// every stored change hides the notice of the last refresh of the master data
    /// </summary>
    protected override void Store(string field, Action<ISession, MatchReport> change, Action<ILocalizable?> setError,
        Action? committed = null)
    {
        Notice = null;
        base.Store(field, change, setError, committed);
    }

    /// <summary>
    /// a change after which the master data should be copied again
    /// </summary>
    private void SuggestRefresh() => IsRefreshSuggested = true;

    /// <summary>
    /// error handler of a choice without an error text (check box, list): shows the stored value again,
    /// e.g. after the report was finished elsewhere
    /// </summary>
    private void ShowStoredOnError(ILocalizable? error)
    {
        if (error is not null)
        {
            ShowStored();
        }
    }

    private IEnumerable<(string Label, ILocalizable Error)> PendingFields()
    {
        (string Label, ILocalizable? Error)[] fields =
        [
            ("GameDataView.League", LeagueError),
            ("MatchReportView.Host", HostTeamError),
            ("MatchReportView.Guest", GuestTeamError),
            ("GameDataView.Date", DateError),
            ("GameDataView.MatchNumber", MatchNumberError),
            ("GameDataView.MatchDay", MatchDayError),
            ("GameDataView.StartTime", StartTimeError),
            ("GameDataView.EndTime", EndTimeError),
            ("GameDataView.RefereeName", RefereeNameError),
            ("VenueForm.Name", VenueNameError),
            ("VenueForm.Town", TownError),
            ("VenueForm.LaneCount", LaneCountError),
            ("VenueForm.PinMaterial", PinMaterialError),
        ];
        foreach (var (label, error) in fields)
        {
            if (error is not null)
            {
                yield return (label, error);
            }
        }
    }

    private void ClearErrors()
    {
        LeagueError = null;
        HostTeamError = null;
        GuestTeamError = null;
        DateError = null;
        MatchNumberError = null;
        MatchDayError = null;
        StartTimeError = null;
        EndTimeError = null;
        RefereeNameError = null;
        VenueNameError = null;
        TownError = null;
        LaneCountError = null;
        PinMaterialError = null;
    }
}
