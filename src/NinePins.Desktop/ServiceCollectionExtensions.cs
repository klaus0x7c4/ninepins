using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.NHib;
using OfficeIMO.Printing;
using Serilog;

namespace NinePins.Desktop;

internal static class ServiceCollectionExtensions
{
    /// <summary>
    /// registers all services of the desktop app; logging uses the static Serilog logger
    /// (<see cref="Log.Logger"/>), which is configured in <see cref="Program.Main"/>
    /// </summary>
    public static IServiceCollection AddNinePinsDesktop(this IServiceCollection services, AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        services.AddLogging(builder => builder.AddSerilog(dispose: false));
        services.AddSingleton(paths);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(sp => AppSettings.Load(paths.SettingsFile, sp.GetRequiredService<ILogger<AppSettings>>()));

        services.AddSingleton<Localizer>();
        services.AddSingleton<ILocalizer>(sp => sp.GetRequiredService<Localizer>());

        services.AddNinePinsPersistence(paths.DatabaseFile);

        services.AddSingleton(AppVersion.FromAssembly(typeof(App).Assembly));
        services.AddSingleton<SupportInfo>();

        services.AddSingleton<IClipboardService, AvaloniaClipboardService>();
        services.AddSingleton<ILauncherService, AvaloniaLauncherService>();
        services.AddSingleton<ImageImporter>();
        services.AddSingleton<NinePinsReportDocument>();
        services.AddSingleton<TallySheetDocument>();
        services.AddSingleton<LineUpSheetDocument>();
        services.AddSingleton<IPrintService, PrintService>();
        services.AddSingleton<MatchDocumentOpener>();
        services.AddSingleton<DialogService>();
        services.AddSingleton<IDialogService>(sp => sp.GetRequiredService<DialogService>());
        services.AddSingleton<UnexpectedErrorHandler>();

        // live score windows (ADR-0022): one window per report, updated from the stored report
        services.AddSingleton<MatchReportNotifier>();
        services.AddSingleton<ILiveScoreWindows, LiveScoreWindows>();
        services.AddTransient<LiveScoreViewModel>();
        services.AddSingleton<Func<LiveScoreViewModel>>(sp => sp.GetRequiredService<LiveScoreViewModel>);

        services.AddSingleton<NavigationService>();
        services.AddTransient<MainViewModel>();
        services.AddPage<StartViewModel>();
        services.AddPage<NewMatchReportViewModel>();
        services.AddPage<MatchReportsViewModel>();
        services.AddPage<MatchReportViewModel>();
        services.AddTransient<GameDataViewModel>();
        services.AddTransient<LineUpViewModel>();
        services.AddTransient<ResultsViewModel>();
        services.AddTransient<FinishViewModel>();
        services.AddPage<MasterDataViewModel>();
        services.AddPage<SettingsViewModel>();
        services.AddPage<AboutViewModel>();
        services.AddPage<SetupViewModel>();

        // categories of the master data page, created anew when the category is selected
        services.AddTransient<AssociationsViewModel>();
        services.AddSingleton<Func<AssociationsViewModel>>(sp => sp.GetRequiredService<AssociationsViewModel>);
        services.AddTransient<AgeGroupsViewModel>();
        services.AddSingleton<Func<AgeGroupsViewModel>>(sp => sp.GetRequiredService<AgeGroupsViewModel>);
        services.AddTransient<PlayersViewModel>();
        services.AddSingleton<Func<PlayersViewModel>>(sp => sp.GetRequiredService<PlayersViewModel>);
        services.AddTransient<TeamsViewModel>();
        services.AddSingleton<Func<TeamsViewModel>>(sp => sp.GetRequiredService<TeamsViewModel>);
        services.AddTransient<ClubsViewModel>();
        services.AddSingleton<Func<ClubsViewModel>>(sp => sp.GetRequiredService<ClubsViewModel>);
        services.AddTransient<LeaguesViewModel>();
        services.AddSingleton<Func<LeaguesViewModel>>(sp => sp.GetRequiredService<LeaguesViewModel>);
        services.AddTransient<SeasonsViewModel>();
        services.AddSingleton<Func<SeasonsViewModel>>(sp => sp.GetRequiredService<SeasonsViewModel>);

        return services;
    }

    /// <summary>
    /// registers a page and a factory for it, so other pages can create it when they navigate to it
    /// </summary>
    private static IServiceCollection AddPage<TPage>(this IServiceCollection services)
        where TPage : PageViewModel
    {
        services.AddTransient<TPage>();
        services.AddSingleton<Func<TPage>>(sp => sp.GetRequiredService<TPage>);
        return services;
    }
}
