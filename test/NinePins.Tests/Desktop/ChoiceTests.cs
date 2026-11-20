using NinePins.Contracts;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public sealed class ChoiceTests
{
    [Fact]
    public void ToString_NotSpecified_DoesNotThrow()
    {
        Assert.Equal(string.Empty, Choice<LaneClassification>.For(null).ToString());
    }
}
