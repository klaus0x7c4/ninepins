using System.Globalization;
using NinePins.Desktop.I18n;

namespace NinePins.Tests.I18n;

public class LocalizerTests
{
    [Theory]
    [InlineData("de-DE", "de-DE")]
    [InlineData("de-AT", "de-DE")]
    [InlineData("de", "de-DE")]
    [InlineData("en-US", "en-US")]
    [InlineData("en-GB", "en-US")]
    [InlineData("fr-FR", "en-US")]
    public void GetSupportedCulture_Culture_MapToSupportedCulture(string requested, string expected)
    {
        var culture = Localizer.GetSupportedCulture(new CultureInfo(requested));

        Assert.Equal(expected, culture.Name);
    }

    [Fact]
    public void GetSupportedCulture_InvariantCulture_ReturnFallback()
    {
        Assert.Equal("en-US", Localizer.GetSupportedCulture(CultureInfo.InvariantCulture).Name);
    }

    [Fact]
    public void GetSupportedCulture_AnyCulture_ReturnInstanceOfSupportedCultures()
    {
        var localizer = new Localizer(Microsoft.Extensions.Logging.Abstractions.NullLogger<LocalizerBase>.Instance);

        var culture = Localizer.GetSupportedCulture(new CultureInfo("fr-FR"));

        Assert.Contains(localizer.SupportedCultures, c => ReferenceEquals(c, culture));
    }
}
