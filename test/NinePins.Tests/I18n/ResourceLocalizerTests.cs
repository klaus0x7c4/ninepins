using System.Globalization;
using System.Resources;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NinePins.Desktop.I18n;

namespace NinePins.Tests.I18n;

public class ResourceLocalizerTests
{
    private static readonly CultureInfo German = new CultureInfo("de-DE");

    private enum TestEnum { First }

    private readonly Mock<ResourceManager> _resman;
    private readonly ResourceLocalizer _localizer;

    public ResourceLocalizerTests()
    {
        _resman = new Mock<ResourceManager>();
        _localizer = new ResourceLocalizer(NullLogger<LocalizerBase>.Instance, German, _resman.Object);
    }

    [Fact]
    public void Get_LocalizedKeyIsForwarding_Forward()
    {
        _resman.Setup(r => r.GetString("key", German)).Returns("%other key%");
        _resman.Setup(r => r.GetString("other key", German)).Returns("localized key");

        string? returned = _localizer["key"];

        Assert.Equal("localized key", returned);
    }

    [Fact]
    public void Get_NoKeySpecified_ReturnNull()
    {
        Assert.Null(_localizer[null]);
    }

    [Fact]
    public void Get_KeyMissing_ReturnKey()
    {
        Assert.Equal("missing", _localizer["missing"]);
    }

    [Fact]
    public void Get_ForwardingTargetMissing_ReturnKey()
    {
        _resman.Setup(r => r.GetString("key", German)).Returns("%missing%");

        Assert.Equal("key", _localizer["key"]);
    }

    [Fact]
    public void Get_ForwardingToItself_ReturnKey()
    {
        _resman.Setup(r => r.GetString("key", German)).Returns("%key%");

        Assert.Equal("key", _localizer["key"]);
    }

    [Fact]
    public void Get_ForwardingCycle_ReturnKey()
    {
        _resman.Setup(r => r.GetString("a", German)).Returns("%b%");
        _resman.Setup(r => r.GetString("b", German)).Returns("%a%");

        Assert.Equal("a", _localizer["a"]);
    }

    [Fact]
    public void Get_KeyMissingInFirstResourceManager_ReturnFromSecond()
    {
        var second = new Mock<ResourceManager>();
        second.Setup(r => r.GetString("key", German)).Returns("second");
        var localizer = new ResourceLocalizer(NullLogger<LocalizerBase>.Instance, German, _resman.Object, second.Object);

        Assert.Equal("second", localizer["key"]);
    }

    [Fact]
    public void Get_ForwardingTargetMissingInFirstResourceManager_ReturnFromSecond()
    {
        _resman.Setup(r => r.GetString("key", German)).Returns("%missing%");
        var second = new Mock<ResourceManager>();
        second.Setup(r => r.GetString("key", German)).Returns("second");
        var localizer = new ResourceLocalizer(NullLogger<LocalizerBase>.Instance, German, _resman.Object, second.Object);

        Assert.Equal("second", localizer["key"]);
    }

    [Fact]
    public void Get_EnumValue_UseEnumNameAsPrefix()
    {
        _resman.Setup(r => r.GetString("TestEnum.First", German)).Returns("Erster");

        Assert.Equal("Erster", _localizer.Get(TestEnum.First));
    }

    [Theory]
    [InlineData("de-DE", "Wert 1.234,5")]
    [InlineData("en-US", "Wert 1,234.5")]
    public void Get_LocalizedWithArgument_FormatWithCurrentCultureNotUICulture(string currentCulture, string expected)
    {
        _resman.Setup(r => r.GetString("key", German)).Returns("Wert {0:N1}");
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(currentCulture);

            Assert.Equal(expected, _localizer.Get(new Localized("key", 1234.5)));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Get_LocalizedWithLocalizableArgument_LocalizeArgument()
    {
        _resman.Setup(r => r.GetString("key", German)).Returns("Status: {0}");
        _resman.Setup(r => r.GetString("TestEnum.First", German)).Returns("Erster");

        Assert.Equal("Status: Erster", _localizer.Get(new Localized("key", new Localized("TestEnum.First"))));
    }

    [Fact]
    public void Get_LocalizedLines_JoinLinesWithLinePrefix()
    {
        _resman.Setup(r => r.GetString("a", German)).Returns("A {0}");
        var lines = new LocalizedLines("- ");
        lines.Add("a", 1);
        lines.Add(new NotLocalized("B"));

        Assert.Equal($"- A 1{Environment.NewLine}- B", _localizer.Get(lines));
    }

    [Fact]
    public void Get_NotSupportedObject_ReturnNull()
    {
        Assert.Null(_localizer.Get(42));
    }

    [Theory]
    [InlineData("%")]
    [InlineData("%%")]
    public void Get_ValueIsOnlyPercentSigns_ReturnValue(string value)
    {
        _resman.Setup(r => r.GetString("key", German)).Returns(value);

        Assert.Equal(value, _localizer["key"]);
    }

    [Fact]
    public void Get_KeyMissingTwice_LogWarningOnce()
    {
        var logger = new Mock<ILogger<LocalizerBase>>();
        var localizer = new ResourceLocalizer(logger.Object, German, _resman.Object);

        _ = localizer["missing"];
        _ = localizer["missing"];

        logger.Verify(l => l.Log(
            LogLevel.Warning,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public void Format_InvalidFormatString_ReturnFormatUnchanged()
    {
        Assert.Equal("{1} {", _localizer.Format("{1} {", "only one"));
    }

    [Fact]
    public void CurrentUICulture_SetOtherCulture_RaiseCultureAndIndexerChanged()
    {
        var changed = new List<string?>();
        _localizer.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _localizer.CurrentUICulture = new CultureInfo("en-US");

        Assert.Equal([nameof(ILocalizer.CurrentUICulture), "Item"], changed);
    }

    [Fact]
    public void CurrentUICulture_SetEqualCulture_RaiseNothing()
    {
        var changed = new List<string?>();
        _localizer.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _localizer.CurrentUICulture = new CultureInfo("de-DE");

        Assert.Empty(changed);
    }

    [Fact]
    public void CurrentUICulture_SetNull_KeepCulture()
    {
        _localizer.CurrentUICulture = null!;

        Assert.Equal(German, _localizer.CurrentUICulture);
    }
}
