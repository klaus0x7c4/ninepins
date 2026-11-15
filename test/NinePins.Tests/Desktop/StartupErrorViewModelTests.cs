using System.Globalization;
using System.Resources;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class StartupErrorViewModelTests
{
    private static readonly ResourceManager Texts = new(typeof(Localizer).Namespace + ".Texts", typeof(Localizer).Assembly);

    [Fact]
    public void CloseCommand_Execute_CallsClose()
    {
        var closed = false;
        var viewModel = new StartupErrorViewModel(StartupErrorViewModel.DatabaseFailedKey, TestPages.Paths, () => closed = true);

        viewModel.CloseCommand.Execute(null);

        Assert.True(closed);
    }

    [Fact]
    public void Message_DataDirectoryFailed_NamesDataDirectoryAndHasNoLogFiles()
    {
        var localizer = new Localizer(NullLogger<LocalizerBase>.Instance);
        var viewModel = new StartupErrorViewModel(StartupErrorViewModel.DataDirectoryFailedKey, TestPages.Paths, () => { });

        Assert.Contains(TestPages.Paths.DataDirectory, viewModel.Message.Get(localizer), StringComparison.Ordinal);
        Assert.False(viewModel.HasLogFiles);
        Assert.Null(viewModel.PortableHint);
    }

    [Theory]
    [InlineData(DataDirectorySource.PortableFile)]
    [InlineData(DataDirectorySource.EnvironmentVariable)]
    public void PortableHint_DataDirectoryFailedInPortableMode_TellsTheReason(DataDirectorySource source)
    {
        var paths = new AppPaths(TestPages.Paths.DataDirectory, source);
        var viewModel = new StartupErrorViewModel(StartupErrorViewModel.DataDirectoryFailedKey, paths, () => { });

        Assert.Equal($"StartupErrorWindow.PortableHint.{source}", viewModel.PortableHint?.Get(new NoopLocalizer()));
    }

    [Fact]
    public void PortableHint_DatabaseFailedInPortableMode_NoHintButLogFiles()
    {
        var paths = new AppPaths(TestPages.Paths.DataDirectory, DataDirectorySource.PortableFile);
        var viewModel = new StartupErrorViewModel(StartupErrorViewModel.DatabaseFailedKey, paths, () => { });

        Assert.Null(viewModel.PortableHint);
        Assert.True(viewModel.HasLogFiles);
        Assert.Equal(paths.LogDirectory, viewModel.LogDirectory);
    }

    [Theory]
    [InlineData(StartupErrorViewModel.DatabaseFailedKey, "")]
    [InlineData(StartupErrorViewModel.DatabaseFailedKey, "de")]
    [InlineData(StartupErrorViewModel.UnknownSchemaVersionKey, "")]
    [InlineData(StartupErrorViewModel.UnknownSchemaVersionKey, "de")]
    [InlineData(StartupErrorViewModel.DataDirectoryFailedKey, "")]
    [InlineData(StartupErrorViewModel.DataDirectoryFailedKey, "de")]
    [InlineData("StartupErrorWindow.PortableHint.PortableFile", "")]
    [InlineData("StartupErrorWindow.PortableHint.PortableFile", "de")]
    [InlineData("StartupErrorWindow.PortableHint.EnvironmentVariable", "")]
    [InlineData("StartupErrorWindow.PortableHint.EnvironmentVariable", "de")]
    public void MessageKey_AllMessages_HaveText(string key, string culture)
    {
        // only the resources of exactly this culture, without falling back to the neutral resources
        var resources = Texts.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false);

        Assert.False(string.IsNullOrWhiteSpace(resources?.GetString(key)), $"missing text '{key}' for culture '{culture}'");
    }
}
