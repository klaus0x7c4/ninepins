using NinePins.Contracts;

namespace NinePins.Tests.Model;

public class RoundModeTests
{
    [Fact]
    public void AddPart_AddOnePart_PartIsNoClearer()
    {
        var mode = new RoundMode("test");
        var part = mode.AddPart();

        Assert.NotNull(part);
        Assert.Equal(part, mode.Parts.Last());
        Assert.False(part.AreClearers);
    }

    [Fact]
    public void AddPart_AddTwoParts_SecondPartIsClearer()
    {
        var mode = new RoundMode("test");
        mode.AddPart();
        var part = mode.AddPart();

        Assert.NotNull(part);
        Assert.Equal(part, mode.Parts.Last());
        Assert.True(part.AreClearers);
    }

    [Fact]
    public void AddPart_AddMultipleParts_AlternatingClearer()
    {
        var mode = new RoundMode("test");

        for (byte i = 1; i <= 12; i++)
        {
            var part = mode.AddPart(i);
            Assert.NotNull(part);
            Assert.Equal(part, mode.Parts.Last());
            Assert.Equal((i % 2 == 0), part.AreClearers);
            Assert.Equal(i, part.NumberOfThrows);
        }
    }
}
