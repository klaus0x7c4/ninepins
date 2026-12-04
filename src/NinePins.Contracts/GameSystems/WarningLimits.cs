namespace NinePins.Contracts.GameSystems;

/// <summary>
/// limits for warnings on unusual values of a match report (Q65); defaults per game system:
/// <see cref="GameSystemRules.DefaultWarningLimits"/>, can be changed with <c>with</c>
/// </summary>
/// <param name="MinTotalPinsPerLane">warning below these total pins on a lane (a lane with 0 pins, e.g. of a
/// missing player, is not warned)</param>
/// <param name="MaxTotalPinsPerLane">warning above these total pins on a lane</param>
/// <param name="MaxFullPinsPerLane">warning above these full pins on a lane</param>
/// <param name="MaxClearingPinsPerLane">warning above these clearing pins on a lane</param>
/// <param name="MaxMissesPerLane">warning above these misses on a lane</param>
/// <param name="MaxDurationFactor">warning if the match takes longer than this factor × the estimated pure
/// playing time (<see cref="GameSystemRules.EstimatePlayingTime"/>); shorter than the pure playing time is
/// always warned</param>
/// <remarks>the allowed substitutions per team are a setting of the league (League.MaxSubstitutionsPerTeam, Q108)</remarks>
public sealed record WarningLimits(
    int MinTotalPinsPerLane,
    int MaxTotalPinsPerLane,
    int MaxFullPinsPerLane,
    int MaxClearingPinsPerLane,
    int MaxMissesPerLane,
    double MaxDurationFactor)
{
    public const double DefaultMaxDurationFactor = 2;
}
