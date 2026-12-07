using NinePins.Contracts.GameSystems;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// finds unusual values of a match report (Q65); warnings do not prevent finishing the report
/// </summary>
public static class MatchReportWarnings
{
    /// <summary>
    /// warnings of <paramref name="report"/>, ordered by report, host team, guest team
    /// </summary>
    /// <param name="report">the match report</param>
    /// <param name="today">today's date, for a match date in the future (from <see cref="TimeProvider"/>)</param>
    /// <param name="limits">limits of the warnings; default: <see cref="GameSystemRules.DefaultWarningLimits"/>
    /// of the report's game system</param>
    public static IReadOnlyList<MatchReportWarning> Find(MatchReport report, DateOnly today, WarningLimits? limits = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        limits ??= report.Rules.DefaultWarningLimits;

        var warnings = new List<MatchReportWarning>();
        AddReportWarnings(report, today, limits, warnings);
        foreach (var team in report.Teams.OrderBy(t => t.Side))
        {
            AddTeamWarnings(report, team, limits, warnings);
        }
        return warnings;
    }

    private static void AddReportWarnings(MatchReport report, DateOnly today, WarningLimits limits, List<MatchReportWarning> warnings)
    {
        if (report.Date > today)
        {
            warnings.Add(MatchReportWarning.ForReport(WarningCode.MatchDateInFuture));
        }
        if (!report.League.Season.Contains(report.Date))
        {
            warnings.Add(MatchReportWarning.ForReport(WarningCode.MatchDateOutsideSeason, report.League.Season.StartDate, report.League.Season.EndDate));
        }
        if (report.Date > report.LaneCertificationValidUntil)
        {
            warnings.Add(MatchReportWarning.ForReport(WarningCode.LaneCertificationExpired, report.LaneCertificationValidUntil.Value));
        }
        if (report.EndsNextDay)
        {
            warnings.Add(MatchReportWarning.ForReport(WarningCode.MatchEndsNextDay));
        }
        if (report.SuddenVictoryRounds.Count > 0 && !report.Score().IsSuddenVictoryDraw)
        {
            warnings.Add(MatchReportWarning.ForReport(WarningCode.SuddenVictoryNotNeeded));
        }
        if (report.SuddenVictoryRounds.Any(s => Math.Max(s.HostPins, s.GuestPins) > report.MaxSuddenVictoryRoundPins))
        {
            warnings.Add(MatchReportWarning.ForReport(WarningCode.SuddenVictoryPinsTooHigh, report.MaxSuddenVictoryRoundPins));
        }
        if (report is { Duration: { } duration, LaneCount: { } laneCount })
        {
            var estimate = report.Rules.EstimatePlayingTime(report.PlayersPerTeam, laneCount);
            if (duration < estimate)
            {
                warnings.Add(MatchReportWarning.ForReport(WarningCode.MatchDurationTooShort, (int)estimate.TotalMinutes));
            }
            else if (duration > estimate * limits.MaxDurationFactor)
            {
                warnings.Add(MatchReportWarning.ForReport(WarningCode.MatchDurationTooLong, (int)estimate.TotalMinutes));
            }
        }
    }

    private static void AddTeamWarnings(MatchReport report, MatchTeam team, WarningLimits limits, List<MatchReportWarning> warnings)
    {
        if (team.SubstitutionCount > report.MaxSubstitutionsPerTeam)
        {
            warnings.Add(new(WarningCode.TooManySubstitutions, team.Side, null, null, null, [report.MaxSubstitutionsPerTeam]));
        }

        // in a cup or friendly match every player of the team's club is eligible (Q82); players of other clubs
        // still need a playing right of the registration
        var allClubPlayersEligible = report.League.AllClubPlayersEligible;
        var registration = team.Team.GetRegistration(report.League);
        foreach (var position in team.Positions)
        {
            foreach (var player in position.Players.Where(p => p.StandIn is null))
            {
                if (allClubPlayersEligible && player.Player.Club.Equals(team.Team.Club))
                {
                    continue;
                }
                if (registration is null || !registration.HasPlayingRight(player.Player))
                {
                    warnings.Add(new(WarningCode.PlayingRightMissing, team.Side, position.Number, player.Role, null, [player.FullName]));
                }
            }
            foreach (var lane in position.Lanes)
            {
                AddLaneWarnings(team.Side, position.Number, lane, limits, warnings);
            }
        }
    }

    private static void AddLaneWarnings(MatchSide side, int position, MatchLane lane, WarningLimits limits, List<MatchReportWarning> warnings)
    {
        var result = lane.Result;
        void Add(WarningCode code, int limit) => warnings.Add(new(code, side, position, null, lane.Number, [limit]));

        if (result.TotalPins > 0 && result.TotalPins < limits.MinTotalPinsPerLane)
        {
            Add(WarningCode.TotalPinsLow, limits.MinTotalPinsPerLane);
        }
        if (result.TotalPins > limits.MaxTotalPinsPerLane)
        {
            Add(WarningCode.TotalPinsHigh, limits.MaxTotalPinsPerLane);
        }
        if (result.FullPins > limits.MaxFullPinsPerLane)
        {
            Add(WarningCode.FullPinsHigh, limits.MaxFullPinsPerLane);
        }
        if (result.ClearingPins > limits.MaxClearingPinsPerLane)
        {
            Add(WarningCode.ClearingPinsHigh, limits.MaxClearingPinsPerLane);
        }
        if (result.Misses > limits.MaxMissesPerLane)
        {
            Add(WarningCode.MissesHigh, limits.MaxMissesPerLane);
        }
    }
}
