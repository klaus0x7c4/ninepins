using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// area "Results" of the report page (ADR-0020, Q84): one card per duel (120 throws) or pairing (100/200 throws),
/// host left, guest right, the lanes as rows. Full pins, total pins and misses are entered in any order; a lane is
/// stored in a session of its own as soon as its three values are complete and valid, the scoring is updated from
/// any partial state. Incomplete or invalid input stays here and is marked.
/// </summary>
public sealed partial class ResultsViewModel : MatchReportAreaViewModel
{
    private readonly TallySheetDocument _tallySheet;
    private readonly MatchDocumentOpener _opener;
    private readonly TimeProvider _time;
    private readonly ILogger<ResultsViewModel> _log;
    private GameSystem _gameSystem;

    public ResultsViewModel(Database database, TallySheetDocument tallySheet, MatchDocumentOpener opener,
        TimeProvider time, ILogger<ResultsViewModel> log)
        : base(database, log)
    {
        ArgumentNullException.ThrowIfNull(tallySheet);
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _tallySheet = tallySheet;
        _opener = opener;
        _time = time;
        _log = log;
    }

    /// <summary>
    /// raised when the user wants to fill an empty position in the line-up
    /// </summary>
    public event EventHandler? LineUpRequested;

    public override MatchReportArea Area => MatchReportArea.Results;

    [ObservableProperty]
    public partial IReadOnlyList<ResultDuel> Duels { get; private set; } = [];

    /// <summary>
    /// the card "Sudden Victory" below the duels is shown (Q118): the match ended in a draw a Sudden Victory decides,
    /// or rounds of a Sudden Victory are left from such a draw
    /// </summary>
    [ObservableProperty]
    public partial bool HasSuddenVictory { get; private set; }

    /// <summary>
    /// one row per stored round of the Sudden Victory and, while the draw is undecided, one for the next one
    /// </summary>
    public ObservableCollection<ResultSuddenVictoryRoundRow> SuddenVictoryRounds { get; } = [];

    /// <summary>
    /// the rounds of the Sudden Victory are left from a draw that no longer exists, e.g. after a lane result was corrected;
    /// they can be removed
    /// </summary>
    [ObservableProperty]
    public partial bool IsSuddenVictoryLeftOver { get; private set; }

    /// <summary>
    /// "Winner: KSV Musterstadt I"; null while undecided
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? SuddenVictoryWinner { get; private set; }

    /// <summary>
    /// a round has more pins than a team can score, e.g. after the lane count was lowered; null if not
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? SuddenVictoryPinsWarning { get; private set; }

    /// <summary>
    /// the pins of all rounds of the Sudden Victory added up (Q117); null with less than two rounds, where the sum
    /// would only repeat the first round
    /// </summary>
    [ObservableProperty]
    public partial int? SuddenVictoryHostPins { get; private set; }

    [ObservableProperty]
    public partial int? SuddenVictoryGuestPins { get; private set; }

    [ObservableProperty]
    public partial string? HostTeamName { get; private set; }

    [ObservableProperty]
    public partial string? GuestTeamName { get; private set; }

    /// <summary>
    /// at least one position has a player; results need a player on the position (Q85)
    /// </summary>
    [ObservableProperty]
    public partial bool HasPlayers { get; private set; }

    /// <summary>
    /// the game system has set points (120 throws)
    /// </summary>
    [ObservableProperty]
    public partial bool HasSetPoints { get; private set; }

    /// <summary>
    /// "Satz" or "Bahn" (Q93)
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? LaneHeader { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? Lead { get; private set; }

    [ObservableProperty]
    public partial bool IsEditable { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(IsComplete))]
    public partial int EnteredLanes { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(IsComplete))]
    public partial int TotalLanes { get; private set; }

    /// <summary>
    /// lanes with an error, not stored
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrors), nameof(ErrorText), nameof(IsComplete))]
    public partial int ErrorCount { get; private set; }

    /// <summary>
    /// unusual values of the stored lanes (Q65)
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarnings), nameof(WarningText))]
    public partial int WarningCount { get; private set; }

    /// <summary>
    /// badge of the area, e.g. "24/32"; a draw to decide by Sudden Victory counts as one more, open until decided
    /// (Q118)
    /// </summary>
    public string Progress => $"{EnteredLanes}/{TotalLanes}";

    public bool IsComplete => TotalLanes > 0 && EnteredLanes == TotalLanes && ErrorCount == 0;

    public bool HasErrors => ErrorCount > 0;

    public bool HasWarnings => WarningCount > 0;

    public ILocalizable ErrorText => new LocalizedPlural("ResultsView.ErrorCount", ErrorCount);

    public ILocalizable WarningText => new LocalizedPlural("ResultsView.WarningCount", WarningCount);

    /// <summary>
    /// input that is not stored: incomplete or invalid lanes
    /// </summary>
    public override bool HasPendingInput => Rows().Any(row => row.HasPendingInput) || SuddenVictoryRounds.Any(row => row.HasPendingInput);

    /// <summary>
    /// the lanes and rounds of the Sudden Victory with input that is not stored, e.g. "Host 1, 1. Satz: incomplete"
    /// </summary>
    public override IReadOnlyList<ILocalizable> GetPendingInput()
    {
        var lanes = Rows().Where(row => row.HasPendingInput).Select(row => new Localized(
            "ResultsView.PendingLane",
            new Localized($"MatchReportView.{row.Side}"),
            row.Position,
            row.Label,
            row.Error ?? new Localized("ResultsView.Incomplete")));
        var suddenVictories = SuddenVictoryRounds.Where(row => row.HasPendingInput).Select(row => new Localized(
            "ResultsView.PendingSuddenVictory", row.Label, row.Error ?? new Localized("ResultsView.Incomplete")));
        return [.. lanes, .. suddenVictories];
    }

    public override void DiscardPendingInput()
    {
        using var session = Database.OpenSession();
        Show(LoadReport(session), replaceInput: true);
    }

    /// <summary>
    /// shows the results of <paramref name="report"/>; input that is not stored is kept, also when the line-up
    /// changes, unless its position became empty
    /// </summary>
    public override void Show(MatchReport report) => Show(report, replaceInput: false);

    private void Show(MatchReport report, bool replaceInput)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (report.Id != ReportId || report.GameSystem != _gameSystem || report.PlayersPerTeam != Duels.Count)
        {
            Build(report);
            replaceInput = true;
        }

        var score = report.Score();
        var isEditable = report.State == MatchReportState.InProgress;
        var allWarnings = MatchReportWarnings.Find(report, _time.GetLocalToday());
        var warnings = allWarnings.Where(warning => warning.Lane is not null).ToList();
        // the report-level warnings of the Sudden Victory are shown in its card
        var suddenVictoryWarnings = allWarnings
            .Where(warning => warning.Code is WarningCode.SuddenVictoryNotNeeded or WarningCode.SuddenVictoryPinsTooHigh)
            .ToList();
        SuddenVictoryPinsWarning = suddenVictoryWarnings.FirstOrDefault(warning => warning.Code == WarningCode.SuddenVictoryPinsTooHigh)
            is { } pinsWarning
            ? new Localized($"{nameof(WarningCode)}.{pinsWarning.Code}", [.. pinsWarning.Arguments])
            : null;
        IsEditable = isEditable;
        HasPlayers = report.Teams.Any(team => team.Positions.Any(position => !position.IsEmpty));
        foreach (var duel in Duels)
        {
            var host = report.HostTeam.GetPosition(duel.Number);
            var guest = report.GuestTeam.GetPosition(duel.Number);
            ShowSide(duel.Host, host, score.Host.Positions[duel.Number - 1], warnings, isEditable, replaceInput);
            ShowSide(duel.Guest, guest, score.Guest.Positions[duel.Number - 1], warnings, isEditable, replaceInput);
            duel.Difference = DifferenceText(PinDifference.ForPosition(host.GetLaneResults(), guest.GetLaneResults()));
            var hostPoints = score.Host.Positions[duel.Number - 1].MatchPoints;
            var guestPoints = score.Guest.Positions[duel.Number - 1].MatchPoints;
            duel.MatchPoints = hostPoints is not null && guestPoints is not null
                ? new Localized("ResultsView.DuelMatchPoints", hostPoints, guestPoints)
                : null;
        }
        var (entered, total) = report.LaneProgress();
        if (score.IsSuddenVictoryDraw)
        {
            total++;
            entered += score.SuddenVictoryWinner is null ? 0 : 1;
        }
        (EnteredLanes, TotalLanes) = (entered, total);
        ShowSuddenVictory(report, score, isEditable, replaceInput);
        ErrorCount = Rows().Count(row => row.Error is not null) + SuddenVictoryRounds.Count(row => row.Error is not null);
        WarningCount = warnings.Count + suddenVictoryWarnings.Count;
    }

    /// <summary>
    /// the rows of the stored rounds of the Sudden Victory and, while the draw is undecided, a row for the next one;
    /// the rows are kept, so the focus stays in its field when a round is stored
    /// </summary>
    private void ShowSuddenVictory(MatchReport report, MatchScore score, bool isEditable, bool replaceInput)
    {
        var stored = report.SuddenVictoryRounds;
        var isLeftOver = stored.Count > 0 && !score.IsSuddenVictoryDraw;
        HasSuddenVictory = score.IsSuddenVictoryDraw || isLeftOver;
        IsSuddenVictoryLeftOver = isLeftOver;
        HostTeamName = report.HostTeam.TeamName;
        GuestTeamName = report.GuestTeam.TeamName;
        SuddenVictoryWinner = score.SuddenVictoryWinner is { } winner
            ? new Localized("ResultsView.SuddenVictoryWinner", report.GetTeam(winner).TeamName)
            : null;
        (SuddenVictoryHostPins, SuddenVictoryGuestPins) = stored.Count > 1 && report.SuddenVictoryPins is { } pins
            ? (pins.Host, pins.Guest)
            : ((int?)null, (int?)null);

        var count = stored.Count + (score.IsSuddenVictoryDraw && isEditable && score.SuddenVictoryWinner is null ? 1 : 0);
        if (replaceInput)
        {
            SuddenVictoryRounds.Clear();
        }
        // a row with input that is not stored stays while it can still be stored, like the lane rows; only the row of
        // the next round can be, a row behind it (the round before was removed) would be stored with a lower number
        var keepPending = isEditable && score is { IsSuddenVictoryDraw: true, SuddenVictoryWinner: null };
        while (SuddenVictoryRounds.Count > count
            && !(keepPending && SuddenVictoryRounds.Count == stored.Count + 1 && SuddenVictoryRounds[^1].HasPendingInput))
        {
            SuddenVictoryRounds.RemoveAt(SuddenVictoryRounds.Count - 1);
        }
        while (SuddenVictoryRounds.Count < count)
        {
            SuddenVictoryRounds.Add(new ResultSuddenVictoryRoundRow(SuddenVictoryRounds.Count + 1, OnSuddenVictoryInputChanged));
        }
        foreach (var row in SuddenVictoryRounds)
        {
            row.Show(row.Number <= stored.Count ? stored[row.Number - 1] : null, isEditable && !isLeftOver, replaceInput);
        }
    }

    /// <summary>
    /// stores a round of the Sudden Victory when both pins are entered; clearing both removes the last one
    /// </summary>
    private void OnSuddenVictoryInputChanged(ResultSuddenVictoryRoundRow row)
    {
        var pins = row.Evaluate();
        if (row.HasPendingInput || pins == row.Stored)
        {
            ShowStored();
            return;
        }
        if (pins is null && row.Number < SuddenVictoryRounds.Count(other => other.Stored is not null))
        {
            row.ShowStoreError(new Localized("ResultsView.SuddenVictoryNotLast"));
            ShowStored();
            return;
        }

        try
        {
            Change((_, report) =>
            {
                var stored = report.SuddenVictoryRounds;
                if (pins is not { } entered)
                {
                    report.RemoveLastSuddenVictoryRound();
                }
                else if (row.Number <= stored.Count)
                {
                    report.ChangeSuddenVictoryRound(stored[row.Number - 1], entered.Host, entered.Guest);
                }
                else
                {
                    report.AddSuddenVictoryRound(entered.Host, entered.Guest);
                }
            }, () => _log.LogInformation("Sudden Victory of match report {Id} changed", ReportId));
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Sudden Victory of match report {Id} not stored: {Error}", ReportId, exception.Error);
            row.ShowStoreError(exception.ToLocalizable());
            ShowStored();
        }
    }

    /// <summary>
    /// removes the rounds of the Sudden Victory left from a draw that no longer exists
    /// </summary>
    [RelayCommand]
    private void RemoveSuddenVictoryRounds()
    {
        try
        {
            Change((_, report) => report.RemoveSuddenVictoryRounds(),
                () => _log.LogInformation("Sudden Victory of match report {Id} removed", ReportId));
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Sudden Victory of match report {Id} not removed: {Error}", ReportId, exception.Error);
            Reload();
        }
    }

    /// <summary>
    /// "the player did not play": 0 / 0 / 0 on every lane of a named player of a team playing short (Q57)
    /// </summary>
    [RelayCommand]
    private void DidNotPlay(ResultSide side)
    {
        ArgumentNullException.ThrowIfNull(side);

        try
        {
            Change((_, report) =>
            {
                var position = report.GetTeam(side.Side).GetPosition(side.Position);
                for (var lane = 1; lane <= report.Rules.LaneCount; lane++)
                {
                    position.SetLaneResult(lane, LaneResult.Zero);
                }
            }, () => _log.LogInformation("Results of match report {Id} changed", ReportId));
        }
        catch (DomainValidationException exception)
        {
            // e.g. the report was finished on another page: the stored state is shown again
            _log.LogWarning("Results of match report {Id} not changed: {Error}", ReportId, exception.Error);
            Reload();
        }
    }

    /// <summary>
    /// prints the tally sheet or opens it as PDF, in every state of the report (Q85)
    /// </summary>
    [RelayCommand]
    private Task PrintTallySheetAsync() =>
        _opener.PrintAsync(_tallySheet, ReportId, new Localized("ResultsView.PrintTallySheet"), ShowPdfStatus);

    [RelayCommand]
    private void ShowLineUp() => LineUpRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// stores the lane if its input is complete and valid, removes it if all three values are empty; otherwise
    /// the input stays marked
    /// </summary>
    private void OnLaneInputChanged(ResultLaneRow row)
    {
        var input = row.Evaluate(GameSystemRules.For(_gameSystem));
        if (input.IsPending || Equals(input.Result, row.Stored))
        {
            ShowStored();
            return;
        }

        try
        {
            Change((_, report) => report.GetTeam(row.Side).GetPosition(row.Position).SetLaneResult(row.Lane, input.Result),
                () => _log.LogInformation("Results of match report {Id} changed", ReportId));
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Lane of match report {Id} not stored: {Error}", ReportId, exception.Error);
            row.ShowStoreError(exception);
            ShowStored();
        }
    }

    /// <summary>
    /// creates the cards per position; they are kept for the report and its game system, so the focus stays in
    /// its field when a lane is stored and input that is not stored survives a change of the line-up
    /// </summary>
    private void Build(MatchReport report)
    {
        ReportId = report.Id;
        _gameSystem = report.GameSystem;
        var rules = report.Rules;
        var system = report.GameSystem;
        var hasSetPoints = report.Score().Host.SetPoints is not null;
        var laneHeader = new Localized($"ResultsView.LaneHeader.{system}");
        HasSetPoints = hasSetPoints;
        LaneHeader = laneHeader;
        Lead = new Localized($"ResultsView.Lead.{system}");

        ResultSide CreateSide(MatchPosition position)
        {
            var side = position.MatchTeam.Side;
            var lanes = Enumerable.Range(1, rules.LaneCount)
                .Select(lane => new ResultLaneRow(side, position.Number, lane, new Localized($"ResultsView.Lane.{system}", lane), OnLaneInputChanged))
                .ToList();
            return new ResultSide(
                side,
                position.Number,
                new Localized("ResultsView.SideTag", new Localized($"MatchReportView.{side}"), position.Number),
                laneHeader,
                hasSetPoints,
                lanes,
                new Localized($"ResultsView.DidNotPlay.{system}"),
                DidNotPlayCommand,
                ShowLineUpCommand);
        }

        Duels = [.. Enumerable.Range(1, report.PlayersPerTeam).Select(number => new ResultDuel(
            number,
            new Localized($"ResultsView.Duel.{system}", number),
            CreateSide(report.HostTeam.GetPosition(number)),
            CreateSide(report.GuestTeam.GetPosition(number))))];
    }

    private static void ShowSide(ResultSide side, MatchPosition position, PositionScore score,
        IReadOnlyList<MatchReportWarning> warnings, bool isEditable, bool replaceInput)
    {
        var hasPlayer = !position.IsEmpty;
        side.Names = Names(position);
        side.Info = Info(position);
        // input on a position without a player cannot be stored
        replaceInput |= !hasPlayer;
        var messages = new List<ResultMessage>();
        foreach (var row in side.Lanes)
        {
            var laneWarnings = warnings
                .Where(warning => warning.Side == side.Side && warning.Position == side.Position && warning.Lane == row.Lane)
                .ToList();
            row.Show(
                position.GetLaneResult(row.Lane),
                score.LaneSetPoints?[row.Lane - 1],
                isEditable && hasPlayer,
                [.. laneWarnings.Select(warning => warning.Code)],
                replaceInput);
            if (row.Error is { } error)
            {
                messages.Add(new ResultMessage(new Localized("ResultsView.LaneMessage", row.Label, error), IsError: true, IsWarning: false));
            }
            else if (row.IsIncomplete)
            {
                messages.Add(new ResultMessage(
                    new Localized("ResultsView.LaneMessage", row.Label, new Localized("ResultsView.Incomplete")), IsError: false, IsWarning: false));
            }
            messages.AddRange(laneWarnings.Select(warning => new ResultMessage(
                new Localized("ResultsView.LaneWarning", row.Label, new Localized($"{nameof(WarningCode)}.{warning.Code}", [.. warning.Arguments])),
                IsError: false,
                IsWarning: true)));
        }
        side.Messages = messages;

        var anyStored = position.Lanes.Count > 0;
        var totals = score.Totals;
        side.TotalFullPins = anyStored ? new Localized("MatchReportView.PinsValue", totals.FullPins) : null;
        side.TotalTotalPins = anyStored ? new Localized("MatchReportView.PinsValue", totals.TotalPins) : null;
        side.TotalMisses = anyStored ? new Localized("MatchReportView.PinsValue", totals.Misses) : null;
        side.TotalClearingPins = anyStored ? new Localized("MatchReportView.PinsValue", totals.ClearingPins) : null;
        side.TotalSetPoints = anyStored && score.SetPoints is { } setPoints ? new Localized("MatchReportView.PointsValue", setPoints) : null;
        side.Placement = score.Placement is { } placement ? new Localized("ResultsView.Placement", placement) : null;
        side.CanSetDidNotPlay = isEditable && hasPlayer && !anyStored && side.Lanes.All(row => !row.HasPendingInput);
        side.CanShowLineUp = isEditable && !hasPlayer;
    }

    /// <summary>
    /// "+ 45 Kegel −" with the plus on the side of the leading team (host left), "Kegel gleichauf" on a tie
    /// </summary>
    internal static ILocalizable? DifferenceText(int? difference) => difference switch
    {
        null => null,
        0 => new Localized("MatchReportView.PinsEven"),
        > 0 => new Localized("MatchReportView.HostLeads", difference),
        _ => new Localized("MatchReportView.GuestLeads", -difference),
    };

    /// <summary>
    /// "A / B": player and substitute; null for an empty position
    /// </summary>
    private static string? Names(MatchPosition position)
    {
        if (position.StartingPlayer is not { } player)
        {
            return null;
        }
        return position.Substitute is { } substitute
            ? $"{PlayerInfoText.NameWithStandInTag(player)} / {PlayerInfoText.NameWithStandInTag(substitute)}"
            : PlayerInfoText.NameWithStandInTag(player);
    }

    private static ILocalizable? Info(MatchPosition position)
    {
        if (position.StartingPlayer is not { } player)
        {
            return new Localized("ResultsView.EmptyPosition");
        }
        var info = PlayerInfoText.Create(player.PassNumber, player.BirthDate, null);
        return position.Substitute is { } substitute
            ? new LocalizedJoin(" / ", [info, PlayerInfoText.Create(substitute.PassNumber, substitute.BirthDate, null)])
            : info;
    }

    private IEnumerable<ResultLaneRow> Rows() => Duels.SelectMany(duel => duel.Host.Lanes.Concat(duel.Guest.Lanes));
}
