using NinePins.Desktop.I18n;

namespace NinePins.Tests.I18n;

public class NoopLocalizerTests
{
    private enum TestEnum { First }

    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void Get_StringKey_ReturnKey()
    {
        Assert.Equal("key", _localizer.Get("key"));
    }

    [Fact]
    public void Get_EnumValue_ReturnEnumKey()
    {
        Assert.Equal("TestEnum.First", _localizer.Get(TestEnum.First));
    }

    [Fact]
    public void Get_Localizable_ReturnFormattedKey()
    {
        Assert.Equal("key", _localizer.Get(new Localized("key", 1)));
    }

    [Fact]
    public void Get_PrefixWithoutKey_ReturnNull()
    {
        Assert.Null(_localizer.Get("Prefix", null));
    }

    [Fact]
    public void Get_EmptyKey_ReturnNull()
    {
        Assert.Null(_localizer[""]);
    }
}
