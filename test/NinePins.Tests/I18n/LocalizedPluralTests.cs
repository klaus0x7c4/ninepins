using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Desktop.I18n;

namespace NinePins.Tests.I18n;

public class LocalizedPluralTests
{
    [Theory]
    [InlineData("de-DE", 0, PluralCategory.Other)]
    [InlineData("de-DE", 1, PluralCategory.One)]
    [InlineData("de-DE", 2, PluralCategory.Other)]
    [InlineData("en-US", 1, PluralCategory.One)]
    [InlineData("en-US", 21, PluralCategory.Other)]
    [InlineData("", -1, PluralCategory.Other)]
    public void Select_Count_CldrCategory(string culture, long count, PluralCategory expected)
    {
        Assert.Equal(expected, LocalizedPlural.Select(CultureInfo.GetCultureInfo(culture), count));
    }

    [Theory]
    [InlineData(1, "Key.One")]
    [InlineData(3, "Key.Other")]
    public void Get_Count_KeyOfCategory(long count, string expected)
    {
        Assert.Equal(expected, new LocalizedPlural("Key", count).Get(new NoopLocalizer()));
    }

    [Theory]
    [InlineData("de-DE", 0, "0 Einträge")]
    [InlineData("de-DE", 1, "1 Eintrag")]
    [InlineData("en-US", 1, "1 entry")]
    [InlineData("en-US", 2, "2 entries")]
    public void Get_RealTexts_FormattedWithCount(string culture, long count, string expected)
    {
        var localizer = new Localizer(NullLogger<LocalizerBase>.Instance)
        {
            CurrentUICulture = CultureInfo.GetCultureInfo(culture),
        };

        Assert.Equal(expected, new LocalizedPlural("MasterDataView.ItemCount", count).Get(localizer));
    }
}
