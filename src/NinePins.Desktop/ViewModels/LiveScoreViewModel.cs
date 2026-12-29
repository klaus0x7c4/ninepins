using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// live score of one match report for a projector or a second monitor (ADR-0022, Q95–Q105): team band, info
/// line, one row per position with host and guest mirrored, team totals; read-only. Shows the stored report and
/// follows every stored change (<see cref="MatchReportNotifier"/>); nothing is calculated here, the figures come
/// from <see cref="MatchReport.Score"/>.
/// </summary>
public sealed partial class LiveScoreViewModel : ViewModelBase
{
    private readonly Database _database;
    private readonly MatchReportNotifier _notifier;
    private readonly TimeProvider _time;
    private readonly AppSettings _settings;
    private readonly ILogger<LiveScoreViewModel> _log;
    private bool _isSubscribed;
    private Guid? _hostLogoId;
    private Guid? _guestLogoId;

    public LiveScoreViewModel(
        Database database,
        MatchReportNotifier notifier,
        TimeProvider time,
        AppSettings settings,
        ILogger<LiveScoreViewModel> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(notifier);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _notifier = notifier;
        _time = time;
        _settings = settings;
        _log = log;
        IsDarkLook = settings.IsLiveScoreDark;
    }

    /// <summary>
    /// the report was deleted: its window closes (Q104)
    /// </summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// id of the shown report; set by <see cref="Open"/>, never changes afterwards (Q104)
    /// </summary>
    public Guid ReportId { get; private set; }

    /// <summary>
    /// title bar: "Live score – host : guest", so several windows can be told apart in the taskbar (Q104)
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? WindowTitle { get; private set; }

    /// <summary>
    /// dark look instead of the light default, chosen in the context menu of the window (Q100, Q105);
    /// new windows open with the look chosen last (ADR-0024)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLightLook))]
    public partial bool IsDarkLook { get; set; }

    /// <summary>
    /// the light look (default); for the radio item of the context menu
    /// </summary>
    public bool IsLightLook
    {
        get => !IsDarkLook;
        set
        {
            // the radio item that is unchecked by the other one does not change the look
            if (value)
            {
                IsDarkLook = false;
            }
        }
    }

    /// <summary>
    /// 120 throws: sets with set points and match points; otherwise (100/200 throws) the pins decide
    /// </summary>
    [ObservableProperty]
    public partial bool HasSetPoints { get; private set; }

    /// <summary>
    /// six players per team: smaller rows than with four
    /// </summary>
    [ObservableProperty]
    public partial bool HasSixPlayers { get; private set; }

    [ObservableProperty]
    public partial LiveScoreTeam? Host { get; private set; }

    [ObservableProperty]
    public partial LiveScoreTeam? Guest { get; private set; }

    /// <summary>
    /// logo of the host club (PNG, ADR-0017) at the outer edge of the team band on a light plate (Q107); null
    /// without a logo. The current logo of the club, not a copy in the report: a finished report shows the logo
    /// the club has today.
    /// </summary>
    [ObservableProperty]
    public partial byte[]? HostLogo { get; private set; }

    /// <summary>
    /// logo of the guest club, see <see cref="HostLogo"/>
    /// </summary>
    [ObservableProperty]
    public partial byte[]? GuestLogo { get; private set; }

    /// <summary>
    /// in the middle of the team band: the match points (120 throws) or the total pins, e.g. "2 : 4"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Score { get; private set; }

    /// <summary>
    /// below the score, e.g. "MP · intermediate score"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? ScoreLabel { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLive))]
    public partial LiveScoreState State { get; private set; }

    /// <summary>
    /// results are still missing: the pill blinks
    /// </summary>
    public bool IsLive => State == LiveScoreState.Live;

    /// <summary>
    /// date, start, venue, league, match day, game system
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Info { get; private set; }

    /// <summary>
    /// the players, in the layout of the game system
    /// </summary>
    [ObservableProperty]
    public partial LiveScoreTableViewModel? Table { get; private set; }

    /// <summary>
    /// total pins of both teams, e.g. "2345 : 2301"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? TotalPins { get; private set; }

    /// <summary>
    /// pin difference over the lanes entered on both sides (Q84), e.g. "+45"; "–" while none is comparable
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Difference { get; private set; }

    /// <summary>
    /// 120 throws: "Difference +45 for KSV I"; 100/200 throws: "for KSV I (comparable lanes)"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? DifferenceText { get; private set; }

    /// <summary>
    /// the additional match points for the team total pins (120 throws, once all results are entered)
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? AdditionalMatchPoints { get; private set; }

    /// <summary>
    /// "14 of 32 sets played"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? LanesPlayed { get; private set; }

    /// <summary>
    /// "As of 15:12 · updates with every input"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? UpdatedAt { get; private set; }

    /// <summary>
    /// shows the report and follows its stored changes until <see cref="Close"/>
    /// </summary>
    /// <exception cref="InvalidOperationException">already opened, or the report does not exist</exception>
    public void Open(Guid reportId)
    {
        if (_isSubscribed)
        {
            throw new InvalidOperationException("The live score shows a report already");
        }

        ReportId = reportId;
        using (var session = _database.OpenSession())
        {
            var report = session.Get<MatchReport>(reportId)
                ?? throw new InvalidOperationException($"Match report {reportId} not found");
            Show(report);
        }
        _notifier.Changed += OnReportChanged;
        _notifier.Deleted += OnReportDeleted;
        _notifier.ClubChanged += OnClubChanged;
        _isSubscribed = true;
    }

    partial void OnIsDarkLookChanged(bool value) => _settings.IsLiveScoreDark = value;

    /// <summary>
    /// stops following the report; called when the window is closed
    /// </summary>
    public void Close()
    {
        _notifier.Changed -= OnReportChanged;
        _notifier.Deleted -= OnReportDeleted;
        _notifier.ClubChanged -= OnClubChanged;
        _isSubscribed = false;
    }

    private void OnReportChanged(object? sender, Guid reportId)
    {
        if (reportId == ReportId)
        {
            Reload();
        }
    }

    private void OnClubChanged(object? sender, EventArgs e) => Reload();

    /// <summary>
    /// loads the report in a short session of its own (ADR-0022); an error is only logged and the window keeps
    /// what it shows: the change is stored already, the input in the main window must not fail
    /// </summary>
    private void Reload()
    {
        try
        {
            using var session = _database.OpenSession();
            if (session.Get<MatchReport>(ReportId) is { } report)
            {
                Show(report);
            }
            else
            {
                CloseRequested?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception exception)
        {
            _log.LogError(exception, "Live score of match report {Id} not updated", ReportId);
        }
    }

    private void OnReportDeleted(object? sender, Guid reportId)
    {
        if (reportId == ReportId)
        {
            CloseRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Show(MatchReport report)
    {
        var score = report.Score();
        var rules = report.Rules;
        var hostTeam = report.HostTeam;
        var guestTeam = report.GuestTeam;
        HasSetPoints = score.Host.SetPoints is not null;
        HasSixPlayers = report.PlayersPerTeam > 4;
        WindowTitle = new Localized("LiveScoreWindow.Title", hostTeam.TeamName, guestTeam.TeamName);
        Host = Team(hostTeam.TeamName, score.Host);
        Guest = Team(guestTeam.TeamName, score.Guest);
        HostLogo = Logo(hostTeam.Team.Club.Logo, HostLogo, ref _hostLogoId);
        GuestLogo = Logo(guestTeam.Team.Club.Logo, GuestLogo, ref _guestLogoId);
        State = report.IsAborted ? LiveScoreState.Aborted
            : score.IsComplete || report.IsFinished ? LiveScoreState.Final
            : LiveScoreState.Live;

        // a draw decided by Sudden Victory: its result or "open" instead of "final score" (Q118)
        var stateLabel = (report.IsAborted ? null : ScoreBarViewModel.SuddenVictoryResult(report, score)) ?? new Localized(State switch
        {
            LiveScoreState.Aborted => "LiveScoreView.AbortedScore",
            LiveScoreState.Final => "LiveScoreView.FinalScore",
            _ => "LiveScoreView.IntermediateScore",
        });
        if (HasSetPoints)
        {
            Score = new Localized("LiveScoreView.PointsScore",
                score.IsComplete ? score.Host.MatchPoints : score.Host.DuelMatchPoints,
                score.IsComplete ? score.Guest.MatchPoints : score.Guest.DuelMatchPoints);
            ScoreLabel = new Localized("LiveScoreView.ScoreLabel", new Localized("LiveScoreView.MatchPointsUnit"), stateLabel);
        }
        else
        {
            Score = new Localized("LiveScoreView.PinsScore", score.Host.Totals.TotalPins, score.Guest.Totals.TotalPins);
            ScoreLabel = new Localized("LiveScoreView.ScoreLabel", new Localized("LiveScoreView.PinsUnit"), stateLabel);
        }

        Info = InfoLine(report);
        var guestPositions = guestTeam.Positions;
        IReadOnlyList<LiveScoreRow> rows = [.. hostTeam.Positions.Select((position, index) => new LiveScoreRow(
            Player(position, score.Host.Positions[index], score.Guest.Positions[index], rules),
            Player(guestPositions[index], score.Guest.Positions[index], score.Host.Positions[index], rules)))];
        Table = HasSetPoints ? new LiveScore120TableViewModel(rows) : new LiveScoreTotalPinsTableViewModel(rows);

        TotalPins = new Localized("LiveScoreView.PinsScore", score.Host.Totals.TotalPins, score.Guest.Totals.TotalPins);
        var difference = PinDifference.ForTeams(hostTeam.GetLaneResults(), guestTeam.GetLaneResults());
        Difference = difference switch
        {
            null => new Localized("LiveScoreView.NoValue"),
            0 => new Localized("LiveScoreView.DifferenceEven"),
            > 0 => new Localized("LiveScoreView.DifferencePlus", difference),
            _ => new Localized("LiveScoreView.DifferenceMinus", -difference),
        };
        var leadingTeam = difference switch
        {
            > 0 => hostTeam.TeamName,
            < 0 => guestTeam.TeamName,
            _ => null,
        };
        DifferenceText = HasSetPoints
            ? DifferenceLine(difference, leadingTeam)
            : LeadLine(difference, leadingTeam);
        AdditionalMatchPoints = HasSetPoints ? AdditionalLine(score, hostTeam.TeamName, guestTeam.TeamName) : null;
        LanesPlayed = LanesPlayedLine(report);
        UpdatedAt = new Localized("LiveScoreView.UpdatedAt", TimeOnly.FromDateTime(_time.GetLocalNow().DateTime));
    }

    private ILocalizable? DifferenceLine(int? difference, string? leadingTeam)
    {
        if (difference is null)
        {
            return null;
        }
        return leadingTeam is null
            ? new Localized("LiveScoreView.DifferenceLine", Difference)
            : new Localized("LiveScoreView.DifferenceFor", Difference, leadingTeam);
    }

    /// <summary>
    /// below the large difference of the 100/200 systems: who leads; while results are missing, only lanes entered
    /// on both sides are compared
    /// </summary>
    private ILocalizable? LeadLine(int? difference, string? leadingTeam)
    {
        if (difference is null)
        {
            return null;
        }
        ILocalizable lead = leadingTeam is null
            ? new Localized("LiveScoreView.Level")
            : new Localized("LiveScoreView.LeadFor", leadingTeam);
        return State == LiveScoreState.Live ? new Localized("LiveScoreView.ComparableLanes", lead) : lead;
    }

    private static ILocalizable AdditionalLine(MatchScore score, string hostName, string guestName)
    {
        if (score.Host.AdditionalMatchPoints is not { } host || score.Guest.AdditionalMatchPoints is not { } guest)
        {
            return new Localized("LiveScoreView.AdditionalPending");
        }
        return host == guest ? new Localized("LiveScoreView.AdditionalEven", host, guest)
            : host > guest ? new Localized("LiveScoreView.AdditionalFor", host, hostName)
            : new Localized("LiveScoreView.AdditionalFor", guest, guestName);
    }

    private static ILocalizable LanesPlayedLine(MatchReport report)
    {
        var (entered, total) = report.LaneProgress();
        return entered < total || total == 0
            ? new Localized($"LiveScoreView.LanesPlayed.{report.GameSystem}", entered, total)
            : new Localized($"LiveScoreView.AllLanesPlayed.{report.GameSystem}", total);
    }

    private static ILocalizable InfoLine(MatchReport report)
    {
        var parts = new List<ILocalizable> { new Localized("LiveScoreView.Date", report.Date) };
        if (report.StartTime is { } start)
        {
            parts.Add(new Localized("LiveScoreView.Start", start));
        }
        if (!string.IsNullOrWhiteSpace(report.VenueName))
        {
            parts.Add(new NotLocalized(report.VenueName));
        }
        if (!string.IsNullOrWhiteSpace(report.LeagueName))
        {
            parts.Add(new NotLocalized(report.LeagueName));
        }
        if (report.MatchDay is { } matchDay)
        {
            parts.Add(new Localized("LiveScoreView.MatchDay", matchDay));
        }
        parts.Add(new Localized($"GameSystem.{report.GameSystem}"));
        return new LocalizedJoin(" · ", parts);
    }

    /// <summary>
    /// "J. Hofmann" or "J. Hofmann / R. Lange" with a substitute (Q99, Q106); null for an empty position
    /// </summary>
    private static string? ShortNames(MatchPosition position)
    {
        if (position.StartingPlayer is not { } player)
        {
            return null;
        }
        return position.Substitute is { } substitute
            ? $"{ShortName(player)} / {ShortName(substitute)}"
            : ShortName(player);
    }

    /// <summary>
    /// the initials of the first names and the full last name, with the stand-in tag (Q31, Q106), e.g.
    /// "H.-P. Becker [E]"; the last name is what is read from a distance
    /// </summary>
    internal static string ShortName(MatchPlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);

        var name = $"{Initials(player.FirstName)} {player.LastName}".Trim();
        return PlayerInfoText.StandInTag(player.StandIn) is { } tag ? $"{name} {tag}" : name;
    }

    /// <summary>
    /// "Hans-Peter" → "H.-P.", "Anna Lena" → "A. L."
    /// </summary>
    internal static string Initials(string firstName)
    {
        ArgumentNullException.ThrowIfNull(firstName);

        return string.Join(" ", firstName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(word => string.Join("-", word.Split('-', StringSplitOptions.RemoveEmptyEntries)
                .Select(part => $"{part[0]}."))));
    }

    /// <summary>
    /// the content of a club logo; the content shown so far while the logo is the same, so the view does not decode
    /// it again with every input (an <see cref="Image"/> is immutable, a changed logo is a new one)
    /// </summary>
    /// <param name="shownId">id of the logo shown so far; updated</param>
    private static byte[]? Logo(Image? logo, byte[]? shown, ref Guid? shownId)
    {
        if (logo?.Id == shownId)
        {
            return shown;
        }
        shownId = logo?.Id;
        return logo?.Content.ToArray();
    }

    private static LiveScoreTeam Team(string name, TeamScore score) =>
        new(name, score.Totals.FullPins, score.Totals.ClearingPins, score.Totals.Misses, score.SetPoints, score.DuelMatchPoints);

    /// <param name="own">scoring of the position</param>
    /// <param name="opponent">scoring of the opposite position</param>
    private static LiveScorePlayer Player(MatchPosition position, PositionScore own, PositionScore opponent, GameSystemRules rules)
    {
        if (position.GetLaneResults() is not { } lanes)
        {
            return new LiveScorePlayer
            {
                Name = null,
                Lanes = [.. Enumerable.Repeat(LiveScoreCell.NotPlayed, rules.LaneCount)],
            };
        }

        var anyEntered = lanes.Any(lane => lane is not null);
        var cells = lanes.Select((lane, index) => Lane(lane, own.LaneSetPoints?[index], opponent.LaneSetPoints?[index]));
        var anyDecided = own.LaneSetPoints?.Any(points => points is not null) == true;
        return new LiveScorePlayer
        {
            Name = ShortNames(position),
            HasSubstitute = position.Substitute is not null,
            Throws = anyEntered ? position.Throws : null,
            FullPins = anyEntered ? own.Totals.FullPins : null,
            ClearingPins = anyEntered ? own.Totals.ClearingPins : null,
            Misses = anyEntered ? own.Totals.Misses : null,
            TotalPins = anyEntered ? own.Totals.TotalPins : null,
            Lanes = [.. cells],
            SetPoints = anyDecided ? own.SetPoints : null,
            MatchPoints = new LiveScoreCell(own.MatchPoints, LiveScoreCell.Compare(own.MatchPoints, opponent.MatchPoints)),
        };
    }

    /// <summary>
    /// a set (lane) of a position: won/draw/lost from the set points of both sides (Q96)
    /// </summary>
    private static LiveScoreCell Lane(LaneResult? lane, decimal? ownPoints, decimal? opponentPoints)
    {
        if (lane is null)
        {
            return LiveScoreCell.NotPlayed;
        }
        var outcome = LiveScoreCell.Compare(ownPoints, opponentPoints);
        return new LiveScoreCell(lane.TotalPins, outcome == LaneOutcome.NotPlayed ? LaneOutcome.OpponentMissing : outcome);
    }
}

/// <summary>
/// state of the shown report, as a pill in the info line of the live score window
/// </summary>
public enum LiveScoreState
{
    /// <summary>
    /// results are still missing
    /// </summary>
    Live,

    /// <summary>
    /// all results are entered or the report is finished
    /// </summary>
    Final,

    /// <summary>
    /// the match was abandoned (Q94): the score at the abort
    /// </summary>
    Aborted,
}
