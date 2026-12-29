using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using static NinePins.Tests.GameSystems.ScoringTestData;

namespace NinePins.Tests.GameSystems;

public class Throws120ScoringTests
{
    private static readonly GameSystemRules Rules = GameSystemRules.For(GameSystem.Throws120);

    [Fact]
    public void Score_SampleReport4Players_ResultOfTheReport()
    {
        var score = Rules.Score(Sample4PlayersHost, Sample4PlayersGuest);

        Assert.True(score.IsComplete);
        Assert.Equal(new PinTotals(FullPins: 1417, ClearingPins: 574, TotalPins: 1991, Misses: 48), score.Host.Totals);
        Assert.Equal(new PinTotals(FullPins: 1388, ClearingPins: 647, TotalPins: 2035, Misses: 28), score.Guest.Totals);
        Assert.Equal(8.5m, score.Host.SetPoints);
        Assert.Equal(7.5m, score.Guest.SetPoints);
        Assert.Equal(2m, score.Host.DuelMatchPoints);
        Assert.Equal(2m, score.Guest.DuelMatchPoints);
        Assert.Equal(0m, score.Host.AdditionalMatchPoints);
        Assert.Equal(2m, score.Guest.AdditionalMatchPoints);
        Assert.Equal(2m, score.Host.MatchPoints);
        Assert.Equal(4m, score.Guest.MatchPoints);
        Assert.Equal(0, score.Host.TablePoints);
        Assert.Equal(2, score.Guest.TablePoints);
    }

    [Fact]
    public void Score_SampleReport4Players_PositionsOfTheReport()
    {
        var score = Rules.Score(Sample4PlayersHost, Sample4PlayersGuest);

        Assert.Equal([488, 478, 511, 514], score.Host.Positions.Select(p => p.Totals.TotalPins));
        Assert.Equal([1m, 1.5m, 3m, 3m], score.Host.Positions.Select(p => p.SetPoints));
        Assert.Equal([3m, 2.5m, 1m, 1m], score.Guest.Positions.Select(p => p.SetPoints));
        Assert.Equal([0m, 0m, 1m, 1m], score.Host.Positions.Select(p => p.MatchPoints));
        Assert.Equal([1m, 1m, 0m, 0m], score.Guest.Positions.Select(p => p.MatchPoints));
        Assert.Equal([3, 4, 2, 1], score.Host.Positions.Select(p => p.Placement));
        Assert.Equal([2, 1, 3, 4], score.Guest.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_LaneWithEqualPins_HalfSetPointEach()
    {
        // sample report, 2nd duel, 3rd lane: 126 : 126
        var score = Rules.Score(Sample4PlayersHost, Sample4PlayersGuest);

        Assert.Equal([1m, 0m, 0.5m, 0m], score.Host.Positions[1].LaneSetPoints!);
        Assert.Equal([0m, 1m, 0.5m, 1m], score.Guest.Positions[1].LaneSetPoints!);
    }

    [Fact]
    public void Score_SampleReport6Players_ResultOfTheReport()
    {
        var score = Rules.Score(Sample6PlayersHost, Sample6PlayersGuest);

        Assert.True(score.IsComplete);
        Assert.Equal(new PinTotals(FullPins: 2075, ClearingPins: 1037, TotalPins: 3112, Misses: 28), score.Host.Totals);
        Assert.Equal(new PinTotals(FullPins: 2135, ClearingPins: 995, TotalPins: 3130, Misses: 44), score.Guest.Totals);
        Assert.Equal(11m, score.Host.SetPoints);
        Assert.Equal(13m, score.Guest.SetPoints);
        Assert.Equal(2m, score.Host.MatchPoints);
        Assert.Equal(6m, score.Guest.MatchPoints);
        Assert.Equal(0, score.Host.TablePoints);
        Assert.Equal(2, score.Guest.TablePoints);
        Assert.Equal([0m, 1m, 1m, 0m, 0m, 0m], score.Host.Positions.Select(p => p.MatchPoints));
    }

    [Fact]
    public void Score_SampleReport6Players_EqualTotalPinsRankedByClearingPins()
    {
        // 4th and 5th host position: both 501 pins, 155 vs. 152 clearing pins
        var score = Rules.Score(Sample6PlayersHost, Sample6PlayersGuest);

        Assert.Equal([6, 1, 2, 4, 5, 3], score.Host.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_TwoToTwoSetPoints_MoreTotalPinsWinMatchPoint()
    {
        // sample report, 2nd duel of the 6-player report: 2 : 2 SP, 563 : 537 pins
        var score = Rules.Score(Sample6PlayersHost, Sample6PlayersGuest);

        Assert.Equal(2m, score.Host.Positions[1].SetPoints);
        Assert.Equal(2m, score.Guest.Positions[1].SetPoints);
        Assert.Equal(1m, score.Host.Positions[1].MatchPoints);
        Assert.Equal(0m, score.Guest.Positions[1].MatchPoints);
    }

    [Fact]
    public void Score_TwoToTwoSetPointsAndEqualPins_HalfMatchPointEach()
    {
        var host = Team(4, 4, Lane(0, 40, 90));
        var guest = With(With(host, 0, 0, Lane(0, 41, 90)), 0, 1, Lane(0, 39, 90));

        var score = Rules.Score(host, guest);

        Assert.Equal(2m, score.Host.Positions[0].SetPoints);
        Assert.Equal(0.5m, score.Host.Positions[0].MatchPoints);
        Assert.Equal(0.5m, score.Guest.Positions[0].MatchPoints);
    }

    [Fact]
    public void Score_EqualTeamTotals_OneAdditionalMatchPointEach()
    {
        var team = Team(6, 4);

        var score = Rules.Score(team, team);

        Assert.Equal(1m, score.Host.AdditionalMatchPoints);
        Assert.Equal(1m, score.Guest.AdditionalMatchPoints);
    }

    [Fact]
    public void Score_EqualMatchPoints_DrawWithOneTablePointEach()
    {
        var team = Team(4, 4);

        var score = Rules.Score(team, team);

        Assert.Equal(3m, score.Host.MatchPoints);
        Assert.Equal(3m, score.Guest.MatchPoints);
        Assert.Equal(1, score.Host.TablePoints);
        Assert.Equal(1, score.Guest.TablePoints);
    }

    [Fact]
    public void Score_MoreMatchPoints_WinnerGetsTwoTablePoints()
    {
        var score = Rules.Score(Team(4, 4, Lane(0, 45, 90)), Team(4, 4, Lane(0, 40, 90)));

        Assert.Equal(6m, score.Host.MatchPoints);
        Assert.Equal(0m, score.Guest.MatchPoints);
        Assert.Equal(2, score.Host.TablePoints);
        Assert.Equal(0, score.Guest.TablePoints);
    }

    [Fact]
    public void Score_AllPositionsTied_SamePlacement()
    {
        var score = Rules.Score(Team(4, 4), Team(4, 4));

        Assert.Equal([1, 1, 1, 1], score.Host.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_TwoPositionsTied_FollowingPlacementSkipped()
    {
        var host = With(With(Team(4, 4), 0, 0, Lane(1, 50, 90)), 3, 0, Lane(1, 30, 90));

        var score = Rules.Score(host, Team(4, 4));

        Assert.Equal([1, 2, 2, 4], score.Host.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_EqualTotalAndClearingPins_FewerMissesRankHigher()
    {
        var host = With(Team(4, 4, Lane(2, 40, 90)), 2, 0, Lane(1, 40, 90));

        var score = Rules.Score(host, Team(4, 4));

        Assert.Equal([2, 2, 1, 2], score.Host.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_LaneMissing_NotComplete()
    {
        var score = Rules.Score(With(Sample4PlayersHost, 0, 3, null), Sample4PlayersGuest);

        Assert.False(score.IsComplete);
        Assert.False(score.Host.Positions[0].IsComplete);
        Assert.True(score.Guest.Positions[0].IsComplete);
    }

    [Fact]
    public void Score_LaneMissing_LaneAndDuelNotDecided()
    {
        var score = Rules.Score(With(Sample4PlayersHost, 0, 3, null), Sample4PlayersGuest);

        Assert.Equal([1m, 0m, 0m, null], score.Host.Positions[0].LaneSetPoints!);
        Assert.Equal([0m, 1m, 1m, null], score.Guest.Positions[0].LaneSetPoints!);
        Assert.Null(score.Host.Positions[0].MatchPoints);
        Assert.Null(score.Guest.Positions[0].MatchPoints);
    }

    [Fact]
    public void Score_LaneMissing_EnteredResultsSummedUp()
    {
        var score = Rules.Score(With(Sample4PlayersHost, 0, 3, null), Sample4PlayersGuest);

        Assert.Equal(1991 - 121, score.Host.Totals.TotalPins);
        Assert.Equal(367, score.Host.Positions[0].Totals.TotalPins);
        Assert.Equal(8.5m - 0m, score.Host.SetPoints);
        Assert.Equal(7.5m - 1m, score.Guest.SetPoints);
        Assert.Equal(2m, score.Host.DuelMatchPoints);
        Assert.Equal(1m, score.Guest.DuelMatchPoints);
    }

    [Fact]
    public void Score_LaneMissing_ResultOfTheMatchNotDecided()
    {
        var score = Rules.Score(With(Sample4PlayersHost, 0, 3, null), Sample4PlayersGuest);

        Assert.Null(score.Host.AdditionalMatchPoints);
        Assert.Null(score.Host.MatchPoints);
        Assert.Null(score.Host.TablePoints);
        Assert.Null(score.Guest.MatchPoints);
        Assert.Null(score.Guest.TablePoints);
    }

    [Fact]
    public void Score_LaneMissing_PlacementsOnlyOfTheCompleteTeam()
    {
        var score = Rules.Score(With(Sample4PlayersHost, 0, 3, null), Sample4PlayersGuest);

        Assert.All(score.Host.Positions, p => Assert.Null(p.Placement));
        Assert.Equal([2, 1, 3, 4], score.Guest.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_NoResultsEntered_NothingDecided()
    {
        var empty = WithPosition(WithPosition(WithPosition(WithPosition(Team(4, 4), 0, null), 1, null), 2, null), 3, null);

        var score = Rules.Score(empty, empty);

        Assert.False(score.IsComplete);
        Assert.Equal(PinTotals.Zero, score.Host.Totals);
        Assert.Equal(0m, score.Host.SetPoints);
        Assert.Equal(0m, score.Host.DuelMatchPoints);
        Assert.Null(score.Host.MatchPoints);
    }

    [Fact]
    public void Score_TeamPlayingShort_MissingPlayerLosesDuel()
    {
        var host = WithPosition(Sample4PlayersHost, 3, LaneResult.Zero);

        var score = Rules.Score(host, Sample4PlayersGuest);

        Assert.True(score.IsComplete);
        Assert.Equal(0m, score.Host.Positions[3].SetPoints);
        Assert.Equal(0m, score.Host.Positions[3].MatchPoints);
        Assert.Equal(1m, score.Guest.Positions[3].MatchPoints);
        Assert.Equal(4, score.Host.Positions[3].Placement);
    }

    [Fact]
    public void Score_PositionWithoutPlayer_CountsZeroWithoutPlacement()
    {
        var host = WithoutPlayer(Sample4PlayersHost, 1);

        var score = Rules.Score(host, Sample4PlayersGuest);

        Assert.True(score.IsComplete);
        Assert.Equal(PinTotals.Zero, score.Host.Positions[1].Totals);
        Assert.Equal(0m, score.Host.Positions[1].MatchPoints);
        Assert.Equal(1m, score.Guest.Positions[1].MatchPoints);
        Assert.Equal([3, null, 2, 1], score.Host.Positions.Select(p => p.Placement));
    }

    [Fact]
    public void Score_BothPositionsWithoutPlayer_DuelDrawn()
    {
        var score = Rules.Score(WithoutPlayer(Sample4PlayersHost, 3), WithoutPlayer(Sample4PlayersGuest, 3));

        Assert.Equal(2m, score.Host.Positions[3].SetPoints);
        Assert.Equal(0.5m, score.Host.Positions[3].MatchPoints);
        Assert.Equal(0.5m, score.Guest.Positions[3].MatchPoints);
    }

    [Fact]
    public void Score_BothPositionsWithoutPlayerAndResultMissing_DuelOpen()
    {
        var host = WithoutPlayer(With(Sample4PlayersHost, 0, 3, null), 3);

        var score = Rules.Score(host, WithoutPlayer(Sample4PlayersGuest, 3));

        Assert.False(score.IsComplete);
        Assert.All(score.Host.Positions[3].LaneSetPoints!, Assert.Null);
        Assert.Equal(0m, score.Host.Positions[3].SetPoints);
        Assert.Null(score.Host.Positions[3].MatchPoints);
        Assert.Null(score.Guest.Positions[3].MatchPoints);
    }

    [Fact]
    public void Score_TeamWithoutPlayers_NotEntered()
    {
        var noPlayers = new IReadOnlyList<LaneResult?>?[4];

        var score = Rules.Score(noPlayers, Sample4PlayersGuest);

        Assert.False(score.IsComplete);
        Assert.All(score.Host.Positions, p => Assert.False(p.IsComplete));
        Assert.All(score.Guest.Positions, p => Assert.Null(p.MatchPoints));
        Assert.Null(score.Guest.TablePoints);
    }

    [Fact]
    public void Score_TeamPlayingShort_DrawStillPossible()
    {
        // guest: 4 × 520 = 2080 pins; host: 2 × 800 + 480 + 0 = 2080 pins, duels 2 : 2 → 3 : 3 MP
        var host = WithPosition(WithPosition(Team(4, 4, Lane(0, 80, 120)), 2, Lane(0, 30, 90)), 3, LaneResult.Zero);

        var score = Rules.Score(host, Team(4, 4, Lane(0, 40, 90)));

        Assert.Equal(score.Guest.Totals.TotalPins, score.Host.Totals.TotalPins);
        Assert.Equal(2m, score.Host.DuelMatchPoints);
        Assert.Equal(3m, score.Host.MatchPoints);
        Assert.Equal(3m, score.Guest.MatchPoints);
        Assert.Equal(1, score.Host.TablePoints);
        Assert.Equal(1, score.Guest.TablePoints);
    }
}
