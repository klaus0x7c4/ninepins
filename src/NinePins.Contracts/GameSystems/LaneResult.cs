using NinePins.Contracts.Validation;

namespace NinePins.Contracts.GameSystems;

/// <summary>
/// result of one player on one lane (set) as entered: full pins, total pins and misses; the clearing
/// pins are calculated (total − full)
/// </summary>
/// <remarks>
/// only the rules valid for every game system are checked here; the limits of a game system are
/// checked by <see cref="GameSystemRules.CheckLaneResult"/>
/// </remarks>
public sealed record LaneResult
{
    /// <summary>
    /// result of a lane that was not played, e.g. by a missing player of a team playing short
    /// </summary>
    public static readonly LaneResult Zero = new(0, 0, 0);

    /// <exception cref="DomainValidationException"><see cref="ValidationError.LaneResultNegative"/>,
    /// <see cref="ValidationError.TotalPinsLessThanFullPins"/></exception>
    public LaneResult(int fullPins, int totalPins, int misses)
    {
        if (fullPins < 0 || totalPins < 0 || misses < 0)
        {
            throw new DomainValidationException(ValidationError.LaneResultNegative);
        }
        if (totalPins < fullPins)
        {
            throw new DomainValidationException(ValidationError.TotalPinsLessThanFullPins);
        }

        FullPins = fullPins;
        TotalPins = totalPins;
        Misses = misses;
    }

    public int FullPins { get; }

    public int TotalPins { get; }

    public int Misses { get; }

    public int ClearingPins => TotalPins - FullPins;
}
