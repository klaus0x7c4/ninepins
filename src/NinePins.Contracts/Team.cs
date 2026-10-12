using System.Collections.ObjectModel;
using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// team of a club; registered once per season in a league (<see cref="TeamRegistration"/>)
/// </summary>
public class Team : Entity
{
    public const int MaxNameLength = 80;

    private readonly IList<TeamRegistration> _registrations = new List<TeamRegistration>();
    private string _name = string.Empty;

    /// <exception cref="DomainValidationException">see <see cref="Name"/></exception>
    public Team(string name, Club club)
    {
        ArgumentNullException.ThrowIfNull(club);

        Name = name;
        Club = club;
    }

    protected Team()
    {
        // always set by the public constructor; this one is only used by NHibernate, which sets it
        Club = null!;
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    /// <summary>
    /// a team does not change its club; players from other clubs are guest players
    /// </summary>
    public virtual Club Club { get; protected set; }

    public virtual IReadOnlyList<TeamRegistration> Registrations => new ReadOnlyCollection<TeamRegistration>(_registrations);

    /// <summary>
    /// registers the team in a league for the league's season
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.TeamAlreadyRegisteredInSeason"/></exception>
    public virtual TeamRegistration Register(League league)
    {
        ArgumentNullException.ThrowIfNull(league);
        if (GetRegistration(league.Season) is not null)
        {
            throw new DomainValidationException(ValidationError.TeamAlreadyRegisteredInSeason);
        }

        var registration = new TeamRegistration(this, league);
        _registrations.Add(registration);
        return registration;
    }

    /// <returns>false if the registration does not belong to this team</returns>
    public virtual bool RemoveRegistration(TeamRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);
        return _registrations.Remove(registration);
    }

    /// <returns>the registration for <paramref name="season"/> or null if the team is not registered</returns>
    public virtual TeamRegistration? GetRegistration(Season season)
    {
        ArgumentNullException.ThrowIfNull(season);
        return _registrations.FirstOrDefault(r => r.Season.Equals(season));
    }
}
