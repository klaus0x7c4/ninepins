using System.Collections.ObjectModel;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// registration of a team for a season in a league; holds the players with their playing rights
/// (Q9). Created by <see cref="Team.Register"/>.
/// </summary>
/// <remarks>
/// stand-in players from other teams of the club are not registered; they are selected per match
/// </remarks>
public class TeamRegistration : Entity
{
    private readonly IList<PlayingRight> _playingRights = new List<PlayingRight>();

    internal TeamRegistration(Team team, League league)
    {
        Team = team;
        League = league;
    }

    protected TeamRegistration()
    {
        // always set by the internal constructor; this one is only used by NHibernate, which sets them
        Team = null!;
        League = null!;
    }

    public virtual Team Team { get; protected set; }

    public virtual League League { get; protected set; }

    public virtual Season Season => League.Season;

    public virtual IReadOnlyList<PlayingRight> PlayingRights => new ReadOnlyCollection<PlayingRight>(_playingRights);

    /// <summary>
    /// grants <paramref name="player"/> the playing right for the team in this season; a player of
    /// another club becomes a guest player (guest playing permit)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.PlayerAlreadyRegistered"/></exception>
    public virtual PlayingRight GrantPlayingRight(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (HasPlayingRight(player))
        {
            throw new DomainValidationException(ValidationError.PlayerAlreadyRegistered);
        }

        var playingRight = new PlayingRight(this, player, isGuestPlayer: !player.Club.Equals(Team.Club));
        _playingRights.Add(playingRight);
        return playingRight;
    }

    /// <returns>false if the player had no playing right in this registration</returns>
    public virtual bool RevokePlayingRight(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        var playingRight = _playingRights.FirstOrDefault(p => p.Player.Equals(player));
        return playingRight is not null && _playingRights.Remove(playingRight);
    }

    public virtual bool HasPlayingRight(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return _playingRights.Any(p => p.Player.Equals(player));
    }
}
