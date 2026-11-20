namespace NinePins.Desktop.ViewModels;

/// <summary>
/// display state of a set or a duel on the live score window (ADR-0022, Q96); the colors are in the theme
/// </summary>
public enum LaneOutcome
{
    /// <summary>
    /// not entered yet, or the position has no player; for a duel: not decided yet
    /// </summary>
    NotPlayed,

    /// <summary>
    /// entered, but the result of the opponent is still missing
    /// </summary>
    OpponentMissing,

    Won,

    Draw,

    Lost,
}
