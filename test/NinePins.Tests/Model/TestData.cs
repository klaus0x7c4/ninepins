using NinePins.Contracts;

namespace NinePins.Tests.Model;

/// <summary>
/// invented master data for tests
/// </summary>
internal static class TestData
{
    public static Association Association() => new("Testkegelverband", "TKX");

    public static Club Club(string name = "KSV Musterstadt") => new(name);

    public static Player Player(Club? club = null, Gender gender = Gender.Male, DateOnly? birthDate = null)
        => new("Max", "Mustermann", birthDate ?? new DateOnly(1990, 5, 17), gender, club ?? Club());

    public static Season Season(int startYear = 2026) => Contracts.Season.CreateSportsYear(startYear);

    public static League League(Season? season = null, Association? association = null)
        => new("Landesklasse Männer", season ?? Season(), association ?? Association(), LeagueCategory.Men, GameSystem.Throws120, 6);

    public static Team Team(Club? club = null) => new("KSV Musterstadt I", club ?? Club());
}
