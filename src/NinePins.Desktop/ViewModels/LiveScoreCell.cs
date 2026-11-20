namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a colored cell of the live score window: the total pins of a set or the match points of a duel with its
/// display state
/// </summary>
/// <param name="Value">null: nothing to show ("–")</param>
public sealed record LiveScoreCell(decimal? Value, LaneOutcome Outcome)
{
    public static readonly LiveScoreCell NotPlayed = new(null, LaneOutcome.NotPlayed);

    /// <summary>
    /// a result is entered (lane dots of the 100/200 systems)
    /// </summary>
    public bool IsEntered => Value is not null;

    public bool IsNotPlayed => Outcome == LaneOutcome.NotPlayed;

    public bool IsOpponentMissing => Outcome == LaneOutcome.OpponentMissing;

    public bool IsWon => Outcome == LaneOutcome.Won;

    public bool IsDraw => Outcome == LaneOutcome.Draw;

    public bool IsLost => Outcome == LaneOutcome.Lost;

    /// <summary>
    /// the outcome of a comparison for one side from the points both sides got (set points of a set, match points
    /// of a duel)
    /// </summary>
    /// <param name="own">points of this side; null: not decided</param>
    /// <param name="opponent">points of the opponent; null: not decided</param>
    internal static LaneOutcome Compare(decimal? own, decimal? opponent)
    {
        if (own is not { } mine || opponent is not { } theirs)
        {
            return LaneOutcome.NotPlayed;
        }
        return mine > theirs ? LaneOutcome.Won : mine < theirs ? LaneOutcome.Lost : LaneOutcome.Draw;
    }
}
