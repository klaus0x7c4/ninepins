namespace NinePins.Desktop.ViewModels;

/// <summary>
/// one side of a row of the live score window: a position of a team with its figures (ADR-0022); the figures
/// are null while nothing is entered ("–")
/// </summary>
public sealed class LiveScorePlayer
{
    /// <summary>
    /// "J. Hofmann" or "J. Hofmann / R. Lange" with a substitute (Q99, Q106); null for a position without a
    /// player (<i>not filled</i>)
    /// </summary>
    public required string? Name { get; init; }

    public bool IsEmpty => Name is null;

    /// <summary>
    /// a substitute came in: the two names are shown smaller
    /// </summary>
    public bool HasSubstitute { get; init; }

    /// <summary>
    /// throws of the entered lanes (Q97)
    /// </summary>
    public int? Throws { get; init; }

    public int? FullPins { get; init; }

    public int? ClearingPins { get; init; }

    public int? Misses { get; init; }

    public int? TotalPins { get; init; }

    /// <summary>
    /// the total pins per set (120 throws) or lane (100/200 throws, as lane dots) with their display state
    /// </summary>
    public required IReadOnlyList<LiveScoreCell> Lanes { get; init; }

    /// <summary>
    /// set points of the decided sets; null while no set is decided or without set points
    /// </summary>
    public decimal? SetPoints { get; init; }

    /// <summary>
    /// match points of the duel, colored once the duel is decided
    /// </summary>
    public LiveScoreCell MatchPoints { get; init; } = LiveScoreCell.NotPlayed;
}

/// <summary>
/// a row of the live score window: the players on the same position of both teams
/// </summary>
public sealed record LiveScoreRow(LiveScorePlayer Host, LiveScorePlayer Guest);

/// <summary>
/// a team on the live score window: the name in the team band and its totals below the players
/// </summary>
/// <param name="SetPoints">null without set points (100/200 throws)</param>
/// <param name="DuelMatchPoints">
/// match points of the decided duels, without the additional ones for the team total pins; null in the 100/200 systems
/// </param>
public sealed record LiveScoreTeam(string Name, int FullPins, int ClearingPins, int Misses, decimal? SetPoints, decimal? DuelMatchPoints);
