namespace NinePins.Contracts;

/// <summary>
/// game system a league is played with (see docs/requirements/game-systems.md); the value is stored
/// with the league, so values are never renumbered
/// </summary>
public enum GameSystem
{
    /// <summary>international system: 4 lanes × 30 throws, set points and match points</summary>
    Throws120 = 1,
    /// <summary>2 lanes × 50 throws, total pins only</summary>
    Throws100 = 2,
    /// <summary>4 lanes × 50 throws, total pins only</summary>
    Throws200 = 3,
}

public static class GameSystemExtensions
{
    private static readonly IReadOnlyList<int> FourOrSixPlayers = [4, 6];
    private static readonly IReadOnlyList<int> SixPlayers = [6];

    /// <summary>
    /// numbers of players per team the game system is played with
    /// </summary>
    /// <remarks>
    /// moves to the game system classes of the scoring engine (M3, one class per game system)
    /// </remarks>
    public static IReadOnlyList<int> GetSupportedPlayersPerTeam(this GameSystem gameSystem)
    {
        return gameSystem switch
        {
            GameSystem.Throws120 => FourOrSixPlayers,
            GameSystem.Throws100 => FourOrSixPlayers,
            GameSystem.Throws200 => SixPlayers,
            _ => throw new ArgumentOutOfRangeException(nameof(gameSystem), gameSystem, "Undefined game system"),
        };
    }
}
