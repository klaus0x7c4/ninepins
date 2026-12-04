using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

public class LeagueTests
{
    [Theory]
    [InlineData(GameSystem.Throws120, 4)]
    [InlineData(GameSystem.Throws120, 6)]
    [InlineData(GameSystem.Throws100, 4)]
    [InlineData(GameSystem.Throws100, 6)]
    [InlineData(GameSystem.Throws200, 6)]
    public void Constructor_SupportedPlayersPerTeam_Accepted(GameSystem gameSystem, int playersPerTeam)
    {
        var league = new League("Kreisliga", TestData.Season(), TestData.Association(), LeagueCategory.Mixed, gameSystem, playersPerTeam);

        Assert.Equal(gameSystem, league.GameSystem);
        Assert.Equal(playersPerTeam, league.PlayersPerTeam);
    }

    [Theory]
    [InlineData(GameSystem.Throws120, 5)]
    [InlineData(GameSystem.Throws100, 0)]
    [InlineData(GameSystem.Throws200, 4)]
    public void Constructor_UnsupportedPlayersPerTeam_ThrowsPlayersPerTeamNotSupported(GameSystem gameSystem, int playersPerTeam)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new League("Kreisliga", TestData.Season(), TestData.Association(), LeagueCategory.Men, gameSystem, playersPerTeam));

        Assert.Equal(ValidationError.PlayersPerTeamNotSupported, exception.Error);
        Assert.Equal(playersPerTeam, exception.Arguments[0]);
    }

    [Theory]
    [InlineData(4, 1)]
    [InlineData(6, 2)]
    public void Constructor_PlayersPerTeam_DefaultMaxSubstitutions(int playersPerTeam, int expected)
    {
        var league = new League("Kreisliga", TestData.Season(), TestData.Association(), LeagueCategory.Men, GameSystem.Throws120, playersPerTeam);

        Assert.Equal(expected, league.MaxSubstitutionsPerTeam);
    }

    [Fact]
    public void SetGameSystem_OtherPlayersPerTeam_ResetsMaxSubstitutions()
    {
        var league = new League("Jugendliga", TestData.Season(), TestData.Association(), LeagueCategory.YouthMale, GameSystem.Throws120, 4)
        {
            MaxSubstitutionsPerTeam = 2,
        };

        league.SetGameSystem(GameSystem.Throws100, 4);
        Assert.Equal(2, league.MaxSubstitutionsPerTeam);

        league.SetGameSystem(GameSystem.Throws100, 6);
        Assert.Equal(2, league.MaxSubstitutionsPerTeam);

        league.SetGameSystem(GameSystem.Throws100, 4);
        Assert.Equal(1, league.MaxSubstitutionsPerTeam);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    public void MaxSubstitutionsPerTeam_OutOfRange_ThrowsSubstitutionsOutOfRange(int value)
    {
        var league = new League("Kreisliga", TestData.Season(), TestData.Association(), LeagueCategory.Men, GameSystem.Throws120, 4);

        var exception = Assert.Throws<DomainValidationException>(() => league.MaxSubstitutionsPerTeam = value);

        Assert.Equal(ValidationError.SubstitutionsOutOfRange, exception.Error);
    }

    [Fact]
    public void SetGameSystem_UnsupportedCombination_KeepsPreviousGameSystem()
    {
        var league = new League("Kreisliga", TestData.Season(), TestData.Association(), LeagueCategory.Men, GameSystem.Throws120, 4);

        Assert.Throws<DomainValidationException>(() => league.SetGameSystem(GameSystem.Throws200, 4));

        Assert.Equal(GameSystem.Throws120, league.GameSystem);
        Assert.Equal(4, league.PlayersPerTeam);
    }

    [Fact]
    public void SetGameSystem_UndefinedGameSystem_ThrowsArgumentOutOfRange()
    {
        var league = TestData.League();

        Assert.Throws<ArgumentOutOfRangeException>(() => league.SetGameSystem((GameSystem)42, 6));
    }

    [Fact]
    public void Category_UndefinedValue_ThrowsArgumentOutOfRange()
    {
        var league = TestData.League();

        Assert.Throws<ArgumentOutOfRangeException>(() => league.Category = 0);
    }

    [Fact]
    public void Constructor_NameTooLong_ThrowsNameTooLong()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new League(
            new string('L', League.MaxNameLength + 1), TestData.Season(), TestData.Association(), LeagueCategory.Men, GameSystem.Throws120, 6));

        Assert.Equal(ValidationError.NameTooLong, exception.Error);
    }

    [Fact]
    public void Constructor_NoSeason_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new League("Kreisliga", null!, TestData.Association(), LeagueCategory.Men, GameSystem.Throws120, 6));
    }

    [Fact]
    public void Constructor_NoAssociation_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new League("Kreisliga", TestData.Season(), null!, LeagueCategory.Men, GameSystem.Throws120, 6));
    }

    [Fact]
    public void Constructor_New_PlayingRightsRequired()
    {
        Assert.False(TestData.League().AllClubPlayersEligible);
    }

    [Fact]
    public void Constructor_New_LeagueMatch()
    {
        Assert.Equal(MatchKind.LeagueMatch, TestData.League().MatchType);
    }

    [Fact]
    public void MatchType_UndefinedValue_ThrowsArgumentOutOfRange()
    {
        var league = TestData.League();

        Assert.Throws<ArgumentOutOfRangeException>(() => league.MatchType = 0);
    }

    [Fact]
    public void CreateFriendlyMatch_SeasonAndAssociation_ClubMatchWithAllClubPlayersEligible()
    {
        var league = DefaultLeague.CreateFriendlyMatch(TestData.Season(), TestData.Association());

        Assert.Equal(MatchKind.ClubMatch, league.MatchType);
        Assert.True(league.AllClubPlayersEligible);
    }

}
