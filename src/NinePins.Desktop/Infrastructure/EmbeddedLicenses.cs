using System.Text.Json;
using System.Text.Json.Serialization;

namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// the license of the app and the list of the shipped third-party components with their license texts,
/// embedded in this assembly (ADR-0018)
/// </summary>
public static class EmbeddedLicenses
{
    private const string ResourcePrefix = "NinePins.Desktop.";
    private const string ComponentsResource = ResourcePrefix + "ThirdPartyComponents.json";
    private const string LicensesResourcePrefix = ResourcePrefix + "ThirdPartyLicenses.";
    private const string AppLicenseResource = ResourcePrefix + "LICENSE.txt";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly Lazy<IReadOnlyList<ThirdPartyComponent>> LazyComponents = new(LoadComponents);

    /// <summary>
    /// the shipped libraries, fonts and the .NET runtime, sorted by name
    /// </summary>
    public static IReadOnlyList<ThirdPartyComponent> Components => LazyComponents.Value;

    /// <summary>
    /// the MIT license of NinePins (LICENSE.txt)
    /// </summary>
    public static string AppLicenseText => ReadResource(AppLicenseResource);

    /// <summary>
    /// the full text of <see cref="ThirdPartyComponent.LicenseFile"/>
    /// </summary>
    /// <exception cref="FileNotFoundException">no license text with this name is embedded</exception>
    public static string GetLicenseText(ThirdPartyComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return ReadResource(LicensesResourcePrefix + component.LicenseFile);
    }

    private static List<ThirdPartyComponent> LoadComponents()
    {
        using var stream = OpenResource(ComponentsResource);
        var components = JsonSerializer.Deserialize<List<ThirdPartyComponent>>(stream, JsonOptions)
            ?? throw new InvalidDataException($"{ComponentsResource} is empty");
        return [.. components
            .Select(component => component.Kind == ThirdPartyComponentKind.Runtime
                ? component with { Version = Environment.Version.ToString() }
                : component)
            .OrderBy(component => component.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private static string ReadResource(string name)
    {
        using var reader = new StreamReader(OpenResource(name));
        return reader.ReadToEnd();
    }

    private static Stream OpenResource(string name)
    {
        return typeof(EmbeddedLicenses).Assembly.GetManifestResourceStream(name)
            ?? throw new FileNotFoundException($"Embedded resource {name} not found", name);
    }
}
