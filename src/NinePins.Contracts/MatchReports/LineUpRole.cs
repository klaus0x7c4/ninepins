namespace NinePins.Contracts.MatchReports;

/// <summary>
/// role of a player on a position of the line-up; the value is stored, so values are never renumbered
/// </summary>
public enum LineUpRole
{
    /// <summary>player who starts on the position</summary>
    Player = 1,
    /// <summary>substitute who replaces the player during the match (*Auswechselspieler*)</summary>
    Substitute = 2,
}
