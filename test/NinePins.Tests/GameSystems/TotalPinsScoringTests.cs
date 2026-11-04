using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using static NinePins.Tests.GameSystems.ScoringTestData;

namespace NinePins.Tests.GameSystems;

public class TotalPinsScoringTests
{
    [Theory]
    [InlineData(GameSystem.Throws100, 4, 2)]
    [InlineData(GameSystem.Throws100, 6, 2)]
    [InlineData(GameSystem.Throws200, 6, 4)]
    public void Score_MoreTotalPins_WinnerGetsTwoTablePoints(GameSystem gameSystem, int players, int lanes)
    {
        var host = Team(players, lanes, Lane(2, 60, 150));
        var guest = With(host, 0, 0, Lane(2, 61, 150));

        var score = GameSystemRules.For(gameSystem).Score(host, guest);

        Assert.True(score.IsComplete);
        Assert.Equal(0, score.Host.TablePoints);
        Assert.Equal(2, score.Guest.TablePoints);
        Assert.Equal(players * lanes * 210 + 1, score.Guest.Totals.TotalPins);
    }

    [Fact]
    public void Score_EqualTotalPins_DrawWithOneTablePointEach()
    {
        var team = Team(4, 2, Lane(2, 60, 150));

        var score = GameSystemRules.For(GameSystem.Throws100).Score(team, team);

        Assert.Equal(1, score.Host.TablePoints);
        Assert.Equal(1, score.Guest.TablePoints);
    }

    [Fact]
    public void Score_TotalPinsSystem_NoSetPointsAndMatchPoints()
    {
        var team = Team(4, 2, Lane(2, 60, 150));

        var score = GameSystemRules.For(GameSystem.Throws100).Score(team, team);

        Assert.Null(score.Host.SetPoints);
        Assert.Null(score.Host.DuelMatchPoints);
        Assert.Null(score.Host.AdditionalMatchPoints);
        Assert.Null(score.Host.MatchPoints);
        Assert.All(score.Host.Positions, p => Assert.Null(p.LaneSetPoints));
        Assert.All(score.Host.Positions, p => Assert.Null(p.SetPoints));
        Assert.All(score.Host.Positions, p => Assert.Null(p.MatchPoints));
    }

    [Fact]
    public void Score_TotalPinsSystem_Placements()
    {
        var host = With(Team(4, 2, Lane(2, 60, 150)), 1, 0, Lane(2, 70, 150));

        var score = GameSystemRules.For(GameSystem.Throws100).Score(host, host);

        Assert.Equal([2, 1, 2, 2], score.Host.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_LaneMissing_NoTablePoints()
    {
        var team = Team(4, 2, Lane(2, 60, 150));

        var score = GameSystemRules.For(GameSystem.Throws100).Score(With(team, 2, 1, null), team);

        Assert.False(score.IsComplete);
        Assert.Null(score.Host.TablePoints);
        Assert.Null(score.Guest.TablePoints);
        Assert.Equal(7 * 210, score.Host.Totals.TotalPins);
    }
}
