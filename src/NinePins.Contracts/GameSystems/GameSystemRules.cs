using NinePins.Contracts.Validation;

namespace NinePins.Contracts.GameSystems;

/// <summary>
/// rules of a game system: lanes and throws, supported team sizes, limits of a lane result and the
/// scoring of a match (see docs/requirements/game-systems.md); one class per game system
/// </summary>
public abstract class GameSystemRules
{
    /// <summary>
    /// pins knocked down by one throw at most
    /// </summary>
    public const int PinsPerThrow = 9;

    /// <summary>
    /// full throws per player in a round of the Sudden Victory (DKBC SpO C 3.5)
    /// </summary>
    public const int SuddenVictoryThrowsPerPlayer = 3;

    private static readonly IReadOnlyDictionary<GameSystem, GameSystemRules> Rules =
        new GameSystemRules[] { new Throws120GameSystem(), new Throws100GameSystem(), new Throws200GameSystem() }
            .ToDictionary(rules => rules.GameSystem);

    private protected GameSystemRules(GameSystem gameSystem, int laneCount, int fullThrowsPerLane, int clearingThrowsPerLane,
        TimeSpan playingTimePerLane, IReadOnlyList<int> supportedPlayersPerTeam)
    {
        GameSystem = gameSystem;
        LaneCount = laneCount;
        FullThrowsPerLane = fullThrowsPerLane;
        ClearingThrowsPerLane = clearingThrowsPerLane;
        PlayingTimePerLane = playingTimePerLane;
        SupportedPlayersPerTeam = supportedPlayersPerTeam;
    }

    /// <summary>
    /// rules of all game systems
    /// </summary>
    public static IReadOnlyCollection<GameSystemRules> All => [.. Rules.Values];

    public GameSystem GameSystem { get; }

    /// <summary>
    /// lanes (sets) every player plays
    /// </summary>
    public int LaneCount { get; }

    public int FullThrowsPerLane { get; }

    public int ClearingThrowsPerLane { get; }

    public int ThrowsPerLane => FullThrowsPerLane + ClearingThrowsPerLane;

    public int ThrowsPerPlayer => LaneCount * ThrowsPerLane;

    /// <summary>
    /// fixed playing time for the throws on one lane (e.g. 12 minutes for 30 throws)
    /// </summary>
    public TimeSpan PlayingTimePerLane { get; }

    /// <summary>
    /// estimated pure playing time of a match: the players of both teams play in rounds of as many players
    /// as the venue has lanes, every round takes <see cref="LaneCount"/> × <see cref="PlayingTimePerLane"/>;
    /// warm-up and breaks are not included
    /// </summary>
    /// <remarks>
    /// only an estimate for a warning: with a number of players that is not a multiple of the venue's
    /// lanes, the rotation in practice may differ from full rounds
    /// </remarks>
    /// <example>120 throws, 4 players per team: 4 lanes → 2 rounds × 48 min = 96 min, 2 lanes → 4 rounds = 192 min</example>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="playersPerTeam"/> or
    /// <paramref name="venueLanes"/> not positive</exception>
    public TimeSpan EstimatePlayingTime(int playersPerTeam, int venueLanes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(playersPerTeam);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(venueLanes);

        var rounds = (2 * playersPerTeam + venueLanes - 1) / venueLanes;
        return rounds * LaneCount * PlayingTimePerLane;
    }

    /// <summary>
    /// numbers of players per team the game system is played with
    /// </summary>
    public IReadOnlyList<int> SupportedPlayersPerTeam { get; }

    /// <summary>
    /// default limits for warnings on unusual values (Q65)
    /// </summary>
    public abstract WarningLimits DefaultWarningLimits { get; }

    /// <summary>
    /// a draw of a cup match can be decided by a Sudden Victory (120 throws only, Q114)
    /// </summary>
    public virtual bool HasSuddenVictory => false;

    /// <summary>
    /// the complete match ends in a draw a Sudden Victory decides (Q114); false if the game system has none
    /// </summary>
    public virtual bool IsSuddenVictoryDraw(MatchScore score) => false;

    public int MaxFullPinsPerLane => FullThrowsPerLane * PinsPerThrow;

    public int MaxClearingPinsPerLane => ClearingThrowsPerLane * PinsPerThrow;

    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gameSystem"/> is not defined</exception>
    public static GameSystemRules For(GameSystem gameSystem)
    {
        return Rules.TryGetValue(gameSystem, out var rules)
            ? rules
            : throw new ArgumentOutOfRangeException(nameof(gameSystem), gameSystem, "Undefined game system");
    }

    /// <summary>
    /// checks that a lane result is possible in this game system (hard limits, Q56)
    /// </summary>
    /// <remarks>
    /// a throw knocks down 0 to 9 pins and a miss is a throw without pins, so the pins need a minimum
    /// number of throws that are not misses (e.g. 83 full pins need at least 10 of the full throws)
    /// </remarks>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.FullPinsTooHigh"/>,
    /// <see cref="ValidationError.ClearingPinsTooHigh"/>, <see cref="ValidationError.MissesTooHigh"/></exception>
    public void CheckLaneResult(LaneResult lane)
    {
        ArgumentNullException.ThrowIfNull(lane);

        if (lane.FullPins > MaxFullPinsPerLane)
        {
            throw new DomainValidationException(ValidationError.FullPinsTooHigh, MaxFullPinsPerLane);
        }
        if (lane.ClearingPins > MaxClearingPinsPerLane)
        {
            throw new DomainValidationException(ValidationError.ClearingPinsTooHigh, MaxClearingPinsPerLane);
        }
        var maxMisses = FullThrowsPerLane - MinThrows(lane.FullPins) + ClearingThrowsPerLane - MinThrows(lane.ClearingPins);
        if (lane.Misses > maxMisses)
        {
            throw new DomainValidationException(ValidationError.MissesTooHigh, maxMisses);
        }
    }

    /// <summary>
    /// scores a match from the lane results per position and lane; a lane result that is not entered
    /// yet is null
    /// </summary>
    /// <remarks>
    /// the lane results are expected to be checked on entry (<see cref="CheckLaneResult"/>). A position
    /// without a player is passed as null: it counts with 0 pins on every lane and gets no placement
    /// (team playing short, Q57). A team without any player has not played yet, its positions count as
    /// not entered.
    /// </remarks>
    /// <param name="host">lane results of the host team: one list of <see cref="LaneCount"/> lanes per position,
    /// null for a position without a player</param>
    /// <param name="guest">lane results of the guest team, same structure as <paramref name="host"/></param>
    /// <exception cref="ArgumentException">unsupported number of positions, different numbers of
    /// positions of the teams or a wrong number of lanes</exception>
    public MatchScore Score(IReadOnlyList<IReadOnlyList<LaneResult?>?> host, IReadOnlyList<IReadOnlyList<LaneResult?>?> guest)
    {
        CheckStructure(host, nameof(host));
        CheckStructure(guest, nameof(guest));
        if (host.Count != guest.Count)
        {
            throw new ArgumentException($"Host team has {host.Count} positions, guest team {guest.Count}", nameof(guest));
        }

        return ScoreMatch(new TeamLanes(host, LaneCount), new TeamLanes(guest, LaneCount));
    }

    private protected abstract MatchScore ScoreMatch(TeamLanes host, TeamLanes guest);

    /// <summary>
    /// points of a comparison: the higher value gets <paramref name="points"/>, on a tie both get half of them
    /// </summary>
    private protected static (decimal Host, decimal Guest) Award(decimal host, decimal guest, decimal points)
    {
        return host > guest ? (points, 0m)
            : host < guest ? (0m, points)
            : (points / 2, points / 2);
    }

    /// <summary>
    /// table points: win 2 : 0, draw 1 : 1
    /// </summary>
    private protected static (int Host, int Guest) TablePoints(decimal host, decimal guest)
    {
        var (hostPoints, guestPoints) = Award(host, guest, 2);
        return ((int)hostPoints, (int)guestPoints);
    }

    private static int MinThrows(int pins)
    {
        return (pins + PinsPerThrow - 1) / PinsPerThrow;
    }

    private void CheckStructure(IReadOnlyList<IReadOnlyList<LaneResult?>?> positions, string paramName)
    {
        ArgumentNullException.ThrowIfNull(positions, paramName);
        if (!SupportedPlayersPerTeam.Contains(positions.Count))
        {
            throw new ArgumentException($"{GameSystem} is not played with {positions.Count} players per team", paramName);
        }
        if (positions.Any(lanes => lanes is not null && lanes.Count != LaneCount))
        {
            throw new ArgumentException($"Every position needs {LaneCount} lanes in {GameSystem}", paramName);
        }
    }
}
