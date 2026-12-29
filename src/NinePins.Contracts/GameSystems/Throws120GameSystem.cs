namespace NinePins.Contracts.GameSystems;

/// <summary>
/// 120 throws, international system: 4 lanes × (15 full + 15 clearing throws), 4 or 6 players;
/// set points per lane, match points per duel, 2 additional match points for the team total pins
/// </summary>
internal sealed class Throws120GameSystem : GameSystemRules
{
    private const decimal LaneSetPoints = 1;
    private const decimal DuelMatchPoints = 1;
    private const decimal AdditionalMatchPoints = 2;

    public Throws120GameSystem()
        : base(GameSystem.Throws120, laneCount: 4, fullThrowsPerLane: 15, clearingThrowsPerLane: 15,
            playingTimePerLane: TimeSpan.FromMinutes(12), supportedPlayersPerTeam: [4, 6])
    {
    }

    public override WarningLimits DefaultWarningLimits { get; } = new(
        MinTotalPinsPerLane: 70, MaxTotalPinsPerLane: 180, MaxFullPinsPerLane: 120, MaxClearingPinsPerLane: 75,
        MaxMissesPerLane: 10, WarningLimits.DefaultMaxDurationFactor);

    public override bool HasSuddenVictory => true;

    /// <summary>
    /// equal MP and equal SP (6 players 4 : 4 / 12 : 12, 4 players 3 : 3 / 8 : 8, DKBC SpO C 3.5, Q114)
    /// </summary>
    public override bool IsSuddenVictoryDraw(MatchScore score)
    {
        ArgumentNullException.ThrowIfNull(score);
        return score.IsComplete
            && score.Host.MatchPoints == score.Guest.MatchPoints
            && score.Host.SetPoints == score.Guest.SetPoints;
    }

    private protected override MatchScore ScoreMatch(TeamLanes host, TeamLanes guest)
    {
        var hostPositions = new List<PositionScore>();
        var guestPositions = new List<PositionScore>();
        for (var position = 0; position < host.Positions.Count; position++)
        {
            var (hostScore, guestScore) = ScoreDuel(host, guest, position);
            hostPositions.Add(hostScore);
            guestPositions.Add(guestScore);
        }

        var isComplete = host.IsComplete && guest.IsComplete;
        var hostDuelPoints = hostPositions.Sum(score => score.MatchPoints ?? 0);
        var guestDuelPoints = guestPositions.Sum(score => score.MatchPoints ?? 0);
        decimal? hostAdditional = null, guestAdditional = null, hostMatchPoints = null, guestMatchPoints = null;
        int? hostTablePoints = null, guestTablePoints = null;
        if (isComplete)
        {
            var (hostPins, guestPins) = Award(host.Totals.TotalPins, guest.Totals.TotalPins, AdditionalMatchPoints);
            (hostAdditional, guestAdditional) = (hostPins, guestPins);
            hostMatchPoints = hostDuelPoints + hostPins;
            guestMatchPoints = guestDuelPoints + guestPins;
            (hostTablePoints, guestTablePoints) = TablePoints(hostDuelPoints + hostPins, guestDuelPoints + guestPins);
        }

        return new MatchScore(
            new TeamScore(hostPositions, host.Totals, hostPositions.Sum(score => score.SetPoints), hostDuelPoints,
                hostAdditional, hostMatchPoints, hostTablePoints),
            new TeamScore(guestPositions, guest.Totals, guestPositions.Sum(score => score.SetPoints), guestDuelPoints,
                guestAdditional, guestMatchPoints, guestTablePoints),
            isComplete);
    }

    /// <summary>
    /// duel of the players on the same position: 1 SP per lane (tie 0.5 each); more SP win the MP,
    /// at 2 : 2 SP more total pins, then 0.5 MP each
    /// </summary>
    /// <remarks>
    /// positions empty on both sides are a tie, but not before all other results are entered: until then the players
    /// may just not be lined up yet (Q134)
    /// </remarks>
    private static (PositionScore Host, PositionScore Guest) ScoreDuel(TeamLanes host, TeamLanes guest, int position)
    {
        var isOpen = host.PositionEmpty[position] && guest.PositionEmpty[position] && !(host.IsComplete && guest.IsComplete);
        var hostLanes = new List<decimal?>();
        var guestLanes = new List<decimal?>();
        for (var lane = 0; lane < host.Positions[position].Count; lane++)
        {
            var hostLane = host.Positions[position][lane];
            var guestLane = guest.Positions[position][lane];
            if (isOpen || hostLane is null || guestLane is null)
            {
                hostLanes.Add(null);
                guestLanes.Add(null);
                continue;
            }
            var (hostPoints, guestPoints) = Award(hostLane.TotalPins, guestLane.TotalPins, LaneSetPoints);
            hostLanes.Add(hostPoints);
            guestLanes.Add(guestPoints);
        }

        var hostSetPoints = hostLanes.Sum() ?? 0;
        var guestSetPoints = guestLanes.Sum() ?? 0;
        decimal? hostMatchPoints = null, guestMatchPoints = null;
        if (!isOpen && host.PositionComplete[position] && guest.PositionComplete[position])
        {
            var (hostPoints, guestPoints) = hostSetPoints != guestSetPoints
                ? Award(hostSetPoints, guestSetPoints, DuelMatchPoints)
                : Award(host.PositionTotals[position].TotalPins, guest.PositionTotals[position].TotalPins, DuelMatchPoints);
            (hostMatchPoints, guestMatchPoints) = (hostPoints, guestPoints);
        }

        return (
            new PositionScore(host.PositionTotals[position], host.PositionComplete[position], hostLanes, hostSetPoints,
                hostMatchPoints, host.Placements[position]),
            new PositionScore(guest.PositionTotals[position], guest.PositionComplete[position], guestLanes, guestSetPoints,
                guestMatchPoints, guest.Placements[position]));
    }
}
