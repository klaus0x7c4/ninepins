using Microsoft.Extensions.Logging;
using NHibernate;
using NinePins.NHib.Logging;

namespace NinePins.Tests.Persistence;

public class MicrosoftLoggingNHibernateLoggerTests
{
    [Theory]
    [InlineData(NHibernateLogLevel.Trace, LogLevel.Trace)]
    [InlineData(NHibernateLogLevel.Debug, LogLevel.Debug)]
    [InlineData(NHibernateLogLevel.Info, LogLevel.Information)]
    [InlineData(NHibernateLogLevel.Warn, LogLevel.Warning)]
    [InlineData(NHibernateLogLevel.Error, LogLevel.Error)]
    [InlineData(NHibernateLogLevel.Fatal, LogLevel.Critical)]
    [InlineData(NHibernateLogLevel.None, LogLevel.None)]
    public void ToLogLevel_NHibernateLevel_MapsToLogLevel(NHibernateLogLevel nhLevel, LogLevel expected)
    {
        Assert.Equal(expected, MicrosoftLoggingNHibernateLogger.ToLogLevel(nhLevel));
    }

    [Fact]
    public void Log_CompositeFormat_LogsFormattedMessage()
    {
        var logger = new RecordingLogger();
        var nhLogger = new MicrosoftLoggingNHibernateLogger(logger);

        nhLogger.Log(NHibernateLogLevel.Warn, new NHibernateLogValues("value {0} of {1}", [1, "x"]), null);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Equal("value 1 of x", entry.Message);
    }

    private sealed class RecordingLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, formatter(state, exception)));
        }
    }
}
