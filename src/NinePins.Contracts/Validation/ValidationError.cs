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
    /// <summary>the team is already registered in the league</summary>
    TeamAlreadyRegisteredInLeague = 17,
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
    /// <summary>full pins, total pins or misses of a lane are negative</summary>
    LaneResultNegative = 27,
    /// <summary>the total pins of a lane are lower than its full pins</summary>
    TotalPinsLessThanFullPins = 28,
    /// <summary>more full pins on a lane than the full throws allow; argument: maximum full pins</summary>
    FullPinsTooHigh = 29,
    /// <summary>more clearing pins (total − full) on a lane than the clearing throws allow;
    /// argument: maximum clearing pins</summary>
    ClearingPinsTooHigh = 30,
    /// <summary>more misses on a lane than possible with the entered pins; argument: maximum misses</summary>
    MissesTooHigh = 31,
    /// <summary>the number of lanes of a venue is lower than 1</summary>
    LaneCountInvalid = 32,
    /// <summary>the match report is finished; it has to be reopened to change it</summary>
    MatchReportFinished = 33,
    /// <summary>host team and guest team are the same team</summary>
    HostAndGuestTeamSame = 34,
    /// <summary>match number longer than allowed; argument: maximum length</summary>
    MatchNumberTooLong = 35,
    /// <summary>the match day is lower than 1</summary>
    MatchDayInvalid = 36,
    /// <summary>referee name longer than allowed; argument: maximum length</summary>
    RefereeNameTooLong = 37,
    /// <summary>remarks longer than allowed; argument: maximum length</summary>
    RemarksTooLong = 38,
    /// <summary>team captain name longer than allowed; argument: maximum length</summary>
    CaptainNameTooLong = 39,
    /// <summary>no text entered for a checklist item</summary>
    ChecklistItemTextRequired = 40,
    /// <summary>checklist item text longer than allowed; argument: maximum length</summary>
    ChecklistItemTextTooLong = 41,
    /// <summary>the player is already in the line-up of this match (as player or substitute, Q59)</summary>
    PlayerAlreadyInLineUp = 42,
    /// <summary>a substitute needs a player on the position who is replaced</summary>
    SubstituteWithoutPlayer = 43,
    /// <summary>results can only be entered for a position with a player</summary>
    PositionWithoutPlayer = 44,
    /// <summary>the player cannot be removed from the position, because results are entered</summary>
    PlayerHasResults = 45,
    /// <summary>a lane number outside the lanes of the game system; argument: number of lanes</summary>
    LaneNumberInvalid = 46,
    /// <summary>finishing: lane results are missing</summary>
    ResultsIncomplete = 47,
    /// <summary>finishing: no start time entered</summary>
    StartTimeRequired = 48,
    /// <summary>finishing: no end time entered</summary>
    EndTimeRequired = 49,
    /// <summary>finishing: the name of a team captain is missing</summary>
    CaptainNameRequired = 50,
    /// <summary>an entry cannot be deleted, it is still referenced (foreign key violation, ADR-0015); SQLite
    /// does not report which reference, so the code is generic</summary>
    StillInUse = 52,
    /// <summary>image import: the file or the picture is too large (ADR-0017); arguments: maximum file size in
    /// MB, maximum number of megapixels</summary>
    ImageTooLarge = 53,
    /// <summary>image import: the file is no image in a supported format or is damaged (ADR-0017)</summary>
    ImageUnreadable = 54,
    /// <summary>season form: no start date entered</summary>
    SeasonStartRequired = 55,
    /// <summary>season form: no end date entered</summary>
    SeasonEndRequired = 56,
    /// <summary>league form: no season chosen (none exists yet)</summary>
    LeagueSeasonRequired = 57,
    /// <summary>league form: no association chosen (none exists yet)</summary>
    LeagueAssociationRequired = 58,
    /// <summary>player form: no gender chosen</summary>
    PlayerGenderRequired = 59,
    /// <summary>player form: no birth date entered</summary>
    PlayerBirthDateRequired = 60,
    /// <summary>player form: no club chosen (none exists yet)</summary>
    PlayerClubRequired = 61,
    /// <summary>team form: no club chosen (none exists yet)</summary>
    TeamClubRequired = 62,
    /// <summary>age group form: no gender chosen</summary>
    AgeGroupGenderRequired = 63,
    /// <summary>new match report: no league chosen (none exists in the current season)</summary>
    MatchReportLeagueRequired = 64,
    /// <summary>new match report: no host team chosen</summary>
    MatchReportHostTeamRequired = 65,
    /// <summary>new match report: no guest team chosen</summary>
    MatchReportGuestTeamRequired = 66,
    /// <summary>new match report: no date entered</summary>
    MatchReportDateRequired = 67,
    /// <summary>the match report is aborted (Q94); it has to be reopened to change it</summary>
    MatchReportAborted = 68,
    /// <summary>league: the allowed substitutions per team are not between 0 and the players per team (Q108)</summary>
    SubstitutionsOutOfRange = 69,
    /// <summary>a Sudden Victory is only played in the game systems that have one (120 throws, Q114)</summary>
    SuddenVictoryNotSupported = 70,
    /// <summary>a Sudden Victory is only entered if the report has Sudden Victory and all results are entered with
    /// a draw (equal MP and SP, Q114)</summary>
    SuddenVictoryNotPossible = 71,
    /// <summary>the Sudden Victory already has a winner, no further round is played</summary>
    SuddenVictoryAlreadyDecided = 72,
    /// <summary>pins of a round of the Sudden Victory below 0 or above the maximum; argument: maximum pins per team</summary>
    SuddenVictoryPinsOutOfRange = 73,
    /// <summary>a round of the Sudden Victory followed by another one must have equal pins</summary>
    SuddenVictoryMustBeEqual = 74,
    /// <summary>finish: the match ended in a draw and is not yet decided by a Sudden Victory (Q118)</summary>
    SuddenVictoryRequired = 75,
}
