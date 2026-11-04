using NinePins.Contracts.GameSystems;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// league of a season, e.g. "3. Landesklasse Männer – 120 Wurf, Staffel II"; the division
/// (*Staffel*) is part of the name
/// </summary>
public class League : Entity
{
    public const int MaxNameLength = 120;

    private string _name = string.Empty;
    private LeagueCategory _category;

    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="SetGameSystem"/></exception>
    public League(string name, Season season, LeagueCategory category, GameSystem gameSystem, int playersPerTeam)
    {
        ArgumentNullException.ThrowIfNull(season);

        Name = name;
        Season = season;
        Category = category;
        SetGameSystem(gameSystem, playersPerTeam);
    }

    protected League()
    {
        // always set by the public constructor; this one is only used by NHibernate, which sets it
        Season = null!;
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    /// <summary>
    /// a league belongs to one season; the team registrations of the season refer to it
    /// </summary>
    public virtual Season Season { get; protected set; }

    public virtual LeagueCategory Category
    {
        get => _category;
        set => _category = Guard.Defined(value, nameof(Category));
    }

    public virtual GameSystem GameSystem { get; protected set; }

    public virtual int PlayersPerTeam { get; protected set; }

    /// <summary>
    /// sets the game system together with the number of players per team, as only certain
    /// combinations are allowed (e.g. 200 throws: always 6 players)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.PlayersPerTeamNotSupported"/></exception>
    public virtual void SetGameSystem(GameSystem gameSystem, int playersPerTeam)
    {
        var supported = GameSystemRules.For(Guard.Defined(gameSystem)).SupportedPlayersPerTeam;
        if (!supported.Contains(playersPerTeam))
        {
            throw new DomainValidationException(ValidationError.PlayersPerTeamNotSupported, playersPerTeam, string.Join(", ", supported));
        }

        GameSystem = gameSystem;
        PlayersPerTeam = playersPerTeam;
    }
}
