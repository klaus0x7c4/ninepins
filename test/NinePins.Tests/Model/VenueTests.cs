using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

public class VenueTests
{
    [Fact]
    public void Constructor_EmptyTown_ThrowsTownRequired()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new Venue("Kegelsporthalle", ""));

        Assert.Equal(ValidationError.TownRequired, exception.Error);
    }

    [Fact]
    public void Town_TooLong_ThrowsTownTooLong()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");

        var exception = Assert.Throws<DomainValidationException>(() => venue.Town = new string('T', Venue.MaxTownLength + 1));

        Assert.Equal(ValidationError.TownTooLong, exception.Error);
    }

    [Fact]
    public void PinMaterial_TooLong_ThrowsPinMaterialTooLong()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");

        var exception = Assert.Throws<DomainValidationException>(
            () => venue.PinMaterial = new string('P', Venue.MaxPinMaterialLength + 1));

        Assert.Equal(ValidationError.PinMaterialTooLong, exception.Error);
    }

    [Fact]
    public void Constructor_OptionalData_NotSet()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");

        Assert.Null(venue.LaneCertificationValidUntil);
        Assert.Null(venue.LaneClassification);
        Assert.Null(venue.LaneSurface);
        Assert.Null(venue.PinMaterial);
    }

    [Fact]
    public void LaneSurface_UndefinedValue_ThrowsArgumentOutOfRange()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");

        Assert.Throws<ArgumentOutOfRangeException>(() => venue.LaneSurface = (LaneSurface)0);
    }

    [Fact]
    public void LaneClassification_Null_Accepted()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt") { LaneClassification = LaneClassification.B };

        venue.LaneClassification = null;

        Assert.Null(venue.LaneClassification);
    }

    [Theory]
    [InlineData(2027, 3, 30, false)]
    [InlineData(2027, 3, 31, false)]
    [InlineData(2027, 4, 1, true)]
    public void IsLaneCertificationExpired_Date_ExpiredAfterValidUntil(int year, int month, int day, bool expected)
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt")
        {
            LaneCertificationValidUntil = new DateOnly(2027, 3, 31),
        };

        Assert.Equal(expected, venue.IsLaneCertificationExpired(new DateOnly(year, month, day)));
    }

    [Fact]
    public void IsLaneCertificationExpired_ValidUntilUnknown_False()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");

        Assert.False(venue.IsLaneCertificationExpired(DateOnly.MaxValue));
    }
}
