namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// a library or font shipped with the app, shown on the about page (ADR-0018)
/// </summary>
/// <param name="Name">e.g. "Avalonia UI"</param>
/// <param name="Version">version shown on the about page</param>
/// <param name="License">SPDX identifier, e.g. "MIT"</param>
/// <param name="Url">project page</param>
/// <param name="LicenseFile">file name in ThirdPartyLicenses/ with the full license text</param>
/// <param name="Packages">the NuGet packages of the component as "Id/Version" (as in project.assets.json);
/// empty for fonts</param>
public sealed record ThirdPartyComponent(
    string Name,
    ThirdPartyComponentKind Kind,
    string Version,
    string License,
    Uri Url,
    string LicenseFile,
    IReadOnlyList<string> Packages);
