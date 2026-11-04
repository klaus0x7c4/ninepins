namespace NinePins.Contracts.GameSystems;

/// <summary>
/// game systems without set points and match points: only the team total pins count
/// (100 and 200 throws)
/// </summary>
internal abstract class TotalPinsGameSystem : GameSystemRules
{
    private protected TotalPinsGameSystem(GameSystem gameSystem, int laneCount, int fullThrowsPerLane, int clearingThrowsPerLane,
        TimeSpan playingTimePerLane, IReadOnlyList<int> supportedPlayersPerTeam)
        : base(gameSystem, laneCount, fullThrowsPerLane, clearingThrowsPerLane, playingTimePerLane, supportedPlayersPerTeam)
    {
    }

    /// <summary>
    /// same limits per lane (50 throws) for 100 and 200 throws (Q65)
    /// </summary>
    public override WarningLimits DefaultWarningLimits { get; } = new(
        MinTotalPinsPerLane: 120, MaxTotalPinsPerLane: 280, MaxFullPinsPerLane: 190, MaxClearingPinsPerLane: 110,
        MaxMissesPerLane: 15, WarningLimits.DefaultMaxDurationFactor, WarningLimits.DefaultMaxSubstitutionsPerTeam);

    private protected override MatchScore ScoreMatch(TeamLanes host, TeamLanes guest)
    {
        var isComplete = host.IsComplete && guest.IsComplete;
        int? hostTablePoints = null, guestTablePoints = null;
        if (isComplete)
        {
            var (hostPoints, guestPoints) = TablePoints(host.Totals.TotalPins, guest.Totals.TotalPins);
            (hostTablePoints, guestTablePoints) = (hostPoints, guestPoints);
        }

        return new MatchScore(ScoreTeam(host, hostTablePoints), ScoreTeam(guest, guestTablePoints), isComplete);
    }

    private static TeamScore ScoreTeam(TeamLanes team, int? tablePoints)
    {
        var positions = team.Positions
            .Select((_, position) => new PositionScore(team.PositionTotals[position], team.PositionComplete[position],
                LaneSetPoints: null, SetPoints: null, MatchPoints: null, team.Placements[position]))
            .ToList();
        return new TeamScore(positions, team.Totals, SetPoints: null, DuelMatchPoints: null, AdditionalMatchPoints: null,
            MatchPoints: null, tablePoints);
    }
}

/// <summary>
/// 100 throws: 2 lanes × (25 full + 25 clearing throws), 4 or 6 players
/// </summary>
internal sealed class Throws100GameSystem : TotalPinsGameSystem
{
    public Throws100GameSystem()
        : base(GameSystem.Throws100, laneCount: 2, fullThrowsPerLane: 25, clearingThrowsPerLane: 25,
            playingTimePerLane: TimeSpan.FromMinutes(20), supportedPlayersPerTeam: [4, 6])
    {
    }
}

/// <summary>
/// 200 throws: 4 lanes × (25 full + 25 clearing throws), always 6 players
/// </summary>
internal sealed class Throws200GameSystem : TotalPinsGameSystem
{
    public Throws200GameSystem()
        : base(GameSystem.Throws200, laneCount: 4, fullThrowsPerLane: 25, clearingThrowsPerLane: 25,
            playingTimePerLane: TimeSpan.FromMinutes(20), supportedPlayersPerTeam: [6])
    {
    }
}
