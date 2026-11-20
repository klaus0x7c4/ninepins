using Microsoft.Extensions.DependencyInjection;
using NinePins.Desktop;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;

namespace NinePins.Tests.Desktop;

public class ServiceCollectionExtensionsTests
{
    private static readonly AppPaths TestPaths = new(Path.Combine(Path.GetTempPath(), "NinePins.Tests", "AppData"));

    [Fact]
    public void AddNinePinsDesktop_BuildWithValidation_Succeeds()
    {
        using var provider = BuildProvider();

        Assert.NotNull(provider.GetRequiredService<MainViewModel>());
    }

    [Fact]
    public void AddNinePinsDesktop_Localizer_SameInstanceAsILocalizer()
    {
        using var provider = BuildProvider();

        Assert.Same(provider.GetRequiredService<Localizer>(), provider.GetRequiredService<ILocalizer>());
    }

    [Fact]
    public void AddNinePinsDesktop_Database_UsesDatabaseFileOfAppPaths()
    {
        using var provider = BuildProvider();

        Assert.Equal(TestPaths.DatabaseFile, provider.GetRequiredService<Database>().DataSource);
    }

    [Fact]
    public void AddNinePinsDesktop_LiveScore_OneNotifierAndNewViewModelPerWindow()
    {
        using var provider = BuildProvider();

        Assert.Same(provider.GetRequiredService<MatchReportNotifier>(), provider.GetRequiredService<MatchReportNotifier>());
        Assert.Same(provider.GetRequiredService<ILiveScoreWindows>(), provider.GetRequiredService<ILiveScoreWindows>());
        var create = provider.GetRequiredService<Func<LiveScoreViewModel>>();
        Assert.NotSame(create(), create());
    }

    private static ServiceProvider BuildProvider()
    {
        return new ServiceCollection()
            .AddNinePinsDesktop(TestPaths)
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }
}
