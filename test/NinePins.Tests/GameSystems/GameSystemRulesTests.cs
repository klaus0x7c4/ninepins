using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.GameSystems;

public class GameSystemRulesTests
{
    private static readonly GameSystemRules Throws120 = GameSystemRules.For(GameSystem.Throws120);

    [Fact]
    public void For_EveryGameSystem_ReturnsRulesOfThatGameSystem()
    {
        foreach (var gameSystem in Enum.GetValues<GameSystem>())
        {
            var rules = GameSystemRules.For(gameSystem);

            Assert.Equal(gameSystem, rules.GameSystem);
            Assert.NotEmpty(rules.SupportedPlayersPerTeam);
        }
    }

    [Fact]
    public void For_UndefinedGameSystem_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GameSystemRules.For((GameSystem)99));
    }

    [Fact]
    public void All_EveryGameSystem_Contained()
    {
        Assert.Equal(Enum.GetValues<GameSystem>().Order(), GameSystemRules.All.Select(rules => rules.GameSystem).Order());
    }

    [Theory]
    [InlineData(GameSystem.Throws120, 4, 15, 15, 120, new[] { 4, 6 })]
    [InlineData(GameSystem.Throws100, 2, 25, 25, 100, new[] { 4, 6 })]
    [InlineData(GameSystem.Throws200, 4, 25, 25, 200, new[] { 6 })]
    public void For_GameSystem_LanesThrowsAndPlayers(GameSystem gameSystem, int lanes, int fullThrows, int clearingThrows,
        int throwsPerPlayer, int[] playersPerTeam)
    {
        var rules = GameSystemRules.For(gameSystem);

        Assert.Equal(lanes, rules.LaneCount);
        Assert.Equal(fullThrows, rules.FullThrowsPerLane);
        Assert.Equal(clearingThrows, rules.ClearingThrowsPerLane);
        Assert.Equal(throwsPerPlayer, rules.ThrowsPerPlayer);
        Assert.Equal(playersPerTeam, rules.SupportedPlayersPerTeam);
    }

    [Theory]
    [InlineData(GameSystem.Throws120, 12)]
    [InlineData(GameSystem.Throws100, 20)]
    [InlineData(GameSystem.Throws200, 20)]
    public void PlayingTimePerLane_GameSystem_FixedMinutes(GameSystem gameSystem, int minutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(minutes), GameSystemRules.For(gameSystem).PlayingTimePerLane);
    }

    [Theory]
    [InlineData(GameSystem.Throws120, 4, 4, 96)]
    [InlineData(GameSystem.Throws120, 4, 2, 192)]
    [InlineData(GameSystem.Throws120, 6, 4, 144)]
    [InlineData(GameSystem.Throws120, 6, 6, 96)]
    [InlineData(GameSystem.Throws100, 4, 4, 80)]
    [InlineData(GameSystem.Throws200, 6, 4, 240)]
    public void EstimatePlayingTime_PlayersAndVenueLanes_RoundsTimesLanesTimesPlayingTime(
        GameSystem gameSystem, int playersPerTeam, int venueLanes, int expectedMinutes)
    {
        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), GameSystemRules.For(gameSystem).EstimatePlayingTime(playersPerTeam, venueLanes));
    }

    [Fact]
    public void EstimatePlayingTime_PlayersNotDivisibleByLanes_LastRoundCounted()
    {
        // 12 players on 8 lanes: 2 rounds
        Assert.Equal(TimeSpan.FromMinutes(96), Throws120.EstimatePlayingTime(6, 8));
    }

    [Fact]
    public void EstimatePlayingTime_NoLanes_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Throws120.EstimatePlayingTime(4, 0));
    }

    [Fact]
    public void CheckLaneResult_MaximumPins_Accepted()
    {
        Throws120.CheckLaneResult(new LaneResult(fullPins: 135, totalPins: 270, misses: 0));
    }

    [Fact]
    public void CheckLaneResult_AllThrowsMissed_Accepted()
    {
        Throws120.CheckLaneResult(new LaneResult(fullPins: 0, totalPins: 0, misses: 30));
    }

    [Fact]
    public void CheckLaneResult_FullPinsAboveMaximum_ThrowsFullPinsTooHigh()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Throws120.CheckLaneResult(new LaneResult(fullPins: 136, totalPins: 136, misses: 0)));

        Assert.Equal(ValidationError.FullPinsTooHigh, exception.Error);
        Assert.Equal([135], exception.Arguments);
    }

    [Fact]
    public void CheckLaneResult_ClearingPinsAboveMaximum_ThrowsClearingPinsTooHigh()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Throws120.CheckLaneResult(new LaneResult(fullPins: 90, totalPins: 226, misses: 0)));

        Assert.Equal(ValidationError.ClearingPinsTooHigh, exception.Error);
        Assert.Equal([135], exception.Arguments);
    }

    [Fact]
    public void CheckLaneResult_MissesOfThePins_Accepted()
    {
        // 83 full pins need at least 10 throws (5 misses possible), 35 clearing pins at least 4 (11 misses possible)
        Throws120.CheckLaneResult(new LaneResult(fullPins: 83, totalPins: 118, misses: 16));
    }

    [Fact]
    public void CheckLaneResult_MoreMissesThanPossibleWithThePins_ThrowsMissesTooHigh()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Throws120.CheckLaneResult(new LaneResult(fullPins: 83, totalPins: 118, misses: 17)));

        Assert.Equal(ValidationError.MissesTooHigh, exception.Error);
        Assert.Equal([16], exception.Arguments);
    }

    [Fact]
    public void CheckLaneResult_Throws100Maximum_Accepted()
    {
        GameSystemRules.For(GameSystem.Throws100).CheckLaneResult(new LaneResult(fullPins: 225, totalPins: 450, misses: 0));
    }

    [Fact]
    public void Score_UnsupportedNumberOfPlayers_ThrowsArgument()
    {
        var team = ScoringTestData.Team(5, lanes: 4);

        Assert.Throws<ArgumentException>(() => Throws120.Score(team, team));
    }

    [Fact]
    public void Score_DifferentNumbersOfPlayers_ThrowsArgument()
    {
        Assert.Throws<ArgumentException>(() => Throws120.Score(ScoringTestData.Team(4, lanes: 4), ScoringTestData.Team(6, lanes: 4)));
    }

    [Fact]
    public void Score_WrongNumberOfLanes_ThrowsArgument()
    {
        var team = ScoringTestData.Team(4, lanes: 2);

        Assert.Throws<ArgumentException>(() => Throws120.Score(team, team));
    }
}
