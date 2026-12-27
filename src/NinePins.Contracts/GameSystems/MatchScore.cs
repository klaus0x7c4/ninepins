namespace NinePins.Contracts.GameSystems;

/// <summary>
/// scoring of a match, calculated by <see cref="GameSystemRules.Score"/> from the lane results
/// </summary>
/// <remarks>
/// values a game system does not have (e.g. set points in the 100 throws system) are null. While
/// results are missing, totals and set points contain what is entered so far; values that depend on
/// all results (placements, additional match points, final score, table points) are null.
/// </remarks>
/// <param name="Host">scoring of the host team</param>
/// <param name="Guest">scoring of the guest team</param>
/// <param name="IsComplete">all lane results of both teams are entered</param>
public sealed record MatchScore(TeamScore Host, TeamScore Guest, bool IsComplete)
{
    /// <summary>
    /// the match ended in a draw that a Sudden Victory decides (Q114, Q117), the final score stays; set by <see cref="MatchReports.MatchReport.Score"/>
    /// </summary>
    public bool IsSuddenVictoryDraw { get; init; }

    /// <summary>
    /// winner of the match by Sudden Victory; null unless <see cref="IsSuddenVictoryDraw"/> and decided
    /// </summary>
    public MatchReports.MatchSide? SuddenVictoryWinner { get; init; }

    /// <summary>
    /// winner of a match with Sudden Victory, also if no Sudden Victory was needed (Q129); null for other matches
    /// and while undecided; set by <see cref="MatchReports.MatchReport.Score"/>
    /// </summary>
    public MatchWinner? Winner { get; init; }
}

/// <summary>
/// winner of a match and what decided it
/// </summary>
public sealed record MatchWinner(MatchReports.MatchSide Side, WinCriterion Criterion);

/// <summary>
/// scoring of one team of a match
/// </summary>
/// <param name="Positions">scoring per position, in line-up order</param>
/// <param name="Totals">sums of all entered lane results of the team</param>
/// <param name="SetPoints">sum of the set points of the decided lanes</param>
/// <param name="DuelMatchPoints">sum of the match points of the decided duels</param>
/// <param name="AdditionalMatchPoints">match points for the team total pins</param>
/// <param name="MatchPoints">final score: duel match points + additional match points</param>
/// <param name="TablePoints">points for the league table</param>
public sealed record TeamScore(
    IReadOnlyList<PositionScore> Positions,
    PinTotals Totals,
    decimal? SetPoints,
    decimal? DuelMatchPoints,
    decimal? AdditionalMatchPoints,
    decimal? MatchPoints,
    int? TablePoints);

/// <summary>
/// scoring of one position (player, including a substitute) of a team
/// </summary>
/// <param name="Totals">sums of the entered lane results</param>
/// <param name="IsComplete">all lane results of the position are entered</param>
/// <param name="LaneSetPoints">set points per lane; null while the lane is not decided</param>
/// <param name="SetPoints">sum of the set points of the decided lanes</param>
/// <param name="MatchPoints">match points of the duel; null while the duel is not decided</param>
/// <param name="Placement">placement within the team (1 = best); null while results of the team are missing
/// and for a position without a player</param>
public sealed record PositionScore(
    PinTotals Totals,
    bool IsComplete,
    IReadOnlyList<decimal?>? LaneSetPoints,
    decimal? SetPoints,
    decimal? MatchPoints,
    int? Placement);
