using Avalonia;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.Themes;
using Serilog;

namespace NinePins.Desktop;

internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static int Main(string[] args)
    {
        var paths = AppPaths.Current;
        Log.Logger = SerilogSetup.CreateLogger(paths.LogDirectory);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Fatal(e.ExceptionObject as Exception, "Unhandled exception (terminating: {IsTerminating})", e.IsTerminating);
        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error(e.Exception, "Unobserved task exception");
            e.SetObserved();
        };

        try
        {
            Log.Information("{Version} starting", AppVersion.FromAssembly(typeof(Program).Assembly).DisplayText);
            LogDataDirectory(paths);
            return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "NinePins terminated unexpectedly");
            throw;
        }
        finally
        {
            Log.Information("NinePins stopped");
            Log.CloseAndFlush();
        }
    }

    /// <summary>
    /// where the data is stored and why (portable mode, ADR-0019)
    /// </summary>
    private static void LogDataDirectory(AppPaths paths)
    {
        switch (paths.Source)
        {
            case DataDirectorySource.EnvironmentVariable:
                Log.Information(
                    "Portable mode is on, because the environment variable {Variable} is set; data directory: {DataDirectory}",
                    AppPaths.DataDirectoryVariable,
                    paths.DataDirectory);
                break;
            case DataDirectorySource.PortableFile:
                Log.Information(
                    "Portable mode is on, because the file {PortableFile} is next to the executable; data directory: {DataDirectory}",
                    AppPaths.PortableFileName,
                    paths.DataDirectory);
                break;
            default:
                Log.Information("Portable mode is off; data directory: {DataDirectory}", paths.DataDirectory);
                break;
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
    {
        var appBuilder = AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithNinePinsFonts()
            .LogToTrace();

        if (OperatingSystem.IsLinux()
            && Environment.GetEnvironmentVariable("WAYLAND_DISPLAY") is not null)
        {
            appBuilder = appBuilder.UseWayland();
        }

        return appBuilder;
    }
}
