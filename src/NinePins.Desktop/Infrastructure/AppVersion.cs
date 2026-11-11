using System.Globalization;
using System.Reflection;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// version of the app as shown in the footer, the about page and error messages (ADR-0018),
/// e.g. "NinePins 0.4.0-dev (7f561d0)"
/// </summary>
public sealed class AppVersion
{
    private const string ProductName = "NinePins";
    private const int ShortCommitLength = 7;
    private const string BuildDateKey = "BuildDate";
    private const string BuildDateFormat = "yyyy-MM-dd";

    /// <param name="informationalVersion">SemVer with the git commit as build metadata, e.g.
    /// "0.4.0-dev+7f561d0c3…"; the commit is optional</param>
    /// <param name="buildDate">day the app was built; null if unknown</param>
    public AppVersion(string informationalVersion, DateOnly? buildDate = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(informationalVersion);

        var plus = informationalVersion.IndexOf('+', StringComparison.Ordinal);
        Version = plus < 0 ? informationalVersion : informationalVersion[..plus];
        var metadata = plus < 0 ? string.Empty : informationalVersion[(plus + 1)..];
        Commit = metadata.Length == 0 ? null : metadata[..Math.Min(ShortCommitLength, metadata.Length)];
        BuildDate = buildDate;
    }

    /// <summary>
    /// SemVer without build metadata, e.g. "0.4.0-dev"
    /// </summary>
    public string Version { get; }

    /// <summary>
    /// short git commit hash; null if the build has none
    /// </summary>
    public string? Commit { get; }

    /// <summary>
    /// day the app was built (UTC); null if unknown
    /// </summary>
    public DateOnly? BuildDate { get; }

    /// <summary>
    /// product name, version and short commit, e.g. "NinePins 0.4.0-dev (7f561d0)"
    /// </summary>
    public string DisplayText => Commit is null ? $"{ProductName} {Version}" : $"{ProductName} {Version} ({Commit})";

    /// <summary>
    /// the version of the given assembly (its <see cref="AssemblyInformationalVersionAttribute"/>) and
    /// its build date (assembly metadata "BuildDate", set in the project file)
    /// </summary>
    public static AppVersion FromAssembly(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? assembly.GetName().Version?.ToString()
            ?? "0.0.0";
        var buildDate = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == BuildDateKey)?.Value;
        return new AppVersion(version, ParseBuildDate(buildDate));
    }

    public override string ToString() => DisplayText;

    private static DateOnly? ParseBuildDate(string? text)
    {
        return DateOnly.TryParseExact(text, BuildDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }
}
