using System.Text.Json;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the list of third-party components (ADR-0018) cannot silently fall behind the packages of the app
/// </summary>
public class EmbeddedLicensesTests
{
    /// <summary>
    /// referenced only in Debug builds, hence not shipped (and not listed)
    /// </summary>
    private static readonly string[] DebugOnlyPackages = ["AvaloniaUI.DiagnosticsSupport"];

    private const string LicensesResourcePrefix = "NinePins.Desktop.ThirdPartyLicenses.";

    [Fact]
    public void Components_Packages_SameAsTheShippedPackagesOfTheDesktopApp()
    {
        var listed = EmbeddedLicenses.Components.SelectMany(component => component.Packages).Order(StringComparer.Ordinal).ToList();

        var shipped = ReadShippedPackages().Order(StringComparer.Ordinal).ToList();

        // a difference lists the packages to add to or remove from About/ThirdPartyComponents.json
        Assert.Equal(shipped, listed);
    }

    [Fact]
    public void Components_Library_VersionOfAllItsPackages()
    {
        foreach (var component in EmbeddedLicenses.Components.Where(component => component.Kind == ThirdPartyComponentKind.Library))
        {
            Assert.NotEmpty(component.Packages);
            Assert.All(component.Packages, package => Assert.EndsWith("/" + component.Version, package, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Components_Font_NoPackages()
    {
        var fonts = EmbeddedLicenses.Components.Where(component => component.Kind == ThirdPartyComponentKind.Font).ToList();

        Assert.NotEmpty(fonts);
        Assert.All(fonts, font => Assert.Empty(font.Packages));
    }

    [Fact]
    public void Components_Runtime_VersionOfTheRunningRuntime()
    {
        var runtime = Assert.Single(EmbeddedLicenses.Components, component => component.Kind == ThirdPartyComponentKind.Runtime);

        Assert.Equal(Environment.Version.ToString(), runtime.Version);
        Assert.Empty(runtime.Packages);
    }

    [Fact]
    public void Components_Names_Unique()
    {
        var names = EmbeddedLicenses.Components.Select(component => component.Name).ToList();

        Assert.Equal(names.Count, names.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Components_All_SortedByName()
    {
        var names = EmbeddedLicenses.Components.Select(component => component.Name).ToList();

        Assert.Equal(names.Order(StringComparer.OrdinalIgnoreCase), names);
    }

    [Fact]
    public void Components_All_HttpsProjectPageAndLicense()
    {
        Assert.All(EmbeddedLicenses.Components, component =>
        {
            Assert.Equal(Uri.UriSchemeHttps, component.Url.Scheme);
            Assert.False(string.IsNullOrWhiteSpace(component.License));
            Assert.False(string.IsNullOrWhiteSpace(component.Version));
        });
    }

    [Fact]
    public void GetLicenseText_EveryComponent_TextEmbedded()
    {
        Assert.All(EmbeddedLicenses.Components, component =>
            Assert.False(string.IsNullOrWhiteSpace(EmbeddedLicenses.GetLicenseText(component)), component.Name));
    }

    [Fact]
    public void ThirdPartyLicenses_EveryEmbeddedFile_UsedByAComponent()
    {
        var used = EmbeddedLicenses.Components.Select(component => LicensesResourcePrefix + component.LicenseFile).ToHashSet();

        var embedded = typeof(EmbeddedLicenses).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(LicensesResourcePrefix, StringComparison.Ordinal));

        Assert.All(embedded, name => Assert.Contains(name, used));
    }

    [Fact]
    public void GetLicenseText_UnknownFile_Throws()
    {
        var component = EmbeddedLicenses.Components[0] with { LicenseFile = "Unknown.txt" };

        Assert.Throws<FileNotFoundException>(() => EmbeddedLicenses.GetLicenseText(component));
    }

    [Fact]
    public void AppLicenseText_Embedded_MitLicense()
    {
        Assert.StartsWith("MIT License", EmbeddedLicenses.AppLicenseText, StringComparison.Ordinal);
    }

    /// <summary>
    /// packages with files that end up in the output of the desktop app (as "Id/Version"), read from the
    /// restore result of the desktop project: all packages reachable from its package and project
    /// references, without the Debug-only ones and without packages that contain no runtime files
    /// (build tools, meta packages, assemblies already part of .NET)
    /// </summary>
    private static List<string> ReadShippedPackages()
    {
        using var assets = JsonDocument.Parse(File.ReadAllText(FindAssetsFile()));
        var root = assets.RootElement;
        var framework = root.GetProperty("project").GetProperty("frameworks").EnumerateObject().Single();
        var target = root.GetProperty("targets").GetProperty(framework.Name);

        var libraries = target.EnumerateObject().ToDictionary(
            library => library.Name[..library.Name.IndexOf('/', StringComparison.Ordinal)],
            library => library,
            StringComparer.OrdinalIgnoreCase);

        var pending = new Stack<string>(framework.Value.GetProperty("dependencies").EnumerateObject()
            .Select(dependency => dependency.Name)
            .Except(DebugOnlyPackages, StringComparer.OrdinalIgnoreCase)
            .Concat(libraries.Where(library => IsProject(library.Value.Value)).Select(library => library.Key)));
        var reached = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (pending.TryPop(out var name))
        {
            if (!reached.Add(name) || !libraries.TryGetValue(name, out var library)
                || !library.Value.TryGetProperty("dependencies", out var dependencies))
            {
                continue;
            }

            foreach (var dependency in dependencies.EnumerateObject())
            {
                pending.Push(dependency.Name);
            }
        }

        return [.. reached
            .Select(name => libraries[name])
            .Where(library => !IsProject(library.Value) && HasRuntimeFiles(library.Value))
            .Select(library => library.Name)];
    }

    private static bool IsProject(JsonElement library) => library.GetProperty("type").GetString() == "project";

    private static bool HasRuntimeFiles(JsonElement library)
    {
        return new[] { "runtime", "native", "runtimeTargets" }.Any(section =>
            library.TryGetProperty(section, out var files)
            && files.EnumerateObject().Any(file => !file.Name.EndsWith("_._", StringComparison.Ordinal)));
    }

    /// <summary>
    /// obj/NinePins.Desktop/project.assets.json in the build output of these tests (ArtifactsPath); the
    /// desktop project is restored before this test project is built
    /// </summary>
    private static string FindAssetsFile()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var assetsFile = Path.Combine(directory.FullName, "obj", "NinePins.Desktop", "project.assets.json");
            if (File.Exists(assetsFile))
            {
                return assetsFile;
            }
        }

        throw new FileNotFoundException($"project.assets.json of the desktop project not found above {AppContext.BaseDirectory}");
    }
}
