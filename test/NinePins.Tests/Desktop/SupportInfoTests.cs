using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Tests.Desktop;

public class SupportInfoTests
{
    [Fact]
    public void GetText_VersionWithBuildDate_VersionBuildDateAndSchema()
    {
        var text = new SupportInfo(new AppVersion("0.4.0-dev+7f561d0c", new DateOnly(2026, 11, 5))).GetText();

        Assert.Contains("Version: NinePins 0.4.0-dev (7f561d0), built 2026-11-05", text, StringComparison.Ordinal);
        Assert.Contains($"Database schema: {Database.LatestSchemaVersion}", text, StringComparison.Ordinal);
        Assert.Contains($"Runtime: {SupportInfo.Runtime}", text, StringComparison.Ordinal);
    }

    [Fact]
    public void GetText_NoBuildDate_VersionOnly()
    {
        var text = new SupportInfo(new AppVersion("1.0.0")).GetText();

        Assert.StartsWith("Version: NinePins 1.0.0" + Environment.NewLine, text, StringComparison.Ordinal);
    }
}
