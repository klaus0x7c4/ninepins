using NinePins.Contracts.GameSystems;

namespace NinePins.Tests.GameSystems;

/// <summary>
/// lane results for scoring tests; the sample reports contain only the numbers of the reports in
/// docs/resources (Q63), no personal data
/// </summary>
internal static class ScoringTestData
{
    /// <summary>
    /// lane result in the column order of the match report: misses (FW), clearing (Abr), full (Volle)
    /// </summary>
    public static LaneResult Lane(int misses, int clearing, int full)
    {
        return new LaneResult(full, full + clearing, misses);
    }

    /// <summary>
    /// a team whose players all have the same result on every lane
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<LaneResult?>> Team(int players, int lanes, LaneResult? lane = null)
    {
        lane ??= Lane(1, 40, 90);
        return [.. Enumerable.Range(0, players).Select(_ => (IReadOnlyList<LaneResult?>)[.. Enumerable.Repeat(lane, lanes)])];
    }

    /// <summary>
    /// sample report, 120 throws, 4 players: final score 2.0 : 4.0, total pins 1991 : 2035
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<LaneResult?>> Sample4PlayersHost { get; } =
    [
        [Lane(4, 35, 83), Lane(2, 35, 88), Lane(1, 45, 81), Lane(5, 30, 91)],
        [Lane(1, 35, 94), Lane(7, 26, 87), Lane(4, 35, 91), Lane(6, 23, 87)],
        [Lane(2, 44, 103), Lane(4, 32, 91), Lane(1, 42, 76), Lane(2, 35, 88)],
        [Lane(2, 38, 93), Lane(1, 51, 89), Lane(5, 26, 88), Lane(1, 42, 87)],
    ];

    public static IReadOnlyList<IReadOnlyList<LaneResult?>> Sample4PlayersGuest { get; } =
    [
        [Lane(5, 26, 90), Lane(0, 63, 79), Lane(1, 45, 82), Lane(0, 44, 85)],
        [Lane(4, 36, 87), Lane(0, 63, 106), Lane(3, 27, 99), Lane(2, 54, 85)],
        [Lane(0, 43, 85), Lane(2, 33, 86), Lane(0, 45, 94), Lane(1, 27, 83)],
        [Lane(5, 26, 64), Lane(1, 35, 86), Lane(2, 44, 88), Lane(2, 36, 89)],
    ];

    /// <summary>
    /// sample report, 120 throws, 6 players: final score 2.0 : 6.0, total pins 3112 : 3130; the first
    /// host position has a substitution (results stay on the position)
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<LaneResult?>> Sample6PlayersHost { get; } =
    [
        [Lane(2, 43, 97), Lane(4, 35, 78), Lane(2, 35, 67), Lane(0, 43, 76)],
        [Lane(0, 61, 88), Lane(0, 36, 89), Lane(0, 45, 94), Lane(0, 54, 96)],
        [Lane(2, 44, 88), Lane(1, 62, 88), Lane(0, 53, 73), Lane(0, 44, 86)],
        [Lane(2, 44, 74), Lane(0, 52, 83), Lane(3, 35, 93), Lane(4, 24, 96)],
        [Lane(1, 27, 87), Lane(0, 44, 89), Lane(0, 36, 90), Lane(1, 45, 83)],
        [Lane(2, 52, 90), Lane(2, 44, 94), Lane(1, 52, 75), Lane(1, 27, 101)],
    ];

    public static IReadOnlyList<IReadOnlyList<LaneResult?>> Sample6PlayersGuest { get; } =
    [
        [Lane(1, 62, 97), Lane(1, 39, 100), Lane(2, 35, 77), Lane(2, 41, 93)],
        [Lane(4, 27, 91), Lane(2, 40, 89), Lane(0, 45, 102), Lane(0, 53, 90)],
        [Lane(2, 43, 75), Lane(2, 36, 92), Lane(2, 45, 91), Lane(3, 35, 72)],
        [Lane(5, 25, 91), Lane(2, 35, 83), Lane(2, 44, 97), Lane(3, 35, 93)],
        [Lane(1, 54, 87), Lane(2, 47, 89), Lane(3, 35, 85), Lane(1, 45, 78)],
        [Lane(1, 53, 99), Lane(2, 44, 88), Lane(0, 35, 83), Lane(1, 42, 93)],
    ];

    /// <summary>
    /// copy of a team with one lane result replaced
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<LaneResult?>> With(
        IReadOnlyList<IReadOnlyList<LaneResult?>> team, int position, int lane, LaneResult? result)
    {
        return [.. team.Select((lanes, p) => p != position
            ? lanes
            : (IReadOnlyList<LaneResult?>)[.. lanes.Select((current, l) => l == lane ? result : current)])];
    }

    /// <summary>
    /// copy of a team with one position without a player (team playing short)
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<LaneResult?>?> WithoutPlayer(
        IReadOnlyList<IReadOnlyList<LaneResult?>?> team, int position)
    {
        return [.. team.Select((lanes, p) => p == position ? null : lanes)];
    }

    /// <summary>
    /// copy of a team with all lanes of one position replaced
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<LaneResult?>> WithPosition(
        IReadOnlyList<IReadOnlyList<LaneResult?>> team, int position, LaneResult? result)
    {
        return [.. team.Select((lanes, p) => p != position
            ? lanes
            : (IReadOnlyList<LaneResult?>)[.. lanes.Select(_ => result)])];
    }
}
