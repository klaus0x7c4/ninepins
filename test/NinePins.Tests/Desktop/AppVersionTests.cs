using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

public class AppVersionTests
{
    [Fact]
    public void Constructor_VersionWithCommit_ShortCommitInDisplayText()
    {
        var version = new AppVersion("0.4.0-dev+7f561d0c3a9b8e7d6c5b4a3f2e1d0c9b8a7f6e5d");

        Assert.Equal("0.4.0-dev", version.Version);
        Assert.Equal("7f561d0", version.Commit);
        Assert.Equal("NinePins 0.4.0-dev (7f561d0)", version.DisplayText);
    }

    [Fact]
    public void Constructor_VersionWithoutCommit_DisplayTextWithoutCommit()
    {
        var version = new AppVersion("1.2.3");

        Assert.Equal("1.2.3", version.Version);
        Assert.Null(version.Commit);
        Assert.Equal("NinePins 1.2.3", version.DisplayText);
    }

    [Fact]
    public void Constructor_ShortMetadata_KeptAsIs()
    {
        var version = new AppVersion("1.0.0-beta.1+abc");

        Assert.Equal("1.0.0-beta.1", version.Version);
        Assert.Equal("abc", version.Commit);
    }

    [Fact]
    public void Constructor_EmptyMetadata_NoCommit()
    {
        Assert.Null(new AppVersion("1.0.0+").Commit);
    }

    [Fact]
    public void FromAssembly_DesktopAssembly_VersionFromDirectoryBuildProps()
    {
        var version = AppVersion.FromAssembly(typeof(AppVersion).Assembly);

        // VersionPrefix and VersionSuffix of Directory.Build.props (Q79)
        Assert.StartsWith("0.", version.Version, StringComparison.Ordinal);
        Assert.EndsWith("-dev", version.Version, StringComparison.Ordinal);
    }

    [Fact]
    public void FromAssembly_DesktopAssembly_BuildDateFromProjectFile()
    {
        var version = AppVersion.FromAssembly(typeof(AppVersion).Assembly);

        // assembly metadata "BuildDate" (UTC); the test may run a day after the build
        Assert.NotNull(version.BuildDate);
        Assert.InRange(version.BuildDate.Value, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-1), DateOnly.FromDateTime(DateTime.UtcNow));
    }

    [Fact]
    public void FromAssembly_AssemblyWithoutBuildDate_NoBuildDate()
    {
        Assert.Null(AppVersion.FromAssembly(typeof(Assert).Assembly).BuildDate);
    }

    [Fact]
    public void Constructor_BuildDate_Kept()
    {
        Assert.Equal(new DateOnly(2026, 11, 5), new AppVersion("1.0.0", new DateOnly(2026, 11, 5)).BuildDate);
    }
}
