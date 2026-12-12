using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class AboutViewModelTests
{
    private readonly NavigationService _navigation = new();
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public void Version_Build_VersionWithoutCommit()
    {
        Assert.Equal("0.4.0-dev", TestPages.CreateAbout(_navigation).Version);
    }

    [Fact]
    public void Build_CommitAndBuildDate_BothShown()
    {
        var page = TestPages.CreateAbout(_navigation);

        Assert.Equal("AboutView.Build", page.Build?.Get(_localizer));
    }

    [Fact]
    public void Build_OnlyCommit_CommitShown()
    {
        var page = TestPages.CreateAbout(_navigation, version: new AppVersion("0.4.0-dev+7f561d0c"));

        Assert.Equal("AboutView.BuildCommit", page.Build?.Get(_localizer));
    }

    [Fact]
    public void Build_OnlyBuildDate_DateShown()
    {
        var page = TestPages.CreateAbout(_navigation, version: new AppVersion("0.4.0-dev", new DateOnly(2026, 11, 5)));

        Assert.Equal("AboutView.BuiltOn", page.Build?.Get(_localizer));
    }

    [Fact]
    public void Build_NeitherCommitNorBuildDate_Null()
    {
        var page = TestPages.CreateAbout(_navigation, version: new AppVersion("0.4.0-dev"));

        Assert.Null(page.Build);
    }

    [Fact]
    public void AuthorAndCopyright_FromAssembly_NotEmpty()
    {
        Assert.False(string.IsNullOrWhiteSpace(AboutViewModel.Author));
        Assert.StartsWith("Copyright", AboutViewModel.Copyright, StringComparison.Ordinal);
        Assert.Equal("https://github.com/klaus0x7c4/ninepins", AboutViewModel.ProjectUrl);
    }

    [Fact]
    public void SchemaVersion_Always_LatestMigration()
    {
        Assert.Equal(NinePins.NHib.Database.LatestSchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture), AboutViewModel.SchemaVersion);
    }

    [Fact]
    public void Folders_AppPaths_DataAndLogDirectory()
    {
        var page = TestPages.CreateAbout(_navigation);

        Assert.Equal(TestPages.Paths.Source, page.DataDirectorySource);
        Assert.Equal(TestPages.Paths.DataDirectory, page.DataDirectory);
        Assert.Equal(TestPages.Paths.LogDirectory, page.LogDirectory);
    }

    [Fact]
    public void Components_Always_AllEmbeddedComponents()
    {
        var page = TestPages.CreateAbout(_navigation);

        Assert.Equal(EmbeddedLicenses.Components, page.Components.Select(item => item.Component));
    }

    [Fact]
    public async Task CopySupportInfoCommand_Execute_CopiesSupportInfoAndConfirms()
    {
        var clipboard = new FakeClipboard();
        var page = TestPages.CreateAbout(_navigation, clipboard);
        Assert.Equal("AboutView.Copy", page.CopySupportInfoButtonText.Get(_localizer));

        await page.CopySupportInfoCommand.ExecuteAsync(null);

        Assert.Equal(new SupportInfo(TestPages.Version, TestPages.Paths).GetText(), clipboard.Text);
        Assert.True(page.SupportInfoCopied);
        Assert.Equal("AboutView.Copied", page.CopySupportInfoButtonText.Get(_localizer));
    }

    [Fact]
    public async Task OpenDataDirectoryCommand_Execute_OpensDataDirectory()
    {
        var launcher = new FakeLauncher();
        var page = TestPages.CreateAbout(_navigation, launcher: launcher);

        await page.OpenDataDirectoryCommand.ExecuteAsync(null);

        Assert.Equal([TestPages.Paths.DataDirectory], launcher.OpenedFolders);
    }

    [Fact]
    public async Task OpenLogDirectoryCommand_LauncherFails_NoException()
    {
        var launcher = new FakeLauncher { Succeeds = false };
        var page = TestPages.CreateAbout(_navigation, launcher: launcher);

        await page.OpenLogDirectoryCommand.ExecuteAsync(null);

        Assert.Equal([TestPages.Paths.LogDirectory], launcher.OpenedFolders);
    }

    [Fact]
    public async Task ShowLicenseCommand_Component_OpensItsLicenseTextWithWayBack()
    {
        var page = TestPages.CreateAbout(_navigation);
        _navigation.Start(page);
        var item = page.Components.First(component => component.Name == "NHibernate");

        await page.ShowLicenseCommand.ExecuteAsync(item);

        var license = Assert.IsType<LicenseViewModel>(_navigation.CurrentPage);
        Assert.Equal("NHibernate", license.Subtitle.Get(_localizer));
        Assert.Equal("LGPL-2.1-only", license.License);
        Assert.Contains("GNU LESSER GENERAL PUBLIC LICENSE", license.Text, StringComparison.Ordinal);
        await _navigation.GoBackAsync();
        Assert.Same(page, _navigation.CurrentPage);
    }

    [Fact]
    public async Task ShowAppLicenseCommand_Execute_OpensMitLicenseOfNinePins()
    {
        var page = TestPages.CreateAbout(_navigation);
        _navigation.Start(page);

        await page.ShowAppLicenseCommand.ExecuteAsync(null);

        var license = Assert.IsType<LicenseViewModel>(_navigation.CurrentPage);
        Assert.Equal("NinePins", license.Subtitle.Get(_localizer));
        Assert.Equal("MIT", license.License);
        Assert.Equal(EmbeddedLicenses.AppLicenseText, license.Text);
    }

    [Fact]
    public void Title_AboutPage_NoLanguageSelection()
    {
        var page = TestPages.CreateAbout(_navigation);

        Assert.Equal("AboutView.Title", page.Title.Get(_localizer));
        Assert.False(page.ShowsLanguageSelection);
    }
}
