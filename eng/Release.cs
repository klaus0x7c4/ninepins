// Tests, publishes and packs the packages of one platform (ADR-0025):
//
//   dotnet run eng/Release.cs win-x64 beta.1      0.6.6-beta.1 (VersionPrefix of Directory.Build.props)
//   dotnet run eng/Release.cs linux-x64           final version 0.6.6
//   dotnet run eng/Release.cs win-x64 v0.6.6      release of this tag: checks it and both changelogs before the
//                                                 build and writes RELEASE-NOTES.md
//   dotnet run eng/Release.cs win-x64 beta.1 --no-setup
//                                                 only the portable package, without Inno Setup; not for a tag
//
// The packages and SHA256SUMS.txt are written to build/release/. Every platform has its own build output, so
// several platforms can be built at the same time. win-x64 needs Inno Setup 6 for the setup:
// winget install JRSoftware.InnoSetup
#:property PublishAot=false

using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

// source code of the shipped version of every LGPL library, named in the notices (LGPL-2.1, ADR-0010)
var lgplSources = new Dictionary<string, string>
{
    ["NHibernate"] = "https://github.com/nhibernate/nhibernate-core/tree/{0}",
    ["re-linq EagerFetching"] = "https://github.com/re-motion/Relinq-EagerFetching/tree/v{0}",
};

var skipSetup = args.Contains("--no-setup");
if (args.Where(arg => arg != "--no-setup").ToArray() is not [("win-x64" or "linux-x64") and var platform, .. var suffix] || suffix.Length > 1)
{
    Console.Error.WriteLine("Usage: dotnet run eng/Release.cs <win-x64|linux-x64> [version suffix, e.g. beta.1; none for a final version | tag] [--no-setup]");
    return 1;
}

var engDirectory = (string)AppContext.GetData("EntryPointFileDirectoryPath")!; // set by dotnet run <file>
var repository = Path.GetDirectoryName(engDirectory)!;
var releaseDirectory = Path.Combine(repository, "build", "release");
var packageRoot = Path.Combine(releaseDirectory, platform);
var packageDirectory = Path.Combine(packageRoot, "NinePins");
var appDirectory = Path.Combine(packageDirectory, "app");
var artifacts = Path.Combine(packageRoot, "artifacts");

// before the tests, so that a missing program is noticed at once
var setupCompiler = platform == "win-x64" && !skipSetup ? FindSetupCompiler() : null;

var versionSuffix = string.Concat(suffix);
string? releaseNotes = null;
if (versionSuffix.StartsWith('v'))
{
    if (skipSetup)
    {
        Console.Error.WriteLine("--no-setup is not possible for a tag: the release notes link the setup");
        return 1;
    }

    var tag = versionSuffix;
    var properties = XDocument.Load(Path.Combine(repository, "Directory.Build.props"));
    var versionPrefix = properties.Descendants("VersionPrefix").Single().Value;
    var match = Regex.Match(tag, $@"^v{Regex.Escape(versionPrefix)}(-(?<suffix>beta\.[1-9][0-9]*))?\z");
    if (!match.Success)
    {
        Console.Error.WriteLine($"The tag {tag} does not fit VersionPrefix: v{versionPrefix} or v{versionPrefix}-beta.<number> expected");
        return 1;
    }

    versionSuffix = match.Groups["suffix"].Value;
    var releaseVersion = tag[1..];

    // direct links, because GitHub lists the files only below the text, together with the source code
    var downloads = $"{properties.Descendants("PackageProjectUrl").Single().Value}/releases/download/{tag}";
    var setup = $"{downloads}/{GetSetupName(releaseVersion)}";
    var windows = $"{downloads}/{GetPackageName(releaseVersion, "win-x64")}";
    var linux = $"{downloads}/{GetPackageName(releaseVersion, "linux-x64")}";
    releaseNotes = $"## Deutsch\n\n**Herunterladen:** [Windows (Setup)]({setup}) · [Windows (portabel)]({windows}) · [Linux (portabel)]({linux})\n\n{ReadChangelogEntry("CHANGELOG.de.md", releaseVersion)}\n\n"
        + $"## English\n\n**Download:** [Windows (setup)]({setup}) · [Windows (portable)]({windows}) · [Linux (portable)]({linux})\n\n{ReadChangelogEntry("CHANGELOG.md", releaseVersion)}\n";
}

// fourth part of the version number the setup compares: a final version is newer than its betas
var setupRevision = versionSuffix.Length == 0 ? "65535" : Regex.Match(versionSuffix, @"^beta\.([1-9][0-9]{0,3})\z").Groups[1].Value;
if (setupRevision.Length == 0)
{
    Console.Error.WriteLine($"The version suffix {versionSuffix} is not beta.<number>");
    return 1;
}

Run("dotnet", "test", "NinePins.slnx", "-c", "Release", "--artifacts-path", artifacts);

// nothing of an earlier run gets into the package
if (Directory.Exists(packageDirectory))
{
    Directory.Delete(packageDirectory, recursive: true);
}

Run(
    "dotnet", "publish", "src/NinePins.Desktop", "-c", "Release", "-r", platform, "--self-contained",
    "--artifacts-path", artifacts, "-o", appDirectory,
    $"-p:VersionSuffix={versionSuffix}", $"-p:PackageRoot={packageRoot}/");

var productVersion = FileVersionInfo.GetVersionInfo(Path.Combine(appDirectory, "NinePins.Desktop.dll")).ProductVersion!;
var version = productVersion.Split('+')[0];

File.Copy(Path.Combine(engDirectory, "portable.txt"), Path.Combine(packageDirectory, "portable.txt"));
File.Copy(Path.Combine(repository, "LICENSE.txt"), Path.Combine(appDirectory, "LICENSE.txt"));
File.WriteAllText(Path.Combine(appDirectory, "THIRD-PARTY-NOTICES.txt"), CreateNotices());

var packageName = GetPackageName(version, platform);
var package = Path.Combine(packageRoot, packageName);
List<string> packageNames = [packageName];
File.Delete(package);
if (platform == "win-x64")
{
    ZipFile.CreateFromDirectory(packageDirectory, package, CompressionLevel.SmallestSize, includeBaseDirectory: true);

    if (setupCompiler is not null)
    {
        var setupName = GetSetupName(version);
        Run(
            setupCompiler, "/Qp", $"/DVersion={version}", $"/DVersionNumber={version.Split('-')[0]}.{setupRevision}", $"/DAppDirectory={appDirectory}",
            $"/O{packageRoot}", $"/F{Path.GetFileNameWithoutExtension(setupName)}", Path.Combine(engDirectory, "Setup.iss"));
        packageNames.Add(setupName);
    }
}
else
{
    CreateTarGz(package);
}

// one platform at a time: the checksums are those of all packages of this version, whichever was built last
using var releaseLock = new Mutex(initiallyOwned: false, "NinePins.Release");
releaseLock.WaitOne();
foreach (var name in packageNames)
{
    File.Move(Path.Combine(packageRoot, name), Path.Combine(releaseDirectory, name), overwrite: true);
}

var checksums = new[] { GetPackageName(version, "linux-x64"), GetPackageName(version, "win-x64"), GetSetupName(version) }
    .Select(name => Path.Combine(releaseDirectory, name))
    .Where(File.Exists)
    .Select(file => $"{Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)))}  {Path.GetFileName(file)}\n");
File.WriteAllText(Path.Combine(releaseDirectory, "SHA256SUMS.txt"), string.Concat(checksums));
if (releaseNotes is not null)
{
    File.WriteAllText(Path.Combine(releaseDirectory, "RELEASE-NOTES.md"), releaseNotes);
}

releaseLock.ReleaseMutex();

Console.WriteLine($"Created {string.Join(" and ", packageNames)} in {releaseDirectory} ({productVersion})");
return 0;

string GetPackageName(string packageVersion, string target) => $"NinePins-{packageVersion}-{target}-portable{(target == "win-x64" ? ".zip" : ".tar.gz")}";

string GetSetupName(string packageVersion) => $"NinePins-{packageVersion}-win-x64-setup.exe";

// Inno Setup does not add itself to the PATH; installed for the current account or for the whole PC
string FindSetupCompiler()
{
    var programFolders = new[]
    {
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Inno Setup 6"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Inno Setup 6"),
    };
    return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
        .Concat(programFolders)
        .Select(folder => Path.Combine(folder, "ISCC.exe"))
        .FirstOrDefault(File.Exists)
        ?? throw new InvalidOperationException("Inno Setup 6 not found: winget install JRSoftware.InnoSetup");
}

// text below the heading "## <version> – <date>"
string ReadChangelogEntry(string fileName, string releaseVersion)
{
    var lines = File.ReadLines(Path.Combine(repository, fileName))
        .SkipWhile(line => !line.StartsWith($"## {releaseVersion} – ", StringComparison.Ordinal))
        .Skip(1)
        .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal));
    var entry = string.Join('\n', lines).Trim();
    return entry.Length > 0 ? entry : throw new InvalidOperationException($"{fileName} has no entry for {releaseVersion}");
}

void Run(string program, params string[] arguments)
{
    Console.WriteLine($"> {program} {string.Join(' ', arguments)}");
    using var process = Process.Start(new ProcessStartInfo(program, arguments) { WorkingDirectory = repository })!;
    process.WaitForExit();
    if (process.ExitCode != 0)
    {
        throw new InvalidOperationException($"{program} {arguments[0]} failed with exit code {process.ExitCode}");
    }
}

// written entry by entry, because Windows has no executable permission to copy
void CreateTarGz(string archive)
{
    const UnixFileMode Normal = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead;
    const UnixFileMode Executable = Normal | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;
    string[] executables = ["NinePins/NinePins", "NinePins/app/NinePins.Desktop", "NinePins/app/createdump"];

    using var gzip = new GZipStream(File.Create(archive), CompressionLevel.SmallestSize);
    using var tar = new TarWriter(gzip);
    foreach (var file in Directory.GetFiles(packageDirectory, "*", SearchOption.AllDirectories))
    {
        var name = Path.GetRelativePath(packageRoot, file).Replace('\\', '/');
        using var content = File.OpenRead(file);
        tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
        {
            Mode = executables.Contains(name) ? Executable : Normal,
            DataStream = content,
        });
    }
}

// a missing source throws, so there is no package without complete notices
string CreateNotices()
{
    var licenses = Path.Combine(repository, "src", "NinePins.Desktop", "Assets", "ThirdPartyLicenses");
    var runtimeConfig = JsonNode.Parse(File.ReadAllText(Path.Combine(appDirectory, "NinePins.Desktop.runtimeconfig.json")))!;
    var runtimeVersion = (string)runtimeConfig["runtimeOptions"]!["includedFrameworks"]![0]!["version"]!;
    var components = JsonNode.Parse(File.ReadAllText(Path.Combine(licenses, "ThirdPartyComponents.json")))!.AsArray()
        .Select(component => (
            Name: (string)component!["name"]!,
            Version: (string)component["kind"]! == "Runtime" ? runtimeVersion : (string)component["version"]!,
            License: (string)component["license"]!,
            Url: (string)component["url"]!,
            LicenseFile: (string)component["licenseFile"]!))
        .ToList();

    var notices = new StringBuilder();
    notices.Append($"NinePins {version}\n\n{ReadText(Path.Combine(repository, "LICENSE.txt"))}\n");

    AppendTitle("Third-party components");
    notices.Append("NinePins contains these components. They keep their own licenses; the license texts follow below.\n\n");
    foreach (var component in components)
    {
        notices.Append($"- {component.Name} {component.Version}, {component.License}\n  {component.Url}\n");
    }

    AppendTitle("LGPL libraries");
    notices.Append("These libraries are included unmodified, each as a separate DLL in the folder of this file. You\n"
        + "may replace them with your own version. Their source code:\n\n");
    foreach (var component in components.Where(component => component.License.StartsWith("LGPL", StringComparison.Ordinal)))
    {
        notices.Append($"- {component.Name} {component.Version}\n  {string.Format(lgplSources[component.Name], component.Version)}\n");
    }

    foreach (var license in components.GroupBy(component => component.LicenseFile))
    {
        AppendTitle($"License of {string.Join(", ", license.Select(component => component.Name))}");
        notices.Append(ReadText(Path.Combine(licenses, license.Key)));
    }

    foreach (var file in new[] { "LICENSE.TXT", "THIRD-PARTY-NOTICES.TXT" })
    {
        AppendTitle($".NET runtime {runtimeVersion}: {file}");
        notices.Append(ReadText(Path.Combine(packageRoot, "dotnet-runtime", file)));
    }

    return notices.ToString();

    void AppendTitle(string title) => notices.Append($"\n{new string('=', 100)}\n{title}\n{new string('=', 100)}\n\n");
}

static string ReadText(string file) => File.ReadAllText(file).ReplaceLineEndings("\n").TrimEnd() + "\n";
