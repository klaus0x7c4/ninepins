namespace NinePins.Contracts;

/// <summary>
/// playing right (*Spielrecht*) of a player for a team in a season; created by
/// <see cref="TeamRegistration.GrantPlayingRight"/>
/// </summary>
public class PlayingRight : Entity
{
    internal PlayingRight(TeamRegistration registration, Player player, bool isGuestPlayer)
    {
        Registration = registration;
        Player = player;
        IsGuestPlayer = isGuestPlayer;
    }

    protected PlayingRight()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets them
        Registration = null!;
        Player = null!;
    }

    public virtual TeamRegistration Registration { get; protected set; }

    public virtual Player Player { get; protected set; }

    /// <summary>
    /// the player belongs to another club and plays with a guest playing permit
    /// (*Gastspielgenehmigung*); determined when the right is granted, so a later change of the
    /// player's club does not change past seasons
    /// </summary>
    public virtual bool IsGuestPlayer { get; protected set; }
}
