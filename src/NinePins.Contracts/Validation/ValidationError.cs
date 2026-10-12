namespace NinePins.Contracts.Validation;

/// <summary>
/// violated domain rule, reported by <see cref="DomainValidationException"/>
/// </summary>
/// <remarks>
/// the UI shows the localized text of the resource key 'ValidationError.&lt;Value&gt;', formatted with
/// <see cref="DomainValidationException.Arguments"/> (ADR-0011). Values are never renumbered.
/// </remarks>
public enum ValidationError
{
    /// <summary>no name entered</summary>
    NameRequired = 1,
    /// <summary>name longer than allowed; argument: maximum length</summary>
    NameTooLong = 2,
    /// <summary>abbreviation longer than allowed; argument: maximum length</summary>
    AbbreviationTooLong = 3,
    /// <summary>no first name entered</summary>
    FirstNameRequired = 4,
    /// <summary>first name longer than allowed; argument: maximum length</summary>
    FirstNameTooLong = 5,
    /// <summary>no last name entered</summary>
    LastNameRequired = 6,
    /// <summary>last name longer than allowed; argument: maximum length</summary>
    LastNameTooLong = 7,
    /// <summary>pass number longer than allowed; argument: maximum length</summary>
    PassNumberTooLong = 8,
    /// <summary>no town entered</summary>
    TownRequired = 9,
    /// <summary>town longer than allowed; argument: maximum length</summary>
    TownTooLong = 10,
    /// <summary>pin material longer than allowed; argument: maximum length</summary>
    PinMaterialTooLong = 11,
    /// <summary>the end date of a season is not after its start date</summary>
    SeasonEndNotAfterStart = 12,
    /// <summary>an age limit is negative</summary>
    AgeNegative = 13,
    /// <summary>the maximum age is lower than the minimum age</summary>
    AgeRangeInvalid = 14,
    /// <summary>the end of a validity period is before its start</summary>
    ValidityRangeInvalid = 15,
    /// <summary>the game system is not played with this number of players per team;
    /// arguments: number of players, supported numbers (e.g. "4, 6")</summary>
    PlayersPerTeamNotSupported = 16,
    /// <summary>the team is already registered for the season of the league</summary>
    TeamAlreadyRegisteredInSeason = 17,
    /// <summary>the player already has a playing right in this team registration</summary>
    PlayerAlreadyRegistered = 18,
    /// <summary>an image without content</summary>
    ImageEmpty = 19,
    /// <summary>more than one age group matches a player; the age groups overlap</summary>
    AgeGroupAmbiguous = 20,
    /// <summary>the birth date is before the earliest plausible birth date; argument: earliest birth date</summary>
    BirthDateTooEarly = 21,
    /// <summary>the player is not born yet on the age reference date of the season</summary>
    BirthDateAfterAgeReferenceDate = 22,
    /// <summary>the age group overlaps with another one of the same gender in ages and validity;
    /// argument: name of the other age group</summary>
    AgeGroupOverlaps = 23,
    /// <summary>the start year of a sports year is out of range; arguments: lowest and highest start year</summary>
    SportsYearOutOfRange = 24,
    /// <summary>another player already has this pass number (Q50); checked when saving</summary>
    PassNumberInUse = 25,
    /// <summary>a venue already exists; there is exactly one per installation (Q13); checked when saving</summary>
    VenueAlreadyExists = 26,
}
