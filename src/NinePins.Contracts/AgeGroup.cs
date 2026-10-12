using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// gender-specific age group, e.g. "Senioren A" (male, 50 – 59) (Q30, Q38)
/// </summary>
/// <remarks>
/// the limits are ages on the reference date of the season (<see cref="Season.AgeReferenceDate"/>), not
/// birth years, so they stay valid every year. Changed rules (e.g. U18 became U19) are new age groups
/// with a validity period, so past matches keep their age group (Q48).
/// </remarks>
public class AgeGroup : Entity
{
    public const int MaxNameLength = 80;

    private string _name = string.Empty;
    private Gender _gender;

    /// <param name="name">see <see cref="Name"/></param>
    /// <param name="gender">see <see cref="Gender"/></param>
    /// <param name="minimumAge">null: no lower limit</param>
    /// <param name="maximumAge">null: no upper limit</param>
    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="SetAgeRange"/></exception>
    public AgeGroup(string name, Gender gender, int? minimumAge, int? maximumAge)
    {
        Name = name;
        Gender = gender;
        SetAgeRange(minimumAge, maximumAge);
    }

    protected AgeGroup()
    {
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    public virtual Gender Gender
    {
        get => _gender;
        set => _gender = Guard.Defined(value, nameof(Gender));
    }

    /// <summary>
    /// lowest included age; null: no lower limit
    /// </summary>
    public virtual int? MinimumAge { get; protected set; }

    /// <summary>
    /// highest included age; null: no upper limit
    /// </summary>
    public virtual int? MaximumAge { get; protected set; }

    /// <summary>
    /// first day the age group applies; null: no limit
    /// </summary>
    public virtual DateOnly? ValidFrom { get; protected set; }

    /// <summary>
    /// last day the age group applies; null: no limit
    /// </summary>
    public virtual DateOnly? ValidUntil { get; protected set; }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.AgeNegative"/>,
    /// <see cref="ValidationError.AgeRangeInvalid"/></exception>
    public virtual void SetAgeRange(int? minimumAge, int? maximumAge)
    {
        if (minimumAge < 0 || maximumAge < 0)
        {
            throw new DomainValidationException(ValidationError.AgeNegative);
        }
        if (maximumAge < minimumAge)
        {
            throw new DomainValidationException(ValidationError.AgeRangeInvalid);
        }

        MinimumAge = minimumAge;
        MaximumAge = maximumAge;
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.ValidityRangeInvalid"/></exception>
    public virtual void SetValidity(DateOnly? validFrom, DateOnly? validUntil)
    {
        if (validUntil < validFrom)
        {
            throw new DomainValidationException(ValidationError.ValidityRangeInvalid);
        }

        ValidFrom = validFrom;
        ValidUntil = validUntil;
    }

    public virtual bool IsValidOn(DateOnly date)
    {
        return !(date < ValidFrom) && !(date > ValidUntil);
    }

    /// <summary>
    /// whether a player of <paramref name="gender"/> with <paramref name="age"/> belongs to the age group;
    /// the validity period is not considered
    /// </summary>
    public virtual bool Includes(Gender gender, int age)
    {
        return gender == Gender && !(age < MinimumAge) && !(age > MaximumAge);
    }

    /// <summary>
    /// checks the age group against the other age groups before it is saved, so that the age group of a
    /// player is always unique
    /// </summary>
    /// <param name="ageGroups">all stored age groups; may contain this age group</param>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.AgeGroupOverlaps"/></exception>
    public virtual void CheckNoOverlap(IEnumerable<AgeGroup> ageGroups)
    {
        ArgumentNullException.ThrowIfNull(ageGroups);
        var overlapping = ageGroups.FirstOrDefault(OverlapsWith);
        if (overlapping is not null)
        {
            throw new DomainValidationException(ValidationError.AgeGroupOverlaps, overlapping.Name);
        }
    }

    /// <summary>
    /// whether both age groups can apply to the same player: same gender, overlapping ages and
    /// overlapping validity periods
    /// </summary>
    public virtual bool OverlapsWith(AgeGroup other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Equals(other) || Gender != other.Gender)
        {
            return false;
        }

        var agesOverlap = (MinimumAge ?? int.MinValue) <= (other.MaximumAge ?? int.MaxValue)
            && (other.MinimumAge ?? int.MinValue) <= (MaximumAge ?? int.MaxValue);
        var validityOverlaps = (ValidFrom ?? DateOnly.MinValue) <= (other.ValidUntil ?? DateOnly.MaxValue)
            && (other.ValidFrom ?? DateOnly.MinValue) <= (ValidUntil ?? DateOnly.MaxValue);
        return agesOverlap && validityOverlaps;
    }
}
