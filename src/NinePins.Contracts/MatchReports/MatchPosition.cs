using NinePins.Contracts.GameSystems;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// position (*Startplatz*) of a team's line-up: the player, an optional substitute and the lane
/// results; created with the team
/// </summary>
/// <remarks>
/// the lane results stay on the position, they are not split between player and substitute (Q8). A
/// position may stay empty when a team plays short; it counts with 0 pins (Q57).
/// </remarks>
public class MatchPosition : Entity
{
    private readonly IList<MatchPlayer> _players = new List<MatchPlayer>();
    private readonly IList<MatchLane> _lanes = new List<MatchLane>();

    internal MatchPosition(MatchTeam matchTeam, int number)
    {
        MatchTeam = matchTeam;
        Number = number;
    }

    protected MatchPosition()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets it
        MatchTeam = null!;
    }

    public virtual MatchTeam MatchTeam { get; protected set; }

    /// <summary>
    /// 1 to <see cref="MatchReport.PlayersPerTeam"/>; duels are played between the same numbers
    /// </summary>
    public virtual int Number { get; protected set; }

    /// <summary>
    /// player and substitute of the position
    /// </summary>
    public virtual IReadOnlyList<MatchPlayer> Players => [.. _players.OrderBy(p => p.Role)];

    /// <summary>
    /// the player who starts on the position; null if the position is empty
    /// </summary>
    public virtual MatchPlayer? StartingPlayer => _players.SingleOrDefault(p => p.Role == LineUpRole.Player);

    /// <summary>
    /// at most one substitute per position (Q58)
    /// </summary>
    public virtual MatchPlayer? Substitute => _players.SingleOrDefault(p => p.Role == LineUpRole.Substitute);

    public virtual bool IsEmpty => StartingPlayer is null;

    /// <summary>
    /// entered lane results, ordered by lane number
    /// </summary>
    public virtual IReadOnlyList<MatchLane> Lanes => [.. _lanes.OrderBy(l => l.Number)];

    /// <summary>
    /// throws of the entered lanes, e.g. 60 after two lanes of the 120 throws system
    /// </summary>
    public virtual int Throws => _lanes.Count * MatchTeam.Report.Rules.ThrowsPerLane;

    /// <summary>
    /// sets (or replaces) the player starting on the position
    /// </summary>
    /// <remarks><c>ageGroups</c>: all stored age groups; the age group of the player in the season of the
    /// match (<see cref="MatchReport.AgeGroupSeason"/>) is printed on the report. <c>standIn</c>: marker of a
    /// stand-in player from another team of the club, selected by the user (Q31).</remarks>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.PlayerAlreadyInLineUp"/>, the errors of
    /// <see cref="AgeGroupCalculator.FindAgeGroup(IEnumerable{AgeGroup}, Player, Season)"/></exception>
    public virtual MatchPlayer SetPlayer(Player player, IEnumerable<AgeGroup> ageGroups, StandInMarker? standIn = null)
    {
        return Set(LineUpRole.Player, player, ageGroups, standIn);
    }

    /// <summary>
    /// sets (or replaces) the substitute of the position; the throw number of the substitution is only
    /// entered in the remarks (Q58)
    /// </summary>
    /// <inheritdoc cref="SetPlayer"/>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.SubstituteWithoutPlayer"/>, <see cref="ValidationError.PlayerAlreadyInLineUp"/>,
    /// the errors of <see cref="AgeGroupCalculator.FindAgeGroup(IEnumerable{AgeGroup}, Player, Season)"/></exception>
    public virtual MatchPlayer SetSubstitute(Player player, IEnumerable<AgeGroup> ageGroups, StandInMarker? standIn = null)
    {
        MatchReportGuard.InProgress(MatchTeam.Report);
        if (IsEmpty)
        {
            throw new DomainValidationException(ValidationError.SubstituteWithoutPlayer);
        }
        return Set(LineUpRole.Substitute, player, ageGroups, standIn);
    }

    /// <summary>
    /// removes the player, the position becomes empty
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.SubstituteWithoutPlayer"/> if a
    /// substitute is set, <see cref="ValidationError.PlayerHasResults"/> if lane results are entered,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual void RemovePlayer()
    {
        MatchReportGuard.InProgress(MatchTeam.Report);
        if (Substitute is not null)
        {
            throw new DomainValidationException(ValidationError.SubstituteWithoutPlayer);
        }
        if (_lanes.Count > 0)
        {
            throw new DomainValidationException(ValidationError.PlayerHasResults);
        }
        Remove(LineUpRole.Player);
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual void RemoveSubstitute()
    {
        MatchReportGuard.InProgress(MatchTeam.Report);
        Remove(LineUpRole.Substitute);
    }

    /// <param name="lane">1 to <see cref="GameSystemRules.LaneCount"/></param>
    /// <returns>null if the result is not entered yet</returns>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.LaneNumberInvalid"/></exception>
    public virtual LaneResult? GetLaneResult(int lane)
    {
        CheckLaneNumber(lane);
        return _lanes.SingleOrDefault(l => l.Number == lane)?.Result;
    }

    /// <summary>
    /// enters, changes or (with null) removes the result of a lane
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.LaneNumberInvalid"/>,
    /// <see cref="ValidationError.PositionWithoutPlayer"/>, the errors of
    /// <see cref="GameSystemRules.CheckLaneResult"/>, <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual void SetLaneResult(int lane, LaneResult? result)
    {
        MatchReportGuard.InProgress(MatchTeam.Report);
        CheckLaneNumber(lane);
        var existing = _lanes.SingleOrDefault(l => l.Number == lane);
        if (result is null)
        {
            if (existing is not null)
            {
                _lanes.Remove(existing);
            }
            return;
        }

        if (IsEmpty)
        {
            throw new DomainValidationException(ValidationError.PositionWithoutPlayer);
        }
        MatchTeam.Report.Rules.CheckLaneResult(result);
        if (existing is null)
        {
            _lanes.Add(new MatchLane(this, lane, result));
        }
        else
        {
            existing.Change(result);
        }
    }

    /// <summary>
    /// lane results for the scoring (<see cref="GameSystemRules.Score"/>): one entry per lane of the game
    /// system, null if not entered
    /// </summary>
    /// <returns>null if the position is empty (team playing short, Q57)</returns>
    public virtual IReadOnlyList<LaneResult?>? GetLaneResults()
    {
        if (IsEmpty)
        {
            return null;
        }
        var laneCount = MatchTeam.Report.Rules.LaneCount;
        return [.. Enumerable.Range(1, laneCount).Select(lane => _lanes.SingleOrDefault(l => l.Number == lane)?.Result)];
    }

    /// <summary>
    /// refreshes the copied data of player and substitute (<see cref="MatchReport.RefreshMasterData"/>)
    /// </summary>
    protected internal virtual void RefreshPlayers(IEnumerable<AgeGroup> ageGroups, Season season)
    {
        var groups = ageGroups as IReadOnlyCollection<AgeGroup> ?? [.. ageGroups];
        foreach (var entry in _players)
        {
            entry.CopyPlayerData(AgeGroupCalculator.FindAgeGroup(groups, entry.Player, season));
        }
    }

    private MatchPlayer Set(LineUpRole role, Player player, IEnumerable<AgeGroup> ageGroups, StandInMarker? standIn)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(ageGroups);
        MatchReportGuard.InProgress(MatchTeam.Report);
        var current = _players.SingleOrDefault(p => p.Role == role);
        var existing = MatchTeam.Report.FindInLineUp(player);
        if (existing is not null && !ReferenceEquals(existing, current))
        {
            throw new DomainValidationException(ValidationError.PlayerAlreadyInLineUp);
        }

        var ageGroup = AgeGroupCalculator.FindAgeGroup(ageGroups, player, MatchTeam.Report.AgeGroupSeason);
        var entry = new MatchPlayer(this, role, player, Guard.Defined(standIn), ageGroup);
        if (current is not null)
        {
            _players.Remove(current);
        }
        _players.Add(entry);
        return entry;
    }

    private void Remove(LineUpRole role)
    {
        var current = _players.SingleOrDefault(p => p.Role == role);
        if (current is not null)
        {
            _players.Remove(current);
        }
    }

    private void CheckLaneNumber(int lane)
    {
        var laneCount = MatchTeam.Report.Rules.LaneCount;
        if (lane < 1 || lane > laneCount)
        {
            throw new DomainValidationException(ValidationError.LaneNumberInvalid, laneCount);
        }
    }
}
