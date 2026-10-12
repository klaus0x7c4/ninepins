using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

public class AgeGroupTests
{
    [Fact]
    public void Constructor_NegativeAge_ThrowsAgeNegative()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new AgeGroup("Jugend U10", Gender.Male, -1, 9));

        Assert.Equal(ValidationError.AgeNegative, exception.Error);
    }

    [Fact]
    public void Constructor_MaximumBelowMinimum_ThrowsAgeRangeInvalid()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new AgeGroup("Senioren A", Gender.Male, 59, 50));

        Assert.Equal(ValidationError.AgeRangeInvalid, exception.Error);
    }

    [Fact]
    public void Constructor_SingleAge_Accepted()
    {
        var group = new AgeGroup("Jahrgang", Gender.Female, 12, 12);

        Assert.True(group.Includes(Gender.Female, 12));
        Assert.False(group.Includes(Gender.Female, 13));
    }

    [Fact]
    public void Constructor_UndefinedGender_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AgeGroup("Jugend U10", (Gender)7, null, 9));
    }

    [Theory]
    [InlineData(49, false)]
    [InlineData(50, true)]
    [InlineData(59, true)]
    [InlineData(60, false)]
    public void Includes_AgeAtBoundaries_IncludesMinimumAndMaximum(int age, bool expected)
    {
        var group = new AgeGroup("Senioren A", Gender.Male, 50, 59);

        Assert.Equal(expected, group.Includes(Gender.Male, age));
    }

    [Fact]
    public void Includes_OtherGender_False()
    {
        var group = new AgeGroup("Senioren A", Gender.Male, 50, 59);

        Assert.False(group.Includes(Gender.Female, 55));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(200, true)]
    public void Includes_NoLimits_AnyAge(int age, bool expected)
    {
        var group = new AgeGroup("allgemein", Gender.Female, null, null);

        Assert.Equal(expected, group.Includes(Gender.Female, age));
    }

    [Fact]
    public void SetValidity_UntilBeforeFrom_ThrowsValidityRangeInvalid()
    {
        var group = new AgeGroup("Jugend U18", Gender.Male, 15, 18);

        var exception = Assert.Throws<DomainValidationException>(
            () => group.SetValidity(new DateOnly(2020, 7, 1), new DateOnly(2020, 6, 30)));

        Assert.Equal(ValidationError.ValidityRangeInvalid, exception.Error);
    }

    [Theory]
    [InlineData("2018-06-30", false)]
    [InlineData("2018-07-01", true)]
    [InlineData("2020-06-30", true)]
    [InlineData("2020-07-01", false)]
    public void IsValidOn_Date_TrueWithinValidityIncludingBoundaries(string date, bool expected)
    {
        var group = new AgeGroup("Jugend U18", Gender.Male, 15, 18);
        group.SetValidity(new DateOnly(2018, 7, 1), new DateOnly(2020, 6, 30));

        Assert.Equal(expected, group.IsValidOn(DateOnly.Parse(date, System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void IsValidOn_NoValidity_AlwaysValid()
    {
        var group = new AgeGroup("Jugend U19", Gender.Male, 15, 19);

        Assert.True(group.IsValidOn(DateOnly.MinValue));
        Assert.True(group.IsValidOn(DateOnly.MaxValue));
    }

    [Theory]
    [InlineData(15, 19, Gender.Male, true)]
    [InlineData(19, 23, Gender.Male, true)]
    [InlineData(20, 23, Gender.Male, false)]
    [InlineData(15, 19, Gender.Female, false)]
    public void OverlapsWith_OtherAgeGroup_TrueIfSameGenderAndAgesOverlap(int minimumAge, int maximumAge, Gender gender, bool expected)
    {
        var group = new AgeGroup("Jugend U19", Gender.Male, 15, 19);
        var other = new AgeGroup("Test", gender, minimumAge, maximumAge);

        Assert.Equal(expected, group.OverlapsWith(other));
        Assert.Equal(expected, other.OverlapsWith(group));
    }

    [Fact]
    public void OverlapsWith_SuccessorWithAdjacentValidity_False()
    {
        var old = new AgeGroup("Jugend U18", Gender.Male, 15, 18);
        old.SetValidity(null, new DateOnly(2020, 6, 30));
        var successor = new AgeGroup("Jugend U19", Gender.Male, 15, 19);
        successor.SetValidity(new DateOnly(2020, 7, 1), null);

        Assert.False(old.OverlapsWith(successor));
    }

    [Fact]
    public void OverlapsWith_Itself_False()
    {
        var group = new AgeGroup("Jugend U19", Gender.Male, 15, 19);

        Assert.False(group.OverlapsWith(group));
    }

    [Fact]
    public void CheckNoOverlap_OverlappingAgeGroup_ThrowsAgeGroupOverlapsWithName()
    {
        var u19 = new AgeGroup("Jugend U19", Gender.Male, 15, 19);
        var u18 = new AgeGroup("Jugend U18", Gender.Male, 15, 18);

        var exception = Assert.Throws<DomainValidationException>(() => u18.CheckNoOverlap([u19, u18]));

        Assert.Equal(ValidationError.AgeGroupOverlaps, exception.Error);
        Assert.Equal(["Jugend U19"], exception.Arguments);
    }

    [Fact]
    public void CheckNoOverlap_ItselfAndAdjacentAgeGroups_NoException()
    {
        var u14 = new AgeGroup("Jugend U14", Gender.Male, 10, 14);
        var u19 = new AgeGroup("Jugend U19", Gender.Male, 15, 19);
        var u19Female = new AgeGroup("Jugend U19", Gender.Female, 15, 19);

        u19.CheckNoOverlap([u14, u19, u19Female]);
    }

    [Fact]
    public void GenderSetter_UndefinedValue_ParamNameIsProperty()
    {
        var group = new AgeGroup("Jugend U19", Gender.Male, 15, 19);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => group.Gender = (Gender)7);

        Assert.Equal(nameof(AgeGroup.Gender), exception.ParamName);
    }
}
