namespace NinePins.Desktop.Infrastructure;

public static class TimeProviderExtensions
{
    /// <summary>
    /// today's date at the bowling alley (local time zone of the PC), e.g. to find the current season
    /// </summary>
    public static DateOnly GetLocalToday(this TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(time);

        return DateOnly.FromDateTime(time.GetLocalNow().DateTime);
    }
}
