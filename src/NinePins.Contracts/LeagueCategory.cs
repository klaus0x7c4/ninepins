namespace NinePins.Contracts;

/// <summary>
/// category of a league as printed on the match report (e.g. "Landesklasse / Männer"); values as in
/// the Excel tool (Q47)
/// </summary>
public enum LeagueCategory
{
    SeniorWomen = 1,
    SeniorMen = 2,
    Women = 3,
    Men = 4,
    YouthFemale = 5,
    YouthMale = 6,
    Mixed = 7,
}
