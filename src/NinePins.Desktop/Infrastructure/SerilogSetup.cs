using Serilog;
using Serilog.Events;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// configures Serilog: size-based rolling log files in the application data folder (ADR-0005)
/// </summary>
internal static class SerilogSetup
{
    private const string LogFileName = "ninepins.log";
    private const long FileSizeLimitBytes = 10 * 1024 * 1024;
    private const int RetainedFileCountLimit = 10;
    private const string OutputTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {SourceContext}: {Message:lj}{NewLine}{Exception}";

    public static Serilog.ILogger CreateLogger(string logDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory);

        return new LoggerConfiguration()
#if DEBUG
            .MinimumLevel.Debug()
            .WriteTo.Debug(outputTemplate: OutputTemplate, formatProvider: null)
#else
            .MinimumLevel.Information()
#endif
            .MinimumLevel.Override("NHibernate", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .WriteTo.File(
                Path.Combine(logDirectory, LogFileName),
                outputTemplate: OutputTemplate,
                formatProvider: null,
                fileSizeLimitBytes: FileSizeLimitBytes,
                rollOnFileSizeLimit: true,
                retainedFileCountLimit: RetainedFileCountLimit)
            .CreateLogger();
    }
}
