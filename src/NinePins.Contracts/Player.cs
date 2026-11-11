using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// player of a club; the playing rights for a team are held by the <see cref="TeamRegistration"/> of a
/// season
/// </summary>
public class Player : ArchivableEntity
{
    public const int MaxNameLength = 80;
    public const int MaxPassNumberLength = 20;

    /// <summary>
    /// earliest plausible birth date; rejects e.g. an unset date (0001-01-01)
    /// </summary>
    public static readonly DateOnly MinBirthDate = new(1900, 1, 1);

    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string? _passNumber;
    private DateOnly _birthDate;
    private Gender _gender;
    // always set by the public constructor; the protected one is only used by NHibernate, which sets it
    private Club _club = null!;

    /// <exception cref="DomainValidationException">see <see cref="FirstName"/>, <see cref="LastName"/>,
    /// <see cref="BirthDate"/></exception>
    public Player(string firstName, string lastName, DateOnly birthDate, Gender gender, Club club)
    {
        FirstName = firstName;
        LastName = lastName;
        BirthDate = birthDate;
        Gender = gender;
        Club = club;
    }

    protected Player()
    {
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.FirstNameRequired"/>,
    /// <see cref="ValidationError.FirstNameTooLong"/></exception>
    public virtual string FirstName
    {
        get => _firstName;
        set => _firstName = Guard.RequiredText(value, MaxNameLength, ValidationError.FirstNameRequired, ValidationError.FirstNameTooLong);
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.LastNameRequired"/>,
    /// <see cref="ValidationError.LastNameTooLong"/></exception>
    public virtual string LastName
    {
        get => _lastName;
        set => _lastName = Guard.RequiredText(value, MaxNameLength, ValidationError.LastNameRequired, ValidationError.LastNameTooLong);
    }

    /// <summary>
    /// the report prints the birth month and year; the age group is calculated from it
    /// </summary>
    /// <remarks>
    /// a birth date in the future is not checked here, because the entity does not know today's date
    /// (coding guidelines: <see cref="TimeProvider"/>); the age group calculation rejects a player not
    /// born yet on the age reference date of the season
    /// </remarks>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.BirthDateTooEarly"/></exception>
    public virtual DateOnly BirthDate
    {
        get => _birthDate;
        set
        {
            if (value < MinBirthDate)
            {
                throw new DomainValidationException(ValidationError.BirthDateTooEarly, MinBirthDate);
            }
            _birthDate = value;
        }
    }

    public virtual Gender Gender
    {
        get => _gender;
        set => _gender = Guard.Defined(value, nameof(Gender));
    }

    /// <summary>
    /// pass number / player ID of the association; optional, but unique if given (Q50, checked when
    /// saving)
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.PassNumberTooLong"/></exception>
    public virtual string? PassNumber
    {
        get => _passNumber;
        set => _passNumber = Guard.OptionalText(value, MaxPassNumberLength, ValidationError.PassNumberTooLong);
    }

    /// <summary>
    /// home club
    /// </summary>
    public virtual Club Club
    {
        get => _club;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _club = value;
        }
    }

    /// <summary>
    /// optional passport-style photo, e.g. for the lane result display (Q45)
    /// </summary>
    public virtual Image? Photo { get; set; }
}
