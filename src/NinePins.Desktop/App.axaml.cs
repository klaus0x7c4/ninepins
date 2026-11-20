using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Desktop.Views;
using NinePins.NHib;

namespace NinePins.Desktop;

public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // the container is only built for the real app, not for the designer (no desktop lifetime there)
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            _services = new ServiceCollection()
                .AddNinePinsDesktop(AppPaths.Current)
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            desktop.Exit += (_, _) => _services.Dispose();
            // closing the main window also closes the live score windows instead of keeping the app running
            // invisibly (ADR-0022)
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;

            // must be set before any XAML using the Resx markup extension is loaded, also for the error window
            InitializeLocalization(_services.GetRequiredService<ILocalizer>());

            NHibernateLogging.UseLoggerFactory(_services.GetRequiredService<ILoggerFactory>());
            desktop.MainWindow = (TryCreateDirectories(_services) ?? TryMigrateDatabase(_services)) is { } errorMessageKey
                ? new StartupErrorWindow
                {
                    DataContext = new StartupErrorViewModel(
                        errorMessageKey, _services.GetRequiredService<AppPaths>(), () => desktop.Shutdown(1)),
                }
                : CreateMainWindow(_services);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainWindow CreateMainWindow(IServiceProvider services)
    {
        ShowUnexpectedErrors(services.GetRequiredService<UnexpectedErrorHandler>());

        var viewModel = services.GetRequiredService<MainViewModel>();
        viewModel.ShowFirstPage();
        return new MainWindow { DataContext = viewModel };
    }

    /// <summary>
    /// exceptions nobody handled are shown as an error message instead of ending the app (Q75)
    /// </summary>
    private static void ShowUnexpectedErrors(UnexpectedErrorHandler handler)
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            e.Handled = true;
            _ = handler.HandleAsync(e.Exception);
        };

        // raised on the finalizer thread and already logged by Program; the message needs the UI thread
        TaskScheduler.UnobservedTaskException += (_, e) =>
            Dispatcher.UIThread.Post(() => _ = handler.ShowAsync(e.Exception));
    }

    /// <summary>
    /// creates the folders of the database and the log files; without them the app does not start (ADR-0019)
    /// </summary>
    /// <returns>null if the folders can be used, otherwise the resource key of the error message</returns>
    private static string? TryCreateDirectories(IServiceProvider services)
    {
        var paths = services.GetRequiredService<AppPaths>();
        try
        {
            paths.CreateDirectories();
            return null;
        }
        catch (Exception ex)
        {
            // usually there is no log file either; the message names the folder
            services.GetRequiredService<ILogger<App>>().LogCritical(
                ex, "Cannot create or write to the data directory {DataDirectory}", paths.DataDirectory);
            return StartupErrorViewModel.DataDirectoryFailedKey;
        }
    }

    /// <summary>
    /// creates or upgrades the database before it is used (ADR-0006)
    /// </summary>
    /// <returns>null if the database can be used, otherwise the resource key of the error message</returns>
    private static string? TryMigrateDatabase(IServiceProvider services)
    {
        var log = services.GetRequiredService<ILogger<App>>();
        try
        {
            services.GetRequiredService<Database>().Migrate();
            return null;
        }
        catch (UnknownSchemaVersionException ex)
        {
            log.LogError(ex, "The database was upgraded by a newer version of NinePins");
            return StartupErrorViewModel.UnknownSchemaVersionKey;
        }
        catch (Exception ex)
        {
            // the app cannot work without its database; the user gets a message instead of a crash
            log.LogCritical(ex, "Cannot open or upgrade the database");
            return StartupErrorViewModel.DatabaseFailedKey;
        }
    }

    private static void InitializeLocalization(ILocalizer localizer)
    {
        Resx.Localizer = localizer;
        localizer.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ILocalizer.CurrentUICulture))
            {
                SetUICulture(localizer.CurrentUICulture);
            }
        };
        SetUICulture(localizer.CurrentUICulture);
    }

    /// <summary>
    /// sets the UI language only; date and number formats (CurrentCulture) keep the user's regional settings
    /// </summary>
    private static void SetUICulture(CultureInfo culture)
    {
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
    }
}

public class DebugConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
