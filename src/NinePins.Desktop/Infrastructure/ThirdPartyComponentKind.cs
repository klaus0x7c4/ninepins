namespace NinePins.Desktop.Infrastructure;

/// <summary>
/// kind of a <see cref="ThirdPartyComponent"/>; shown localized
/// </summary>
public enum ThirdPartyComponentKind
{
    Library,
    Font,

    /// <summary>
    /// the .NET runtime, part of the self-contained packages (ADR-0025)
    /// </summary>
    Runtime,
}
