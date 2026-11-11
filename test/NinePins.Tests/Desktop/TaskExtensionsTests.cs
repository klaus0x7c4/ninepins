using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

public class TaskExtensionsTests
{
    [Fact]
    public void ReportErrors_TaskFails_ExceptionPostedToSynchronizationContext()
    {
        var context = new RecordingContext();
        var failure = new TaskCompletionSource();

        RunIn(context, () => failure.Task.ReportErrors());
        failure.SetException(new InvalidOperationException("Datenbank nicht erreichbar"));

        var exception = Assert.Single(context.Exceptions);
        Assert.Equal("Datenbank nicht erreichbar", exception.Message);
    }

    [Fact]
    public void ReportErrors_TaskSucceeds_NothingPosted()
    {
        var context = new RecordingContext();
        var success = new TaskCompletionSource();

        RunIn(context, () => success.Task.ReportErrors());
        success.SetResult();

        Assert.Empty(context.Exceptions);
    }

    private static void RunIn(SynchronizationContext context, Action action)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            action();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>
    /// runs posted callbacks at once and records their exceptions, as the dispatcher passes them to the global
    /// error handler
    /// </summary>
    private sealed class RecordingContext : SynchronizationContext
    {
        public List<Exception> Exceptions { get; } = [];

        public override void Post(SendOrPostCallback d, object? state)
        {
            try
            {
                d(state);
            }
            catch (Exception exception)
            {
                Exceptions.Add(exception);
            }
        }
    }
}
