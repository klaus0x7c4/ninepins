namespace NinePins.Contracts.GameSystems;

/// <summary>
/// what decided a match with Sudden Victory, in the order in which it is compared (Q129)
/// </summary>
public enum WinCriterion
{
    /// <summary>more match points</summary>
    MatchPoints = 1,
    /// <summary>equal match points, more set points</summary>
    SetPoints = 2,
    /// <summary>equal match points and set points</summary>
    SuddenVictory = 3,
}
