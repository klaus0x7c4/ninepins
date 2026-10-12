using System.Globalization;
using System.Resources;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;

namespace NinePins.Tests.Desktop;

public class StartupErrorViewModelTests
{
    private static readonly ResourceManager Texts = new(typeof(Localizer).Namespace + ".Texts", typeof(Localizer).Assembly);

    [Fact]
    public void CloseCommand_Execute_CallsClose()
    {
        var closed = false;
        var viewModel = new StartupErrorViewModel(StartupErrorViewModel.DatabaseFailedKey, "logs", () => closed = true);

        viewModel.CloseCommand.Execute(null);

        Assert.True(closed);
    }

    [Theory]
    [InlineData(StartupErrorViewModel.DatabaseFailedKey, "")]
    [InlineData(StartupErrorViewModel.DatabaseFailedKey, "de")]
    [InlineData(StartupErrorViewModel.UnknownSchemaVersionKey, "")]
    [InlineData(StartupErrorViewModel.UnknownSchemaVersionKey, "de")]
    public void MessageKey_AllMessages_HaveText(string key, string culture)
    {
        // only the resources of exactly this culture, without falling back to the neutral resources
        var resources = Texts.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false);

        Assert.False(string.IsNullOrWhiteSpace(resources?.GetString(key)), $"missing text '{key}' for culture '{culture}'");
    }
}
