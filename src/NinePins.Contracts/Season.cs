using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// season, identical to the sports year: by default 1 July – 30 June of the following year (Q37)
/// </summary>
public class Season : Entity
{
    public const int MaxNameLength = 80;
    public const int SportsYearStartMonth = 7;
    public const int MinSportsYear = 1900;
    public const int MaxSportsYear = 2999;

    private string _name = string.Empty;

    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="SetPeriod"/></exception>
    public Season(string name, DateOnly startDate, DateOnly endDate)
    {
        Name = name;
        SetPeriod(startDate, endDate);
    }

    protected Season()
    {
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    public virtual DateOnly StartDate { get; protected set; }

    /// <summary>
    /// last day of the season
    /// </summary>
    public virtual DateOnly EndDate { get; protected set; }

    /// <summary>
    /// the age of a player is the age reached within the season, i.e. on its last day (Q29)
    /// </summary>
    public virtual DateOnly AgeReferenceDate => EndDate;

    /// <summary>
    /// creates the sports year starting on 1 July of <paramref name="startYear"/>, named e.g. "2026/2027"
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.SportsYearOutOfRange"/></exception>
    public static Season CreateSportsYear(int startYear)
    {
        if (startYear is < MinSportsYear or > MaxSportsYear)
        {
            throw new DomainValidationException(ValidationError.SportsYearOutOfRange, MinSportsYear, MaxSportsYear);
        }

        return new Season(
            $"{startYear}/{startYear + 1}",
            new DateOnly(startYear, SportsYearStartMonth, 1),
            new DateOnly(startYear + 1, SportsYearStartMonth, 1).AddDays(-1));
    }

    /// <summary>
    /// creates the sports year containing <paramref name="date"/>, e.g. a default for a new season
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.SportsYearOutOfRange"/></exception>
    public static Season CreateSportsYearContaining(DateOnly date)
    {
        return CreateSportsYear(date.Month >= SportsYearStartMonth ? date.Year : date.Year - 1);
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.SeasonEndNotAfterStart"/></exception>
    public virtual void SetPeriod(DateOnly startDate, DateOnly endDate)
    {
        if (endDate <= startDate)
        {
            throw new DomainValidationException(ValidationError.SeasonEndNotAfterStart);
        }

        StartDate = startDate;
        EndDate = endDate;
    }

    public virtual bool Contains(DateOnly date)
    {
        return date >= StartDate && date <= EndDate;
    }
}
