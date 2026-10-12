using System.Globalization;
using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

/// <summary>
/// age group calculation with the TKV age groups of season 2026/2027 and their boundary dates
/// (docs/requirements/domain-model.md)
/// </summary>
public class AgeGroupCalculatorTests
{
    private static readonly Season Season2026 = Season.CreateSportsYear(2026);

    private static readonly IReadOnlyList<AgeGroup> TkvAgeGroups =
    [
        new("Jugend U10", Gender.Male, null, 9),
        new("Jugend U14", Gender.Male, 10, 14),
        new("Jugend U19", Gender.Male, 15, 19),
        new("U23 (Junioren)", Gender.Male, 20, 23),
        new("Männer (allgemein)", Gender.Male, 24, 49),
        new("Senioren A", Gender.Male, 50, 59),
        new("Senioren B", Gender.Male, 60, 69),
        new("Senioren C", Gender.Male, 70, null),
        new("Jugend U10", Gender.Female, null, 9),
        new("Jugend U14", Gender.Female, 10, 14),
        new("Jugend U19", Gender.Female, 15, 19),
        new("U23 (Juniorinnen)", Gender.Female, 20, 23),
        new("Frauen (allgemein)", Gender.Female, 24, 49),
        new("Seniorinnen A", Gender.Female, 50, 59),
        new("Seniorinnen B", Gender.Female, 60, 69),
        new("Seniorinnen C", Gender.Female, 70, null),
    ];

    [Theory]
    [InlineData("2008-03-15", 19)]
    [InlineData("2008-06-30", 19)]
    [InlineData("2008-07-01", 18)]
    [InlineData("2027-06-30", 0)]
    public void GetAge_BirthDate_AgeOnLastDayOfSeason(string birthDate, int expected)
    {
        Assert.Equal(expected, AgeGroupCalculator.GetAge(Date(birthDate), Season2026));
    }

    [Fact]
    public void GetAge_BornAfterLastDayOfSeason_ThrowsBirthDateAfterAgeReferenceDate()
    {
        var exception = Assert.Throws<DomainValidationException>(() => AgeGroupCalculator.GetAge(Date("2027-07-01"), Season2026));

        Assert.Equal(ValidationError.BirthDateAfterAgeReferenceDate, exception.Error);
    }

    [Theory]
    [InlineData("2008-02-29", "2027-02-27", 18)]
    [InlineData("2008-02-29", "2027-02-28", 19)]
    [InlineData("2008-02-29", "2027-03-01", 19)]
    [InlineData("2008-02-29", "2028-02-29", 20)]
    public void GetAge_BornOnLeapDay_CompletedYears(string birthDate, string referenceDate, int expected)
    {
        Assert.Equal(expected, AgeGroupCalculator.GetAge(Date(birthDate), Date(referenceDate)));
    }

    [Theory]
    // boundary dates of the TKV table "Altersklassen für die Saison 2026/2027"
    [InlineData("2027-06-30", "Jugend U10")]
    [InlineData("2017-07-01", "Jugend U10")]
    [InlineData("2017-06-30", "Jugend U14")]
    [InlineData("2012-07-01", "Jugend U14")]
    [InlineData("2012-06-30", "Jugend U19")]
    [InlineData("2007-07-01", "Jugend U19")]
    [InlineData("2007-06-30", "U23 (Junioren)")]
    [InlineData("2003-07-01", "U23 (Junioren)")]
    [InlineData("2003-06-30", "Männer (allgemein)")]
    [InlineData("1977-07-01", "Männer (allgemein)")]
    [InlineData("1977-06-30", "Senioren A")]
    [InlineData("1967-07-01", "Senioren A")]
    [InlineData("1967-06-30", "Senioren B")]
    [InlineData("1957-07-01", "Senioren B")]
    [InlineData("1957-06-30", "Senioren C")]
    [InlineData("1930-01-01", "Senioren C")]
    // example of the DKBC rule: reaches 19 within the season
    [InlineData("2008-03-15", "Jugend U19")]
    public void FindAgeGroup_MaleBirthDate_TkvAgeGroup(string birthDate, string expected)
    {
        var group = AgeGroupCalculator.FindAgeGroup(TkvAgeGroups, Gender.Male, Date(birthDate), Season2026);

        Assert.NotNull(group);
        Assert.Equal(expected, group.Name);
        Assert.Equal(Gender.Male, group.Gender);
    }

    [Theory]
    [InlineData("2017-07-01", "Jugend U10")]
    [InlineData("2007-06-30", "U23 (Juniorinnen)")]
    [InlineData("2003-06-30", "Frauen (allgemein)")]
    [InlineData("1977-06-30", "Seniorinnen A")]
    [InlineData("1967-06-30", "Seniorinnen B")]
    [InlineData("1957-06-30", "Seniorinnen C")]
    public void FindAgeGroup_FemaleBirthDate_TkvAgeGroup(string birthDate, string expected)
    {
        var group = AgeGroupCalculator.FindAgeGroup(TkvAgeGroups, Gender.Female, Date(birthDate), Season2026);

        Assert.NotNull(group);
        Assert.Equal(expected, group.Name);
        Assert.Equal(Gender.Female, group.Gender);
    }

    [Fact]
    public void FindAgeGroup_Player_UsesGenderAndBirthDate()
    {
        var player = TestData.Player(gender: Gender.Female, birthDate: Date("1960-01-01"));

        var group = AgeGroupCalculator.FindAgeGroup(TkvAgeGroups, player, Season2026);

        Assert.Equal("Seniorinnen B", group?.Name);
    }

    [Fact]
    public void FindAgeGroup_SamePlayerNextSeason_NextAgeGroup()
    {
        var birthDate = Date("2012-06-30");

        Assert.Equal("Jugend U19", AgeGroupCalculator.FindAgeGroup(TkvAgeGroups, Gender.Male, birthDate, Season2026)?.Name);
        Assert.Equal("Jugend U14", AgeGroupCalculator.FindAgeGroup(TkvAgeGroups, Gender.Male, birthDate, Season.CreateSportsYear(2025))?.Name);
    }

    [Fact]
    public void FindAgeGroup_NoMatchingAgeGroup_Null()
    {
        var groups = new[] { new AgeGroup("Senioren A", Gender.Male, 50, 59) };

        Assert.Null(AgeGroupCalculator.FindAgeGroup(groups, Gender.Male, Date("2000-01-01"), Season2026));
    }

    [Fact]
    public void FindAgeGroup_OverlappingAgeGroups_ThrowsAgeGroupAmbiguous()
    {
        var groups = new[]
        {
            new AgeGroup("Jugend U18", Gender.Male, 15, 18),
            new AgeGroup("Jugend U19", Gender.Male, 15, 19),
        };

        var exception = Assert.Throws<DomainValidationException>(
            () => AgeGroupCalculator.FindAgeGroup(groups, Gender.Male, Date("2010-01-01"), Season2026));

        Assert.Equal(ValidationError.AgeGroupAmbiguous, exception.Error);
    }

    [Theory]
    [InlineData(2019, "Jugend U18")]
    [InlineData(2020, "Jugend U19")]
    public void FindAgeGroup_AgeGroupReplacedBySuccessor_AgeGroupValidInSeason(int seasonStartYear, string expected)
    {
        var old = new AgeGroup("Jugend U18", Gender.Male, 15, 18);
        old.SetValidity(null, new DateOnly(2020, 6, 30));
        var successor = new AgeGroup("Jugend U19", Gender.Male, 15, 19);
        successor.SetValidity(new DateOnly(2020, 7, 1), null);
        var season = Season.CreateSportsYear(seasonStartYear);
        // 16 years old in both seasons
        var birthDate = new DateOnly(seasonStartYear - 15, 1, 1);

        var group = AgeGroupCalculator.FindAgeGroup([old, successor], Gender.Male, birthDate, season);

        Assert.Equal(expected, group?.Name);
    }

    private static DateOnly Date(string value) => DateOnly.Parse(value, CultureInfo.InvariantCulture);
}
