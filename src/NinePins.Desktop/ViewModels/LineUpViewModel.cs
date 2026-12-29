using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// area "Line-up" of the report page (ADR-0020): the positions of both teams with player and substitute.
/// Positions can be filled at any time, also during the match, and may stay empty (Q57, Q85). A player is
/// chosen in the <see cref="PlayerSelectionViewModel"/>; every change is stored at once in a session of its own.
/// </summary>
public sealed partial class LineUpViewModel : MatchReportAreaViewModel
{
    private static readonly ILocalizable CannotChangeTitle = new Localized("LineUpView.CannotChange");

    private readonly IDialogService _dialogs;
    private readonly LineUpSheetDocument _lineUpSheet;
    private readonly MatchDocumentOpener _opener;
    private readonly TimeProvider _time;
    private readonly ILogger<LineUpViewModel> _log;

    public LineUpViewModel(Database database, IDialogService dialogs, LineUpSheetDocument lineUpSheet, MatchDocumentOpener opener,
        TimeProvider time, ILogger<LineUpViewModel> log)
        : base(database, log)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(lineUpSheet);
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _dialogs = dialogs;
        _lineUpSheet = lineUpSheet;
        _opener = opener;
        _time = time;
        _log = log;
    }

    public override MatchReportArea Area => MatchReportArea.LineUp;

    /// <summary>
    /// host and guest team
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<LineUpTeam> Teams { get; private set; } = [];

    /// <summary>
    /// positions with a player, of both teams
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(IsComplete))]
    public partial int FilledPositions { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress), nameof(IsComplete))]
    public partial int TotalPositions { get; private set; }

    /// <summary>
    /// badge of the area, e.g. "6/8"
    /// </summary>
    public string Progress => $"{FilledPositions}/{TotalPositions}";

    /// <summary>
    /// every position has a player; a position left empty on purpose keeps the area incomplete (Q84)
    /// </summary>
    public bool IsComplete => TotalPositions > 0 && FilledPositions == TotalPositions;

    /// <summary>
    /// result of the last change shown above the line-up, e.g. the remark written for a substitution; null if
    /// none
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Notice { get; private set; }

    /// <summary>
    /// shows the line-up of <paramref name="report"/>
    /// </summary>
    public override void Show(MatchReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        ReportId = report.Id;
        var isEditable = report.State == MatchReportState.InProgress;
        var noPlayingRight = MatchReportWarnings.Find(report, _time.GetLocalToday())
            .Where(warning => warning.Code == WarningCode.PlayingRightMissing)
            .Select(warning => (warning.Side, warning.Position, warning.Role))
            .ToHashSet();
        var maxSubstitutions = report.MaxSubstitutionsPerTeam;

        Teams = [.. report.Teams.OrderBy(team => team.Side).Select(team => new LineUpTeam(
            team.Side,
            new Localized("LineUpView.TeamHeading", new Localized($"MatchReportView.{team.Side}"), team.TeamName),
            new Localized("LineUpView.Substitutions", team.SubstitutionCount, maxSubstitutions),
            team.SubstitutionCount > maxSubstitutions,
            [.. team.Positions.Select(position => new LineUpPosition(
                team.Side,
                position.Number,
                ToRow(position.StartingPlayer, noPlayingRight),
                ToRow(position.Substitute, noPlayingRight),
                isEditable,
                ChoosePlayerCommand,
                ChooseSubstituteCommand,
                RemovePlayerCommand,
                RemoveSubstituteCommand))]))];
        TotalPositions = report.Teams.Sum(team => team.Positions.Count);
        FilledPositions = report.Teams.Sum(team => team.Positions.Count(position => !position.IsEmpty));
    }

    /// <summary>
    /// prints the line-up sheet or opens it as PDF, in every state of the report and with the players entered so
    /// far (Q121)
    /// </summary>
    [RelayCommand]
    private Task PrintLineUpSheetAsync() =>
        _opener.PrintAsync(_lineUpSheet, ReportId, new Localized("LineUpView.PrintLineUpSheet"), ShowPdfStatus);

    /// <summary>
    /// chooses the player of an empty position or replaces the player
    /// </summary>
    [RelayCommand]
    private Task ChoosePlayerAsync(LineUpPosition position) => ChooseAsync(position, LineUpRole.Player);

    [RelayCommand]
    private Task ChooseSubstituteAsync(LineUpPosition position) => ChooseAsync(position, LineUpRole.Substitute);

    /// <summary>
    /// empties the position; not possible while a substitute or results are entered
    /// </summary>
    [RelayCommand]
    private Task RemovePlayerAsync(LineUpPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        return ChangeAsync((_, report) => report.GetTeam(position.Side).GetPosition(position.Number).RemovePlayer(), null);
    }

    /// <summary>
    /// removes the substitute; the remarks are not changed, the user is only reminded of them (Q88)
    /// </summary>
    [RelayCommand]
    private Task RemoveSubstituteAsync(LineUpPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        return ChangeAsync((_, report) =>
        {
            report.GetTeam(position.Side).GetPosition(position.Number).RemoveSubstitute();
            return string.IsNullOrWhiteSpace(report.Remarks) ? null : new Localized("LineUpView.SubstituteRemoved");
        });
    }

    private async Task ChooseAsync(LineUpPosition position, LineUpRole role)
    {
        ArgumentNullException.ThrowIfNull(position);

        PlayerSelectionViewModel selection;
        using (var session = Database.OpenSession())
        {
            var report = LoadReport(session);
            selection = CreateSelection(session, report, report.GetTeam(position.Side).GetPosition(position.Number), role);
        }

        var chosen = await _dialogs.ShowAsync(selection);
        if (chosen is null)
        {
            return;
        }

        await ChangeAsync((session, report) =>
        {
            var target = report.GetTeam(position.Side).GetPosition(position.Number);
            var player = session.Get<Player>(chosen.PlayerId)
                ?? throw new InvalidOperationException($"Player {chosen.PlayerId} not found");
            var ageGroups = session.Query<AgeGroup>().ToList();
            if (role == LineUpRole.Player)
            {
                target.SetPlayer(player, ageGroups, chosen.StandIn);
                return null;
            }

            var replaced = target.StartingPlayer?.FullName;
            var substitute = target.SetSubstitute(player, ageGroups, chosen.StandIn);
            if (!chosen.AppendRemark || replaced is null)
            {
                return null;
            }
            string remark;
            if (chosen.InWarmUp)
            {
                remark = SubstitutionRemark.FormatWarmUp(substitute.FullName, replaced);
            }
            else if (chosen.FromThrow is { } fromThrow)
            {
                remark = SubstitutionRemark.Format(substitute.FullName, replaced, fromThrow);
            }
            else
            {
                return null;
            }
            try
            {
                report.Remarks = SubstitutionRemark.AppendTo(report.Remarks, remark);
            }
            catch (DomainValidationException exception) when (exception.Error == ValidationError.RemarksTooLong)
            {
                // the substitution is stored anyway; the user shortens the remarks and enters the remark
                return new Localized("LineUpView.RemarkNotAppended", remark);
            }
            return new Localized("LineUpView.RemarkAppended", remark);
        });
    }

    /// <summary>
    /// changes the stored report in a session of its own and shows it again; an error of the domain rules is
    /// shown in a message box and nothing is stored
    /// </summary>
    /// <param name="change">changes the report; returns the notice to show, null for none</param>
    private async Task ChangeAsync(Func<ISession, MatchReport, ILocalizable?> change)
    {
        Notice = null;
        try
        {
            ILocalizable? notice = null;
            Change((session, report) => notice = change(session, report), () =>
            {
                _log.LogInformation("Line-up of match report {Id} changed", ReportId);
                Notice = notice;
            });
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Line-up of match report {Id} not changed: {Error}", ReportId, exception.Error);
            await _dialogs.ShowAsync(new MessageBoxViewModel(
                MessageBoxKind.Warning, CannotChangeTitle, exception.ToLocalizable(), [MessageBoxButton.Ok()]));
            Reload();
        }
    }

    private Task ChangeAsync(Action<ISession, MatchReport> change, ILocalizable? notice)
    {
        return ChangeAsync((session, report) =>
        {
            change(session, report);
            return notice;
        });
    }

    /// <summary>
    /// the player selection for <paramref name="position"/>: the players with a playing right in the league (or
    /// of the club), the other players of the club as stand-ins, all other players; archived players are not
    /// offered
    /// </summary>
    private static PlayerSelectionViewModel CreateSelection(ISession session, MatchReport report, MatchPosition position, LineUpRole role)
    {
        var matchTeam = position.MatchTeam;
        var team = matchTeam.Team;
        var league = report.League;
        var season = league.Season;
        var withPlayingRight = team.GetRegistration(league)?.PlayingRights.Select(right => right.Player.Id).ToHashSet() ?? [];
        var teamsByPlayer = session.Query<PlayingRight>()
            .Where(right => right.Registration.League.Season.Id == season.Id)
            .Select(right => new { PlayerId = right.Player.Id, TeamName = right.Registration.Team.Name })
            .ToList()
            .ToLookup(right => right.PlayerId, right => right.TeamName);
        var usedAt = report.Teams
            .SelectMany(t => t.Positions)
            .SelectMany(p => p.Players)
            .ToDictionary(entry => entry.Player.Id, UsedAt);
        var ageGroups = session.Query<AgeGroup>().ToList();
        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);

        var candidates = session.Query<Player>()
            .Fetch(player => player.Club)
            .ToList()
            .Where(player => !player.IsArchived)
            .Select(player =>
            {
                var isClubPlayer = player.Club.Equals(team.Club);
                var group = withPlayingRight.Contains(player.Id) || (league.AllClubPlayersEligible && isClubPlayer)
                    ? PlayerCandidateGroup.Eligible
                    : isClubPlayer ? PlayerCandidateGroup.StandIn : PlayerCandidateGroup.Other;
                var detail = group == PlayerCandidateGroup.StandIn
                    ? JoinOrNull(teamsByPlayer[player.Id].Distinct().Order(byName))
                    : isClubPlayer ? null : player.Club.Name;
                return new PlayerCandidate(
                    player.Id,
                    player.FirstName,
                    player.LastName,
                    player.PassNumber,
                    player.BirthDate,
                    FindAgeGroupName(ageGroups, player, season),
                    group,
                    detail,
                    usedAt.GetValueOrDefault(player.Id));
            })
            .OrderBy(candidate => candidate.LastName, byName)
            .ThenBy(candidate => candidate.FirstName, byName)
            .ToList();

        var heading = role == LineUpRole.Player
            ? new Localized("PlayerSelectionView.PlayerHeading", new Localized($"MatchReportView.{matchTeam.Side}"), position.Number)
            : new Localized("PlayerSelectionView.SubstituteHeading", position.StartingPlayer?.FullName);
        ILocalizable eligibleLabel = league.AllClubPlayersEligible
            ? new Localized("PlayerSelectionView.ClubPlayers", team.Club.Name)
            : new Localized("PlayerSelectionView.PlayersWithPlayingRight", league.Name);
        return new PlayerSelectionViewModel(
            heading,
            $"{matchTeam.TeamName} · {report.LeagueName ?? league.Name}",
            eligibleLabel,
            candidates,
            role == LineUpRole.Substitute ? position.StartingPlayer?.FullName : null,
            report.Rules.ThrowsPerPlayer,
            league.Association.MarkStandIns);
    }

    /// <summary>
    /// e.g. "already lined up: host 2 (substitute)"
    /// </summary>
    private static ILocalizable UsedAt(MatchPlayer entry)
    {
        var side = new Localized($"MatchReportView.{entry.Position.MatchTeam.Side}");
        return entry.Role == LineUpRole.Player
            ? new Localized("PlayerSelectionView.UsedAsPlayer", side, entry.Position.Number)
            : new Localized("PlayerSelectionView.UsedAsSubstitute", side, entry.Position.Number);
    }

    /// <returns>null if no age group matches or the age groups overlap (shown when the player is set)</returns>
    private static string? FindAgeGroupName(IReadOnlyList<AgeGroup> ageGroups, Player player, Season season)
    {
        try
        {
            return AgeGroupCalculator.FindAgeGroup(ageGroups, player, season)?.Name;
        }
        catch (DomainValidationException)
        {
            // the error is shown when the player is chosen and the age group is determined again
            return null;
        }
    }

    private static string? JoinOrNull(IEnumerable<string> values)
    {
        var joined = string.Join(", ", values);
        return joined.Length == 0 ? null : joined;
    }

    private static LineUpPlayer? ToRow(MatchPlayer? entry, HashSet<(MatchSide?, int?, LineUpRole?)> noPlayingRight)
    {
        if (entry is null)
        {
            return null;
        }
        return new LineUpPlayer(
            entry.FullName,
            PlayerInfoText.StandInTag(entry.StandIn),
            entry.StandIn is { } marker and not StandInMarker.Unmarked ? new Localized($"{nameof(StandInMarker)}.{marker}") : null,
            PlayerInfoText.Create(entry.PassNumber, entry.BirthDate, entry.AgeGroupName),
            noPlayingRight.Contains((entry.Position.MatchTeam.Side, entry.Position.Number, entry.Role)));
    }
}
