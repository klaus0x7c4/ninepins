using System.Globalization;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a time of day typed into a text field (start and end of a match, Q87): faster than a time picker, and it
/// accepts the usual ways of typing a time
/// </summary>
public static class TimeInput
{
    /// <summary>
    /// reads "13:05", "13.05", "1305", "905" (09:05) or "13" (13:00); empty input is no time
    /// </summary>
    /// <returns>false if the text is no time of day</returns>
    public static bool TryParse(string? text, out TimeOnly? time)
    {
        time = null;
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return true;
        }

        string hours;
        string minutes;
        var separator = trimmed.IndexOfAny([':', '.']);
        if (separator >= 0)
        {
            hours = trimmed[..separator];
            minutes = trimmed[(separator + 1)..];
        }
        else if (trimmed.Length <= 2)
        {
            hours = trimmed;
            minutes = "0";
        }
        else
        {
            hours = trimmed[..^2];
            minutes = trimmed[^2..];
        }

        if (hours.Length is < 1 or > 2 || minutes.Length is < 1 or > 2
            || !int.TryParse(hours, NumberStyles.None, CultureInfo.InvariantCulture, out var hour)
            || !int.TryParse(minutes, NumberStyles.None, CultureInfo.InvariantCulture, out var minute)
            || hour > 23 || minute > 59)
        {
            return false;
        }

        time = new TimeOnly(hour, minute);
        return true;
    }

    /// <summary>
    /// "13:05"; empty for no time
    /// </summary>
    public static string Format(TimeOnly? time) => time?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
}
