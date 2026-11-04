using NinePins.Contracts.GameSystems;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts.MatchReports;

/// <summary>
/// host or guest team of a match report with its line-up; created with the report
/// </summary>
public class MatchTeam : Entity
{
    public const int MaxTeamNameLength = Team.MaxNameLength;
    public const int MaxCaptainNameLength = 80;

    private readonly IList<MatchPosition> _positions = new List<MatchPosition>();
    // always set by the internal constructor; the protected one is only used by NHibernate, which sets it
    private Team _team = null!;
    private string? _captainName;
    private bool? _refereeOk;

    /// <remarks>host and guest team are checked by the report</remarks>
    internal MatchTeam(MatchReport report, MatchSide side, Team team, int positions)
    {
        Report = report;
        Side = side;
        _team = team;
        TeamName = team.Name;
        for (var number = 1; number <= positions; number++)
        {
            _positions.Add(new MatchPosition(this, number));
        }
    }

    protected MatchTeam()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets them
        Report = null!;
        TeamName = null!;
    }

    public virtual MatchReport Report { get; protected set; }

    public virtual MatchSide Side { get; protected set; }

    /// <summary>
    /// the team; setting it copies its name. If the host team is replaced by a team of another
    /// association, the association name and the checklist of that association are copied (answers of the
    /// old checklist are lost).
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/>,
    /// <see cref="ValidationError.HostAndGuestTeamSame"/></exception>
    public virtual Team Team
    {
        get => _team;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            MatchReportGuard.InProgress(Report);
            if (Report.Teams.Any(t => t.Side != Side && t.Team.Equals(value)))
            {
                throw new DomainValidationException(ValidationError.HostAndGuestTeamSame);
            }
            var associationChanged = !_team.Club.Association.Equals(value.Club.Association);
            _team = value;
            TeamName = value.Name;
            if (Side == MatchSide.Host && associationChanged)
            {
                Report.CopyAssociation(value.Club.Association);
            }
        }
    }

    /// <summary>
    /// printed team name, copied from the team (Q53)
    /// </summary>
    public virtual string TeamName { get; protected set; }

    /// <summary>
    /// name of the team captain (*Mannschaftsführer*); required to finish the report (Q61)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.CaptainNameTooLong"/>,
    /// <see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual string? CaptainName
    {
        get => _captainName;
        set
        {
            MatchReportGuard.InProgress(Report);
            _captainName = Guard.OptionalText(value, MaxCaptainNameLength, ValidationError.CaptainNameTooLong);
        }
    }

    /// <summary>
    /// "referee OK" of the team on the checklist; null: not answered
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.MatchReportFinished"/></exception>
    public virtual bool? RefereeOk
    {
        get => _refereeOk;
        set
        {
            MatchReportGuard.InProgress(Report);
            _refereeOk = value;
        }
    }

    /// <summary>
    /// positions of the line-up, ordered by number
    /// </summary>
    public virtual IReadOnlyList<MatchPosition> Positions => [.. _positions.OrderBy(p => p.Number)];

    /// <summary>
    /// substitutions of the team (positions with a substitute)
    /// </summary>
    public virtual int SubstitutionCount => _positions.Count(p => p.Substitute is not null);

    /// <param name="number">1 to <see cref="MatchReport.PlayersPerTeam"/></param>
    /// <exception cref="ArgumentOutOfRangeException">no such position</exception>
    public virtual MatchPosition GetPosition(int number)
    {
        return _positions.SingleOrDefault(p => p.Number == number)
            ?? throw new ArgumentOutOfRangeException(nameof(number), number, "No such position");
    }

    /// <summary>
    /// lane results per position for the scoring (<see cref="GameSystemRules.Score"/>); null for an
    /// empty position
    /// </summary>
    public virtual IReadOnlyList<IReadOnlyList<LaneResult?>?> GetLaneResults()
    {
        return [.. Positions.Select(p => p.GetLaneResults())];
    }

    /// <summary>
    /// refreshes the copied team name and player data (<see cref="MatchReport.RefreshMasterData"/>)
    /// </summary>
    protected internal virtual void RefreshMasterData(IEnumerable<AgeGroup> ageGroups, Season season)
    {
        TeamName = _team.Name;
        foreach (var position in _positions)
        {
            position.RefreshPlayers(ageGroups, season);
        }
    }
}
