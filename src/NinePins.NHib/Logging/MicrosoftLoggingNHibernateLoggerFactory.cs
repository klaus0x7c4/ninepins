using Microsoft.Extensions.Logging;
using NHibernate;
using ILoggerFactory = Microsoft.Extensions.Logging.ILoggerFactory;

namespace NinePins.NHib.Logging;

/// <summary>
/// bridges NHibernate's internal logging to Microsoft.Extensions.Logging (ADR-0005)
/// </summary>
internal sealed class MicrosoftLoggingNHibernateLoggerFactory : INHibernateLoggerFactory
{
    private readonly ILoggerFactory _loggerFactory;

    public MicrosoftLoggingNHibernateLoggerFactory(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory;
    }

    public INHibernateLogger LoggerFor(string keyName) => new MicrosoftLoggingNHibernateLogger(_loggerFactory.CreateLogger(keyName));

    public INHibernateLogger LoggerFor(Type type) => new MicrosoftLoggingNHibernateLogger(_loggerFactory.CreateLogger(type));
}

internal sealed class MicrosoftLoggingNHibernateLogger : INHibernateLogger
{
    private readonly ILogger _logger;

    public MicrosoftLoggingNHibernateLogger(ILogger logger)
    {
        _logger = logger;
    }

    public bool IsEnabled(NHibernateLogLevel logLevel) => _logger.IsEnabled(ToLogLevel(logLevel));

    public void Log(NHibernateLogLevel logLevel, NHibernateLogValues state, Exception? exception)
    {
        // NHibernate uses composite format strings ({0}), not message templates; format them here
        _logger.Log(ToLogLevel(logLevel), default, state, exception, static (s, _) => s.ToString());
    }

    internal static LogLevel ToLogLevel(NHibernateLogLevel logLevel) => logLevel switch
    {
        NHibernateLogLevel.Trace => LogLevel.Trace,
        NHibernateLogLevel.Debug => LogLevel.Debug,
        NHibernateLogLevel.Info => LogLevel.Information,
        NHibernateLogLevel.Warn => LogLevel.Warning,
        NHibernateLogLevel.Error => LogLevel.Error,
        NHibernateLogLevel.Fatal => LogLevel.Critical,
        _ => LogLevel.None,
    };
}
