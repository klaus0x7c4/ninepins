using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class ThirdPartyComponentItemTests
{
    [Theory]
    [InlineData("https://avaloniaui.net", "avaloniaui.net")]
    [InlineData("https://www.brailleinstitute.org/freefont/", "brailleinstitute.org/freefont")]
    [InlineData("https://github.com/jpt/barlow", "github.com/jpt/barlow")]
    public void UrlText_ProjectPage_WithoutSchemeWwwAndTrailingSlash(string url, string expected)
    {
        var item = new ThirdPartyComponentItem(new ThirdPartyComponent("X", ThirdPartyComponentKind.Library, "1.0", "MIT", new Uri(url), "X.txt", []));

        Assert.Equal(expected, item.UrlText);
    }

    [Theory]
    [InlineData(ThirdPartyComponentKind.Library)]
    [InlineData(ThirdPartyComponentKind.Font)]
    [InlineData(ThirdPartyComponentKind.Runtime)]
    public void Kind_Component_LocalizedEnumKey(ThirdPartyComponentKind kind)
    {
        var item = new ThirdPartyComponentItem(new ThirdPartyComponent("X", kind, "1.0", "MIT", new Uri("https://example.org"), "X.txt", []));

        Assert.Equal($"ThirdPartyComponentKind.{kind}", item.Kind.Get(new NoopLocalizer()));
    }
}
