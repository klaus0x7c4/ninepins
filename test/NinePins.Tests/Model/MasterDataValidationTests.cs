using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

/// <summary>
/// text and enum rules of the simple master data entities
/// </summary>
public class MasterDataValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AssociationConstructor_EmptyName_ThrowsNameRequired(string? name)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new Association(name!));

        Assert.Equal(ValidationError.NameRequired, exception.Error);
    }

    [Fact]
    public void AssociationConstructor_NameAndAbbreviationWithSpaces_Trimmed()
    {
        var association = new Association("  Testkegelverband ", " TKX ");

        Assert.Equal("Testkegelverband", association.Name);
        Assert.Equal("TKX", association.Abbreviation);
    }

    [Fact]
    public void AssociationAbbreviation_WhitespaceOnly_Null()
    {
        var association = TestData.Association();

        association.Abbreviation = "  ";

        Assert.Null(association.Abbreviation);
    }

    [Fact]
    public void AssociationAbbreviation_TooLong_ThrowsAbbreviationTooLongWithMaximum()
    {
        var association = TestData.Association();

        var exception = Assert.Throws<DomainValidationException>(
            () => association.Abbreviation = new string('X', Association.MaxAbbreviationLength + 1));

        Assert.Equal(ValidationError.AbbreviationTooLong, exception.Error);
        Assert.Equal([Association.MaxAbbreviationLength], exception.Arguments);
    }

    [Fact]
    public void ClubName_MaximumLength_Accepted()
    {
        var club = TestData.Club();
        var name = new string('K', Club.MaxNameLength);

        club.Name = name;

        Assert.Equal(name, club.Name);
    }

    [Fact]
    public void ClubName_TooLong_ThrowsNameTooLongAndKeepsName()
    {
        var club = TestData.Club("KSV Musterstadt");

        var exception = Assert.Throws<DomainValidationException>(() => club.Name = new string('K', Club.MaxNameLength + 1));

        Assert.Equal(ValidationError.NameTooLong, exception.Error);
        Assert.Equal("KSV Musterstadt", club.Name);
    }

    [Fact]
    public void ClubConstructor_NoAssociation_ThrowsArgumentNull()
    {
        Assert.Throws<ArgumentNullException>(() => new Club("KSV Musterstadt", null!));
    }

    [Fact]
    public void ClubLogo_SetImage_Stored()
    {
        var club = TestData.Club();
        var logo = new Image([1, 2, 3], ImageFormat.Png);

        club.Logo = logo;

        Assert.Same(logo, club.Logo);
    }

    [Theory]
    [InlineData("", "Mustermann", ValidationError.FirstNameRequired)]
    [InlineData("Max", " ", ValidationError.LastNameRequired)]
    public void PlayerConstructor_NameMissing_ThrowsRequiredError(string firstName, string lastName, ValidationError expected)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Player(firstName, lastName, new DateOnly(1990, 1, 1), Gender.Female, TestData.Club()));

        Assert.Equal(expected, exception.Error);
    }

    [Fact]
    public void PlayerFirstName_TooLong_ThrowsFirstNameTooLong()
    {
        var player = TestData.Player();

        var exception = Assert.Throws<DomainValidationException>(() => player.FirstName = new string('M', Player.MaxNameLength + 1));

        Assert.Equal(ValidationError.FirstNameTooLong, exception.Error);
    }

    [Fact]
    public void PlayerLastName_TooLong_ThrowsLastNameTooLong()
    {
        var player = TestData.Player();

        var exception = Assert.Throws<DomainValidationException>(() => player.LastName = new string('M', Player.MaxNameLength + 1));

        Assert.Equal(ValidationError.LastNameTooLong, exception.Error);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" 12345 ", "12345")]
    public void PlayerPassNumber_Optional_TrimmedOrNull(string? passNumber, string? expected)
    {
        var player = TestData.Player();

        player.PassNumber = passNumber;

        Assert.Equal(expected, player.PassNumber);
    }

    [Fact]
    public void PlayerPassNumber_TooLong_ThrowsPassNumberTooLong()
    {
        var player = TestData.Player();

        var exception = Assert.Throws<DomainValidationException>(() => player.PassNumber = new string('1', Player.MaxPassNumberLength + 1));

        Assert.Equal(ValidationError.PassNumberTooLong, exception.Error);
    }

    [Fact]
    public void PlayerGender_UndefinedValue_ThrowsArgumentOutOfRange()
    {
        var player = TestData.Player();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => player.Gender = 0);

        Assert.Equal(nameof(Player.Gender), exception.ParamName);
    }

    [Fact]
    public void PlayerConstructor_UnsetBirthDate_ThrowsBirthDateTooEarly()
    {
        var exception = Assert.Throws<DomainValidationException>(() => TestData.Player(birthDate: default(DateOnly)));

        Assert.Equal(ValidationError.BirthDateTooEarly, exception.Error);
        Assert.Equal([Player.MinBirthDate], exception.Arguments);
    }

    [Fact]
    public void PlayerBirthDate_MinBirthDate_Accepted()
    {
        var player = TestData.Player();

        player.BirthDate = Player.MinBirthDate;

        Assert.Equal(Player.MinBirthDate, player.BirthDate);
    }

    [Fact]
    public void PlayerBirthDate_BeforeMinBirthDate_KeepsPreviousBirthDate()
    {
        var player = TestData.Player(birthDate: new DateOnly(1990, 5, 17));

        Assert.Throws<DomainValidationException>(() => player.BirthDate = Player.MinBirthDate.AddDays(-1));

        Assert.Equal(new DateOnly(1990, 5, 17), player.BirthDate);
    }

    [Fact]
    public void DomainValidationExceptionConstructor_NullArguments_EmptyArguments()
    {
        var exception = new DomainValidationException(ValidationError.NameRequired, null);

        Assert.Empty(exception.Arguments);
        Assert.Contains(nameof(ValidationError.NameRequired), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PlayerClub_Transfer_ClubChanged()
    {
        var player = TestData.Player();
        var otherClub = TestData.Club("SV Beispielhausen");

        player.Club = otherClub;

        Assert.Same(otherClub, player.Club);
    }

    [Fact]
    public void ImageConstructor_EmptyContent_ThrowsImageEmpty()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new Image([], ImageFormat.Jpeg));

        Assert.Equal(ValidationError.ImageEmpty, exception.Error);
    }

    [Fact]
    public void ImageConstructor_ContentChangedAfterwards_ImageUnchanged()
    {
        byte[] content = [1, 2, 3];
        var image = new Image(content, ImageFormat.Png);

        content[0] = 9;

        Assert.Equal([1, 2, 3], image.Content.ToArray());
        Assert.Equal(ImageFormat.Png, image.Format);
    }

    [Fact]
    public void ImageConstructor_UndefinedFormat_ThrowsArgumentOutOfRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Image([1], (ImageFormat)99));
    }

    [Fact]
    public void TeamConstructor_EmptyName_ThrowsNameRequired()
    {
        var exception = Assert.Throws<DomainValidationException>(() => new Team(" ", TestData.Club()));

        Assert.Equal(ValidationError.NameRequired, exception.Error);
    }
}
