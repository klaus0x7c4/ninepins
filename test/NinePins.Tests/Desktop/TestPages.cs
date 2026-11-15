using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;

namespace NinePins.Tests.Desktop;

/// <summary>
/// creates pages without the DI container, with fakes for the platform services
/// </summary>
internal static class TestPages
{
    public static readonly AppVersion Version = new("0.4.0-dev+7f561d0c", new DateOnly(2026, 11, 5));

    public static readonly AppPaths Paths = new(Path.Combine(Path.GetTempPath(), "NinePins.Tests", "AppData"));

    public static SettingsViewModel CreateSettings(NavigationService navigation, Database database, IDialogService? dialogs = null)
    {
        return new SettingsViewModel(
            new Localizer(NullLogger<LocalizerBase>.Instance),
            Version,
            database,
            dialogs ?? new FakeDialogs(),
            navigation,
            () => CreateAbout(navigation),
            NullLogger<SettingsViewModel>.Instance);
    }

    public static MasterDataViewModel CreateMasterData(Database database, IDialogService? dialogs = null)
    {
        var shownDialogs = dialogs ?? new FakeDialogs();
        return new MasterDataViewModel(
            () => new PlayersViewModel(database, shownDialogs, new ImageImporter(), TimeProvider.System),
            () => new TeamsViewModel(database, shownDialogs, new NoopLocalizer(), TimeProvider.System),
            () => new ClubsViewModel(database, shownDialogs, new ImageImporter(), TimeProvider.System),
            () => new LeaguesViewModel(database, shownDialogs, new NoopLocalizer(), TimeProvider.System),
            () => new SeasonsViewModel(database, shownDialogs, TimeProvider.System),
            () => new AssociationsViewModel(database, shownDialogs),
            () => new AgeGroupsViewModel(database, shownDialogs, new NoopLocalizer()));
    }

    public static SetupViewModel CreateSetup(NavigationService navigation, Database database, IDialogService? dialogs = null, TimeProvider? time = null)
    {
        return new SetupViewModel(
            database,
            dialogs ?? new FakeDialogs(),
            navigation,
            () => new StartViewModel(database, navigation, () => CreateMasterData(database, dialogs), () => CreateSettings(navigation, database)),
            time ?? TimeProvider.System,
            NullLogger<SetupViewModel>.Instance);
    }

    public static AboutViewModel CreateAbout(
        NavigationService navigation,
        IClipboardService? clipboard = null,
        ILauncherService? launcher = null,
        AppVersion? version = null)
    {
        return new AboutViewModel(
            new SupportInfo(version ?? Version, Paths),
            Paths,
            clipboard ?? new FakeClipboard(),
            launcher ?? new FakeLauncher(),
            navigation,
            NullLogger<AboutViewModel>.Instance);
    }
}

/// <summary>
/// remembers the opened folders instead of starting the file manager
/// </summary>
internal sealed class FakeLauncher : ILauncherService
{
    public List<string> OpenedFolders { get; } = [];

    public bool Succeeds { get; set; } = true;

    public Task<bool> OpenFolderAsync(string path)
    {
        OpenedFolders.Add(path);
        return Task.FromResult(Succeeds);
    }
}
