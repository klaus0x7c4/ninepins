namespace NinePins.Desktop.Infrastructure;

public static class TaskExtensions
{
    /// <summary>
    /// lets <paramref name="task"/> run without waiting for it, e.g. an asynchronous reaction to a property
    /// change; an exception reaches the global error handler (Q75) through the synchronization context of the
    /// caller (the dispatcher), like one of an event handler, instead of being lost with the task
    /// </summary>
    /// <remarks>
    /// async void on purpose: it is the way an exception gets to the synchronization context (coding guidelines:
    /// only for event handlers, which these reactions are)
    /// </remarks>
    public static async void ReportErrors(this Task task)
    {
        ArgumentNullException.ThrowIfNull(task);

        await task;
    }
}
