namespace NinePins.Contracts;

/// <summary>
/// game system a league or match report is played with (see docs/requirements/game-systems.md);
/// the value is stored, so values are never renumbered
/// </summary>
/// <remarks>
/// the rules of a game system are implemented by <see cref="GameSystems.GameSystemRules"/>
/// (<see cref="GameSystems.GameSystemRules.For"/>)
/// </remarks>
public enum GameSystem
{
    /// <summary>international system: 4 lanes × 30 throws, set points and match points</summary>
    Throws120 = 1,
    /// <summary>2 lanes × 50 throws, total pins only</summary>
    Throws100 = 2,
    /// <summary>4 lanes × 50 throws, total pins only</summary>
    Throws200 = 3,
}
