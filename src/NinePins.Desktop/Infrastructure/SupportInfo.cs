using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using NinePins.NHib;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// technical information that helps with error reports (ADR-0018): version, runtime, operating system,
/// languages, database schema; written in English, because it is read by the developer, and without
/// personal data (hence without the folders, which contain the user name)
/// </summary>
public sealed class SupportInfo
{
    public SupportInfo(AppVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);
        Version = version;
    }

    public AppVersion Version { get; }

    /// <summary>
    /// e.g. ".NET 10.0.3"
    /// </summary>
    public static string Runtime => RuntimeInformation.FrameworkDescription;

    /// <summary>
    /// e.g. "Microsoft Windows 10.0.26300 (X64)"
    /// </summary>
    public static string OperatingSystem => $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})";

    /// <summary>
    /// UI language and regional format, e.g. "de-DE / de-DE"; read on every access, the UI language
    /// can be changed at runtime
    /// </summary>
    public static string Languages => $"{CultureInfo.CurrentUICulture.Name} / {CultureInfo.CurrentCulture.Name}";

    /// <summary>
    /// version of the newest migration, e.g. 202611041200
    /// </summary>
    public static long SchemaVersion => Database.LatestSchemaVersion;

    /// <summary>
    /// one line per item, e.g. "Runtime: .NET 10.0.3"
    /// </summary>
    public string GetText()
    {
        var builtOn = Version.BuildDate is { } buildDate
            ? string.Create(CultureInfo.InvariantCulture, $", built {buildDate:yyyy-MM-dd}")
            : string.Empty;

        return new StringBuilder()
            .AppendLine(CultureInfo.InvariantCulture, $"Version: {Version.DisplayText}{builtOn}")
            .AppendLine(CultureInfo.InvariantCulture, $"Runtime: {Runtime}")
            .AppendLine(CultureInfo.InvariantCulture, $"Operating system: {OperatingSystem}")
            .AppendLine(CultureInfo.InvariantCulture, $"UI language / regional format: {Languages}")
            .Append(CultureInfo.InvariantCulture, $"Database schema: {SchemaVersion}")
            .ToString();
    }
}
