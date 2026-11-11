namespace NinePins.Tests.Desktop;

/// <summary>
/// a clock standing still at a fixed local time
/// </summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;
    private readonly TimeZoneInfo _timeZone;

    public FixedTimeProvider(DateTimeOffset localNow)
    {
        _now = localNow;
        _timeZone = TimeZoneInfo.CreateCustomTimeZone("Test", localNow.Offset, "Test", "Test");
    }

    public override TimeZoneInfo LocalTimeZone => _timeZone;

    public override DateTimeOffset GetUtcNow() => _now.ToUniversalTime();
}
