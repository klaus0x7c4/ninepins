namespace NinePins.Contracts.MatchReports;

/// <summary>
/// player or substitute on a position of the line-up, with a copy of the printed player data (Q53);
/// created by <see cref="MatchPosition.SetPlayer"/> / <see cref="MatchPosition.SetSubstitute"/>
/// </summary>
public class MatchPlayer : Entity
{
    public const int MaxNameLength = Player.MaxNameLength;
    public const int MaxPassNumberLength = Player.MaxPassNumberLength;
    public const int MaxAgeGroupNameLength = AgeGroup.MaxNameLength;

    internal MatchPlayer(MatchPosition position, LineUpRole role, Player player, StandInMarker? standIn, AgeGroup? ageGroup)
    {
        Position = position;
        Role = role;
        Player = player;
        StandIn = standIn;
        // also set by Copy; assigned here for the compiler's null analysis
        FirstName = player.FirstName;
        LastName = player.LastName;
        Copy(ageGroup);
    }

    protected MatchPlayer()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets them
        Position = null!;
        Player = null!;
        FirstName = null!;
        LastName = null!;
    }

    public virtual MatchPosition Position { get; protected set; }

    public virtual LineUpRole Role { get; protected set; }

    public virtual Player Player { get; protected set; }

    /// <summary>
    /// marker of a stand-in player from another team of the club (<c>[E]</c>/<c>[OE]</c>, Q31); null: player
    /// of the team
    /// </summary>
    public virtual StandInMarker? StandIn { get; protected set; }

    public virtual string FirstName { get; protected set; }

    public virtual string LastName { get; protected set; }

    public virtual string FullName => $"{FirstName} {LastName}";

    /// <summary>
    /// e.g. "Mustermann, Max", as printed on the line-up sheet and the tally sheet (Q132)
    /// </summary>
    public virtual string FullNameLastFirst => $"{LastName}, {FirstName}";

    public virtual string? PassNumber { get; protected set; }

    /// <summary>
    /// the report prints the birth month and year (Q27)
    /// </summary>
    public virtual DateOnly BirthDate { get; protected set; }

    /// <summary>
    /// age group of the player in the season of the match, determined when the player is set or the copied
    /// data are refreshed (<see cref="MatchReport.RefreshMasterData"/>)
    /// </summary>
    public virtual string? AgeGroupName { get; protected set; }

    /// <summary>
    /// copies the printed data from <see cref="Player"/>
    /// </summary>
    protected internal virtual void CopyPlayerData(AgeGroup? ageGroup)
    {
        Copy(ageGroup);
    }

    // not virtual, as it is called by the constructor
    private void Copy(AgeGroup? ageGroup)
    {
        FirstName = Player.FirstName;
        LastName = Player.LastName;
        PassNumber = Player.PassNumber;
        BirthDate = Player.BirthDate;
        AgeGroupName = ageGroup?.Name;
    }
}
