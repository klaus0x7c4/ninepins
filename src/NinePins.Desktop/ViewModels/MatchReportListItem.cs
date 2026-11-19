using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a match report in the list of reports and on the start page (Q91)
/// </summary>
/// <param name="Teams">"host – guest"</param>
/// <param name="IsCorrected">a finished report that was reopened (Q91)</param>
/// <param name="Progress">in progress: the line-up or the entered results; null for a finished or aborted report</param>
/// <param name="Result">finished: the final score; null for a report in progress or aborted (no result is stored, Q94)</param>
/// <param name="IsEnteringResults">every position of both teams has a player or results are entered; a team may
/// play short with a position left empty (Q57)</param>
public sealed record MatchReportListItem(
    Guid Id,
    DateOnly Date,
    string Teams,
    string LeagueName,
    int? MatchDay,
    MatchReportState State,
    bool IsCorrected,
    ILocalizable? Progress,
    ILocalizable? Result,
    bool IsEnteringResults,
    Guid SeasonId,
    string? MatchNumber)
{
    public bool IsInProgress => State == MatchReportState.InProgress;

    public bool IsFinished => State == MatchReportState.Finished;

    /// <summary>
    /// the match was abandoned (Q94); listed with the finished reports, marked "aborted"
    /// </summary>
    public bool IsAborted => State == MatchReportState.Aborted;

    /// <summary>
    /// the date in the regional format (Q40)
    /// </summary>
    public ILocalizable DateText => new Localized("MatchReportView.DateValue", Date);

    /// <summary>
    /// e.g. "Landesklasse · 5th match day · Line-up 6 of 8"
    /// </summary>
    public ILocalizable Details
    {
        get
        {
            var parts = new List<ILocalizable> { new NotLocalized(LeagueName) };
            if (MatchDay is { } matchDay)
            {
                parts.Add(new Localized("MatchReportView.MatchDay", matchDay));
            }
            if (Progress is not null)
            {
                parts.Add(Progress);
            }
            return new LocalizedJoin(" · ", parts);
        }
    }

    /// <summary>
    /// the area a report opens in: in progress the line-up while it is incomplete and no result is entered, then
    /// the results; a finished report opens in the area "Finish" with its result and "Reopen" (Q90)
    /// </summary>
    public MatchReportArea StartArea => !IsInProgress ? MatchReportArea.Finish
        : IsEnteringResults ? MatchReportArea.Results : MatchReportArea.LineUp;

    /// <summary>
    /// all match reports, newest first: by date, of equal dates the one created last (time-ordered ids,
    /// ADR-0012); loaded with projections, without the line-ups
    /// </summary>
    public static IReadOnlyList<MatchReportListItem> LoadAll(ISession session) => Load(session, reports => reports, onlySelected: false);

    /// <summary>
    /// the reports chosen by <paramref name="select"/>, newest first
    /// </summary>
    /// <param name="select">filters the reports and may limit their number, e.g. the latest five</param>
    public static IReadOnlyList<MatchReportListItem> Load(ISession session, Func<IQueryable<MatchReport>, IQueryable<MatchReport>> select) =>
        Load(session, select, onlySelected: true);

    /// <param name="onlySelected">loads the team names only of the selected reports instead of all</param>
    private static List<MatchReportListItem> Load(
        ISession session, Func<IQueryable<MatchReport>, IQueryable<MatchReport>> select, bool onlySelected)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(select);

        var reports = select(session.Query<MatchReport>())
            .Select(report => new
            {
                report.Id,
                report.Date,
                report.LeagueName,
                MasterLeagueName = report.League.Name,
                SeasonId = report.League.Season.Id,
                report.MatchDay,
                report.MatchNumber,
                report.State,
                report.ReopenCount,
                report.GameSystem,
                report.PlayersPerTeam,
                report.HostMatchPoints,
                report.GuestMatchPoints,
                report.HostTotalPins,
                report.GuestTotalPins,
            })
            .ToList();
        if (reports.Count == 0)
        {
            return [];
        }

        var ids = reports.Select(report => report.Id).ToList();
        var teams = session.Query<MatchTeam>();
        if (onlySelected)
        {
            teams = teams.Where(team => ids.Contains(team.Report.Id));
        }
        var teamNames = teams
            .Select(team => new { ReportId = team.Report.Id, team.Side, team.TeamName })
            .ToList()
            .ToDictionary(team => (team.ReportId, team.Side), team => team.TeamName);
        var playersByReport = session.Query<MatchPlayer>()
            .Where(player => player.Role == LineUpRole.Player && player.Position.MatchTeam.Report.State == MatchReportState.InProgress)
            .Select(player => player.Position.MatchTeam.Report.Id)
            .ToList()
            .CountBy(id => id)
            .ToDictionary();
        var lanesByReport = session.Query<MatchLane>()
            .Where(lane => lane.Position.MatchTeam.Report.State == MatchReportState.InProgress)
            .Select(lane => lane.Position.MatchTeam.Report.Id)
            .ToList()
            .CountBy(id => id)
            .ToDictionary();

        return reports
            .OrderByDescending(report => report.Date)
            .ThenByDescending(report => report.Id)
            .Select(report =>
            {
                var positions = 2 * report.PlayersPerTeam;
                var players = playersByReport.GetValueOrDefault(report.Id);
                var lanes = lanesByReport.GetValueOrDefault(report.Id);
                // a team playing short leaves a position empty (Q57): the first result switches to the results
                var isEnteringResults = players == positions || lanes > 0;
                ILocalizable? progress = null;
                if (report.State == MatchReportState.InProgress)
                {
                    progress = isEnteringResults
                        ? new Localized($"MatchReportsView.ResultsProgress.{report.GameSystem}",
                            lanes, players * GameSystemRules.For(report.GameSystem).LaneCount)
                        : new Localized("MatchReportsView.LineUpProgress", players, positions);
                }
                ILocalizable? result = null;
                if (report.State == MatchReportState.Finished)
                {
                    result = report is { HostMatchPoints: { } hostPoints, GuestMatchPoints: { } guestPoints }
                        ? new Localized("MatchReportsView.MatchPointsResult", hostPoints, guestPoints)
                        : new Localized("MatchReportsView.PinsResult", report.HostTotalPins, report.GuestTotalPins);
                }
                return new MatchReportListItem(
                    report.Id,
                    report.Date,
                    $"{teamNames.GetValueOrDefault((report.Id, MatchSide.Host))} – {teamNames.GetValueOrDefault((report.Id, MatchSide.Guest))}",
                    report.LeagueName ?? report.MasterLeagueName,
                    report.MatchDay,
                    report.State,
                    report.ReopenCount > 0,
                    progress,
                    result,
                    isEnteringResults,
                    report.SeasonId,
                    report.MatchNumber);
            })
            .ToList();
    }
}
