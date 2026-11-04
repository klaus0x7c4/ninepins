using NinePins.Contracts.GameSystems;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// entered result of a position on one lane; created by <see cref="MatchPosition.SetLaneResult"/>
/// </summary>
public class MatchLane : Entity
{
    internal MatchLane(MatchPosition position, int number, LaneResult result)
    {
        Position = position;
        Number = number;
        Change(result);
    }

    protected MatchLane()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets it
        Position = null!;
    }

    public virtual MatchPosition Position { get; protected set; }

    /// <summary>
    /// 1 to <see cref="GameSystemRules.LaneCount"/>
    /// </summary>
    public virtual int Number { get; protected set; }

    public virtual int FullPins { get; protected set; }

    public virtual int TotalPins { get; protected set; }

    public virtual int Misses { get; protected set; }

    public virtual LaneResult Result => new(FullPins, TotalPins, Misses);

    protected internal virtual void Change(LaneResult result)
    {
        FullPins = result.FullPins;
        TotalPins = result.TotalPins;
        Misses = result.Misses;
    }
}
