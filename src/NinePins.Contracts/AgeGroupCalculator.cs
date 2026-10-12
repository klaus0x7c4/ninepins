using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// determines the age group of a player in a season (DKBC sports regulations, Q29): the age reached
/// within the season, i.e. on its last day, decides
/// </summary>
public static class AgeGroupCalculator
{
    /// <summary>
    /// age of a player born on <paramref name="birthDate"/> on the reference date of
    /// <paramref name="season"/>
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.BirthDateAfterAgeReferenceDate"/>
    /// if the player is not born yet on the reference date</exception>
    public static int GetAge(DateOnly birthDate, Season season)
    {
        ArgumentNullException.ThrowIfNull(season);
        if (birthDate > season.AgeReferenceDate)
        {
            throw new DomainValidationException(ValidationError.BirthDateAfterAgeReferenceDate);
        }
        return GetAge(birthDate, season.AgeReferenceDate);
    }

    /// <summary>
    /// completed years on <paramref name="referenceDate"/>
    /// </summary>
    /// <remarks>
    /// a player born on 29 February reaches the next age on 28 February in non-leap years
    /// </remarks>
    public static int GetAge(DateOnly birthDate, DateOnly referenceDate)
    {
        var age = referenceDate.Year - birthDate.Year;
        if (referenceDate < birthDate.AddYears(age))
        {
            age--;
        }
        return age;
    }

    /// <summary>
    /// the age group of <paramref name="player"/> in <paramref name="season"/>
    /// </summary>
    /// <inheritdoc cref="FindAgeGroup(IEnumerable{AgeGroup}, Gender, DateOnly, Season)"/>
    public static AgeGroup? FindAgeGroup(IEnumerable<AgeGroup> ageGroups, Player player, Season season)
    {
        ArgumentNullException.ThrowIfNull(player);
        return FindAgeGroup(ageGroups, player.Gender, player.BirthDate, season);
    }

    /// <summary>
    /// the age group a player of <paramref name="gender"/> born on <paramref name="birthDate"/> belongs
    /// to in <paramref name="season"/>; only age groups valid on the season's reference date are
    /// considered
    /// </summary>
    /// <returns>null if no age group matches</returns>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.AgeGroupAmbiguous"/> if more
    /// than one age group matches (prevented by <see cref="AgeGroup.CheckNoOverlap"/>),
    /// <see cref="ValidationError.BirthDateAfterAgeReferenceDate"/></exception>
    public static AgeGroup? FindAgeGroup(IEnumerable<AgeGroup> ageGroups, Gender gender, DateOnly birthDate, Season season)
    {
        ArgumentNullException.ThrowIfNull(ageGroups);
        ArgumentNullException.ThrowIfNull(season);

        var age = GetAge(birthDate, season);
        var matches = ageGroups
            .Where(g => g.IsValidOn(season.AgeReferenceDate) && g.Includes(gender, age))
            .Take(2)
            .ToList();
        if (matches.Count > 1)
        {
            throw new DomainValidationException(ValidationError.AgeGroupAmbiguous);
        }
        return matches.SingleOrDefault();
    }
}
