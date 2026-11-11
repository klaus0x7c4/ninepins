using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

public class SeasonTests
{
    [Fact]
    public void CreateSportsYear_StartYear_FirstJulyToThirtiethJune()
    {
        var season = Season.CreateSportsYear(2026);

        Assert.Equal("2026/2027", season.Name);
        Assert.Equal(new DateOnly(2026, 7, 1), season.StartDate);
        Assert.Equal(new DateOnly(2027, 6, 30), season.EndDate);
        Assert.Equal(new DateOnly(2027, 6, 30), season.AgeReferenceDate);
    }

    [Theory]
    [InlineData(Season.MinSportsYear - 1)]
    [InlineData(Season.MaxSportsYear + 1)]
    [InlineData(9999)]
    public void CreateSportsYear_StartYearOutOfRange_ThrowsSportsYearOutOfRange(int startYear)
    {
        var exception = Assert.Throws<DomainValidationException>(() => Season.CreateSportsYear(startYear));

        Assert.Equal(ValidationError.SportsYearOutOfRange, exception.Error);
        Assert.Equal([Season.MinSportsYear, Season.MaxSportsYear], exception.Arguments);
    }

    [Theory]
    [InlineData(Season.MinSportsYear)]
    [InlineData(Season.MaxSportsYear)]
    public void CreateSportsYear_StartYearAtLimit_Accepted(int startYear)
    {
        var season = Season.CreateSportsYear(startYear);

        Assert.Equal(startYear, season.StartDate.Year);
    }

    [Theory]
    [InlineData("2026-07-01", 2026)]
    [InlineData("2027-06-30", 2026)]
    [InlineData("2026-06-30", 2025)]
    [InlineData("2026-12-31", 2026)]
    public void CreateSportsYearContaining_Date_SeasonStartYear(string date, int expectedStartYear)
    {
        var season = Season.CreateSportsYearContaining(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(new DateOnly(expectedStartYear, 7, 1), season.StartDate);
    }

    [Theory]
    [InlineData("2026-08-01", "2026-08-01")]
    [InlineData("2026-08-01", "2026-07-31")]
    public void Constructor_EndNotAfterStart_ThrowsSeasonEndNotAfterStart(string start, string end)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new Season("2026/2027",
            DateOnly.Parse(start, System.Globalization.CultureInfo.InvariantCulture),
            DateOnly.Parse(end, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(ValidationError.SeasonEndNotAfterStart, exception.Error);
    }

    [Fact]
    public void SetPeriod_InvalidPeriod_KeepsPreviousPeriod()
    {
        var season = Season.CreateSportsYear(2026);

        Assert.Throws<DomainValidationException>(() => season.SetPeriod(new DateOnly(2026, 8, 1), new DateOnly(2026, 1, 1)));

        Assert.Equal(new DateOnly(2026, 7, 1), season.StartDate);
        Assert.Equal(new DateOnly(2027, 6, 30), season.EndDate);
    }

    [Fact]
    public void SetPeriod_DeviatingPeriod_AgeReferenceDateIsEndDate()
    {
        var season = Season.CreateSportsYear(2026);

        season.SetPeriod(new DateOnly(2026, 8, 1), new DateOnly(2027, 7, 31));

        Assert.Equal(new DateOnly(2027, 7, 31), season.AgeReferenceDate);
    }

    [Theory]
    [InlineData("2026-06-30", false)]
    [InlineData("2026-07-01", true)]
    [InlineData("2027-06-30", true)]
    [InlineData("2027-07-01", false)]
    public void Contains_Date_TrueWithinSeasonIncludingBoundaries(string date, bool expected)
    {
        var season = Season.CreateSportsYear(2026);

        Assert.Equal(expected, season.Contains(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void FindCurrent_SeasonContainingToday_ThatSeasonAlsoIfNotNewest()
    {
        var current = Season.CreateSportsYear(2026);
        Season[] seasons = [Season.CreateSportsYear(2025), Season.CreateSportsYear(2027), current];

        Assert.Same(current, Season.FindCurrent(seasons, new DateOnly(2027, 3, 14)));
    }

    [Fact]
    public void FindCurrent_NoSeasonContainingToday_Newest()
    {
        var newest = Season.CreateSportsYear(2024);
        Season[] seasons = [Season.CreateSportsYear(2022), newest, Season.CreateSportsYear(2023)];

        Assert.Same(newest, Season.FindCurrent(seasons, new DateOnly(2027, 3, 14)));
    }

    [Fact]
    public void FindCurrent_NoSeason_Null()
    {
        Assert.Null(Season.FindCurrent([], new DateOnly(2027, 3, 14)));
    }

    [Fact]
    public void FindContaining_OverlappingSeasons_StartedLast()
    {
        var sportsYear = Season.CreateSportsYear(2026);
        var cup = new Season("Pokal 2027", new DateOnly(2027, 1, 1), new DateOnly(2027, 5, 31));

        Assert.Same(cup, Season.FindContaining([cup, sportsYear], new DateOnly(2027, 3, 14)));
        Assert.Same(cup, Season.FindContaining([sportsYear, cup], new DateOnly(2027, 3, 14)));
    }

    [Fact]
    public void FindContaining_NoSeasonContainingDate_Null()
    {
        Assert.Null(Season.FindContaining([Season.CreateSportsYear(2024)], new DateOnly(2027, 3, 14)));
    }
}
