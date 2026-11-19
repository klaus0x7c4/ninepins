namespace NinePins.Contracts.GameSystems;

/// <summary>
/// difference of the total pins host − guest while a match is played (ADR-0020): only the lanes entered on both
/// sides are compared, so a side entered faster does not seem to lead
/// </summary>
/// <remarks>
/// a position without a player counts with 0 pins on every lane (team playing short, Q57), so its lanes count as
/// entered
/// </remarks>
public static class PinDifference
{
    /// <summary>
    /// difference of one duel or pairing
    /// </summary>
    /// <param name="host">lane results of the host position; null for a position without a player</param>
    /// <param name="guest">lane results of the guest position; null for a position without a player</param>
    /// <returns>null if no lane is entered on both sides</returns>
    public static int? ForPosition(IReadOnlyList<LaneResult?>? host, IReadOnlyList<LaneResult?>? guest)
    {
        if (host is null && guest is null)
        {
            return null;
        }

        var laneCount = Math.Max(host?.Count ?? 0, guest?.Count ?? 0);
        int? difference = null;
        for (var lane = 0; lane < laneCount; lane++)
        {
            var hostLane = host is null ? LaneResult.Zero : host[lane];
            var guestLane = guest is null ? LaneResult.Zero : guest[lane];
            if (hostLane is not null && guestLane is not null)
            {
                difference = (difference ?? 0) + hostLane.TotalPins - guestLane.TotalPins;
            }
        }
        return difference;
    }

    /// <summary>
    /// difference of the teams: the sum of the positions with lanes entered on both sides
    /// </summary>
    /// <param name="host">lane results per position of the host team, as for <see cref="GameSystemRules.Score"/></param>
    /// <param name="guest">lane results per position of the guest team</param>
    /// <returns>null if no lane is entered on both sides or a team has no player yet</returns>
    /// <exception cref="ArgumentException">different numbers of positions</exception>
    public static int? ForTeams(IReadOnlyList<IReadOnlyList<LaneResult?>?> host, IReadOnlyList<IReadOnlyList<LaneResult?>?> guest)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(guest);
        if (host.Count != guest.Count)
        {
            throw new ArgumentException($"Host team has {host.Count} positions, guest team {guest.Count}", nameof(guest));
        }
        // a team without any player has not played yet
        if (host.All(position => position is null) || guest.All(position => position is null))
        {
            return null;
        }

        int? difference = null;
        for (var position = 0; position < host.Count; position++)
        {
            if (ForPosition(host[position], guest[position]) is { } positionDifference)
            {
                difference = (difference ?? 0) + positionDifference;
            }
        }
        return difference;
    }
}
