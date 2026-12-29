using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;
using OfficeIMO.Printing;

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
            () => new ClubsViewModel(database, shownDialogs, new ImageImporter(), new MatchReportNotifier(), TimeProvider.System),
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
            () => CreateStart(navigation, database, dialogs),
            time ?? TimeProvider.System,
            NullLogger<SetupViewModel>.Instance);
    }

    public static StartViewModel CreateStart(NavigationService navigation, Database database, IDialogService? dialogs = null, TimeProvider? time = null)
    {
        return new StartViewModel(
            database,
            navigation,
            () => CreateNewMatchReport(navigation, database, dialogs, time),
            () => CreateMatchReports(navigation, database, dialogs, time),
            () => CreateMatchReport(database, dialogs, time, navigation),
            () => CreateMasterData(database, dialogs),
            () => CreateSettings(navigation, database, dialogs));
    }

    public static NewMatchReportViewModel CreateNewMatchReport(NavigationService navigation, Database database, IDialogService? dialogs = null,
        TimeProvider? time = null)
    {
        return new NewMatchReportViewModel(
            database,
            dialogs ?? new FakeDialogs(),
            navigation,
            () => CreateMatchReport(database, dialogs, time, navigation),
            time ?? TimeProvider.System,
            NullLogger<NewMatchReportViewModel>.Instance);
    }

    public static MatchReportsViewModel CreateMatchReports(NavigationService navigation, Database database, IDialogService? dialogs = null,
        TimeProvider? time = null, MatchReportNotifier? notifier = null)
    {
        var reportNotifier = notifier ?? new MatchReportNotifier();
        return new MatchReportsViewModel(
            database,
            dialogs ?? new FakeDialogs(),
            navigation,
            reportNotifier,
            () => CreateMatchReport(database, dialogs, time, navigation, reportNotifier),
            time ?? TimeProvider.System,
            NullLogger<MatchReportsViewModel>.Instance);
    }

    public static MatchReportViewModel CreateMatchReport(Database database, IDialogService? dialogs = null, TimeProvider? time = null,
        NavigationService? navigation = null, MatchReportNotifier? notifier = null, ILiveScoreWindows? liveScoreWindows = null,
        ILauncherService? launcher = null, AppPaths? paths = null, IPrintService? printers = null, MatchDocumentOpener? documentOpener = null)
    {
        var shownDialogs = dialogs ?? new FakeDialogs();
        var today = time ?? TimeProvider.System;
        var opener = documentOpener ?? CreateOpener(database, shownDialogs, launcher, paths, printers);
        return new MatchReportViewModel(
            database,
            shownDialogs,
            navigation ?? new NavigationService(),
            notifier ?? new MatchReportNotifier(),
            liveScoreWindows ?? new FakeLiveScoreWindows(),
            opener,
            new GameDataViewModel(database, shownDialogs, today, NullLogger<GameDataViewModel>.Instance),
            new LineUpViewModel(database, shownDialogs,
                new LineUpSheetDocument(NullLogger<LineUpSheetDocument>.Instance, NullLogger<LocalizerBase>.Instance, Version),
                opener, today, NullLogger<LineUpViewModel>.Instance),
            new ResultsViewModel(database,
                new TallySheetDocument(NullLogger<TallySheetDocument>.Instance, NullLogger<LocalizerBase>.Instance, Version),
                opener, today, NullLogger<ResultsViewModel>.Instance),
            new FinishViewModel(database, shownDialogs,
                new NinePinsReportDocument(NullLogger<NinePinsReportDocument>.Instance, NullLogger<LocalizerBase>.Instance, Version),
                opener, today, NullLogger<FinishViewModel>.Instance));
    }

    /// <param name="time">by default every delay ends at once</param>
    public static MatchDocumentOpener CreateOpener(Database database, IDialogService? dialogs = null, ILauncherService? launcher = null,
        AppPaths? paths = null, IPrintService? printers = null, TimeProvider? time = null)
    {
        var noPrinters = Mock.Of<IPrintService>(p => p.GetPrintersAsync(It.IsAny<CancellationToken>())
            == Task.FromResult<IReadOnlyList<PrinterInfo>>(Array.Empty<PrinterInfo>()));
        return new MatchDocumentOpener(database, dialogs ?? new FakeDialogs(), launcher ?? new FakeLauncher(), printers ?? noPrinters,
            paths ?? Paths, time ?? new ImmediateTimeProvider(), NullLogger<MatchDocumentOpener>.Instance);
    }

    public static MainViewModel CreateMain(NavigationService navigation, Database database, Localizer? localizer = null,
        MatchDocumentOpener? opener = null)
    {
        return new MainViewModel(
            navigation,
            new DialogService(new FakeClipboard(), new NoopLocalizer()),
            localizer ?? new Localizer(NullLogger<LocalizerBase>.Instance),
            Version,
            database,
            opener ?? CreateOpener(database),
            () => CreateStart(navigation, database),
            () => CreateSetup(navigation, database),
            () => CreateAbout(navigation));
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
/// remembers the reports whose live score window was requested instead of opening windows
/// </summary>
internal sealed class FakeLiveScoreWindows : ILiveScoreWindows
{
    public List<Guid> Shown { get; } = [];

    public void Show(Guid reportId) => Shown.Add(reportId);
}

/// <summary>
/// ends every delay at once
/// </summary>
internal sealed class ImmediateTimeProvider : TimeProvider
{
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        base.CreateTimer(callback, state, TimeSpan.Zero, period);
}

/// <summary>
/// remembers the opened folders and files instead of starting a program
/// </summary>
internal sealed class FakeLauncher : ILauncherService
{
    public List<string> OpenedFolders { get; } = [];

    public List<string> OpenedFiles { get; } = [];

    public bool Succeeds { get; set; } = true;

    public Task<bool> OpenFolderAsync(string path)
    {
        OpenedFolders.Add(path);
        return Task.FromResult(Succeeds);
    }

    public Task<bool> OpenFileAsync(string path)
    {
        OpenedFiles.Add(path);
        return Task.FromResult(Succeeds);
    }
}
