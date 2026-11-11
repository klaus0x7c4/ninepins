using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class LicenseViewModelTests
{
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void Constructor_Component_TitleLicenseAndComponentAsSubtitle()
    {
        var page = new LicenseViewModel("Avalonia UI", "MIT", "MIT License …");

        Assert.Equal("LicenseView.Title", page.Title.Get(_localizer));
        Assert.Equal("Avalonia UI", page.Subtitle.Get(_localizer));
        Assert.Equal("MIT", page.License);
        Assert.Equal("MIT License …", page.Text);
    }

    [Theory]
    [InlineData("", "MIT", "text")]
    [InlineData("Avalonia UI", " ", "text")]
    [InlineData("Avalonia UI", "MIT", "")]
    public void Constructor_EmptyValue_Throws(string name, string license, string text)
    {
        Assert.Throws<ArgumentException>(() => new LicenseViewModel(name, license, text));
    }
}
