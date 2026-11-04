namespace NinePins.Contracts.GameSystems;

/// <summary>
/// sums of lane results, e.g. of a player or a team
/// </summary>
public sealed record PinTotals(int FullPins, int ClearingPins, int TotalPins, int Misses)
{
    public static readonly PinTotals Zero = new(0, 0, 0, 0);

    internal PinTotals Add(LaneResult lane)
    {
        return new(FullPins + lane.FullPins, ClearingPins + lane.ClearingPins, TotalPins + lane.TotalPins, Misses + lane.Misses);
    }

    internal PinTotals Add(PinTotals other)
    {
        return new(FullPins + other.FullPins, ClearingPins + other.ClearingPins, TotalPins + other.TotalPins, Misses + other.Misses);
    }
}
