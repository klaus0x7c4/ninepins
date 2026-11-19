using NinePins.Contracts.GameSystems;

namespace NinePins.Tests.GameSystems;

public class PinDifferenceTests
{
    private static readonly LaneResult Lane150 = new(100, 150, 1);
    private static readonly LaneResult Lane140 = new(95, 140, 2);

    [Fact]
    public void ForPosition_OnlyLanesOfBothSides_Compared()
    {
        // lane 2 only entered by the host: not compared
        var difference = PinDifference.ForPosition([Lane150, Lane150, null, null], [Lane140, null, null, null]);

        Assert.Equal(10, difference);
    }

    [Fact]
    public void ForPosition_NoCommonLane_Null()
    {
        Assert.Null(PinDifference.ForPosition([Lane150, null, null, null], [null, Lane140, null, null]));
    }

    [Fact]
    public void ForPosition_EmptyPosition_CountsWithZeroPins()
    {
        Assert.Equal(-140, PinDifference.ForPosition(null, [Lane140, null, null, null]));
    }

    [Fact]
    public void ForTeams_Positions_SumOfComparedLanes()
    {
        var difference = PinDifference.ForTeams(
            [[Lane150, null, null, null], [Lane140, Lane140, null, null]],
            [[Lane140, null, null, null], [Lane150, null, null, null]]);

        Assert.Equal(10 - 10, difference);
    }

    [Fact]
    public void ForTeams_TeamWithoutPlayer_Null()
    {
        Assert.Null(PinDifference.ForTeams([[Lane150, null, null, null], null], [null, null]));
    }

    [Fact]
    public void ForTeams_DifferentPositionCounts_Throws()
    {
        Assert.Throws<ArgumentException>(() => PinDifference.ForTeams([null], [null, null]));
    }
}
