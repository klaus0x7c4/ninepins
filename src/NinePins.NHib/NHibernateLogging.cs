using NHibernate;
using NinePins.NHib.Logging;
using ILoggerFactory = Microsoft.Extensions.Logging.ILoggerFactory;

namespace NinePins.NHib;

public static class NHibernateLogging
{
    /// <summary>
    /// bridges NHibernate's internal logging to the application's logging pipeline (ADR-0005)
    /// </summary>
    /// <remarks>
    /// NHibernate's logger factory is global and NHibernate keeps its loggers in static fields, so this
    /// must be called once at startup before NHibernate is used, with a logger factory that lives as long
    /// as the application.
    /// </remarks>
    public static void UseLoggerFactory(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);
        NHibernateLogger.SetLoggersFactory(new MicrosoftLoggingNHibernateLoggerFactory(loggerFactory));
    }
}
