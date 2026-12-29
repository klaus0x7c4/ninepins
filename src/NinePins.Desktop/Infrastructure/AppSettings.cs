using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// preferences of this PC, not domain data (ADR-0024): loaded once at start, changed in memory and saved when the
/// app is closed regularly; after a crash the preferences of the last regular close apply
/// </summary>
public sealed class AppSettings
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>
    /// culture name of the UI language, e.g. "de-DE"; null (never changed by the user) or unknown: language of the system
    /// </summary>
    public string? UILanguage { get; set; }

    /// <summary>
    /// look of new live score windows: the one chosen last (Q105)
    /// </summary>
    public bool IsLiveScoreDark { get; set; }

    public WindowPlacement? MainWindow { get; set; }

    /// <summary>
    /// placement of the live score window that was closed last (Q103)
    /// </summary>
    public WindowPlacement? LiveScoreWindow { get; set; }

    /// <summary>
    /// a missing or unreadable file gives the defaults: preferences must never keep the app from starting
    /// </summary>
    public static AppSettings Load(string file, ILogger<AppSettings> log)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);
        ArgumentNullException.ThrowIfNull(log);

        try
        {
            if (File.Exists(file))
            {
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(file), JsonOptions) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Cannot read the settings file, the defaults are used");
        }
        return new AppSettings();
    }

    /// <summary>
    /// an error is only logged: it must not keep the app from closing
    /// </summary>
    public void Save(string file, ILogger<AppSettings> log)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(file);
        ArgumentNullException.ThrowIfNull(log);

        try
        {
            File.WriteAllText(file, JsonSerializer.Serialize(this, JsonOptions));
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Cannot write the settings file");
        }
    }
}
