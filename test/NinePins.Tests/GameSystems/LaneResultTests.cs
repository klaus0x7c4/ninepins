using NinePins.Contracts.GameSystems;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.GameSystems;

public class LaneResultTests
{
    [Fact]
    public void ClearingPins_FullAndTotal_TotalMinusFull()
    {
        var lane = new LaneResult(fullPins: 83, totalPins: 118, misses: 4);

        Assert.Equal(35, lane.ClearingPins);
    }

    [Fact]
    public void Constructor_TotalEqualsFull_ZeroClearingPins()
    {
        var lane = new LaneResult(fullPins: 80, totalPins: 80, misses: 0);

        Assert.Equal(0, lane.ClearingPins);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 0, -1)]
    public void Constructor_NegativeValue_ThrowsLaneResultNegative(int full, int total, int misses)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new LaneResult(full, total, misses));

        Assert.Equal(ValidationError.LaneResultNegative, exception.Error);
    }

    [Fact]
    public void Constructor_TotalLowerThanFull_ThrowsTotalPinsLessThanFullPins()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new LaneResult(fullPins: 90, totalPins: 89, misses: 0));

        Assert.Equal(ValidationError.TotalPinsLessThanFullPins, exception.Error);
    }

    [Fact]
    public void Equals_SameValues_True()
    {
        Assert.Equal(new LaneResult(90, 130, 1), new LaneResult(90, 130, 1));
    }
}
