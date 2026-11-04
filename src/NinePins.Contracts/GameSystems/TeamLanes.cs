namespace NinePins.Contracts.GameSystems;

/// <summary>
/// lane results of one team with the values every game system needs: totals, completeness, placements
/// </summary>
/// <remarks>
/// a position without a player (null) counts with <see cref="LaneResult.Zero"/> on every lane and gets
/// no placement (team playing short, Q57); if the team has no player at all, it has not played yet and
/// its positions count as not entered
/// </remarks>
internal sealed class TeamLanes
{
    public TeamLanes(IReadOnlyList<IReadOnlyList<LaneResult?>?> positions, int laneCount)
    {
        var hasPlayers = positions.Any(lanes => lanes is not null);
        var emptyLanes = Enumerable.Repeat(hasPlayers ? LaneResult.Zero : null, laneCount).ToList();

        PositionEmpty = [.. positions.Select(lanes => lanes is null)];
        Positions = [.. positions.Select(lanes => lanes ?? emptyLanes)];
        PositionTotals = [.. Positions.Select(Sum)];
        PositionComplete = [.. Positions.Select(lanes => lanes.All(lane => lane is not null))];
        IsComplete = PositionComplete.All(complete => complete);
        Totals = PositionTotals.Aggregate(PinTotals.Zero, (sum, totals) => sum.Add(totals));
        Placements = IsComplete ? Rank(PositionTotals, PositionEmpty) : [.. positions.Select(_ => (int?)null)];
    }

    /// <summary>
    /// lane results per position; a position without a player is filled as described in the remarks
    /// </summary>
    public IReadOnlyList<IReadOnlyList<LaneResult?>> Positions { get; }

    public IReadOnlyList<bool> PositionEmpty { get; }

    public IReadOnlyList<PinTotals> PositionTotals { get; }

    public IReadOnlyList<bool> PositionComplete { get; }

    public bool IsComplete { get; }

    public PinTotals Totals { get; }

    public IReadOnlyList<int?> Placements { get; }

    private static PinTotals Sum(IReadOnlyList<LaneResult?> lanes)
    {
        return lanes.OfType<LaneResult>().Aggregate(PinTotals.Zero, (sum, lane) => sum.Add(lane));
    }

    /// <summary>
    /// placement within the team: more total pins, then more clearing pins, then fewer misses;
    /// still tied → same placement and the following one is skipped (1, 2, 2, 4); positions without a
    /// player are not placed
    /// </summary>
    private static IReadOnlyList<int?> Rank(IReadOnlyList<PinTotals> totals, IReadOnlyList<bool> empty)
    {
        var placed = totals.Where((_, position) => !empty[position]).ToList();
        return [.. totals.Select((position, index) =>
            empty[index] ? null : (int?)(1 + placed.Count(other => IsBetter(other, position))))];
    }

    private static bool IsBetter(PinTotals a, PinTotals b)
    {
        if (a.TotalPins != b.TotalPins)
        {
            return a.TotalPins > b.TotalPins;
        }
        if (a.ClearingPins != b.ClearingPins)
        {
            return a.ClearingPins > b.ClearingPins;
        }
        return a.Misses < b.Misses;
    }
}
