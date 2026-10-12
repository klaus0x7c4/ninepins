namespace NinePins.NHib;

/// <summary>
/// the database contains migrations this version of the app does not know, usually because it was
/// upgraded by a newer version; the app must not work with a schema it was not built for
/// </summary>
public sealed class UnknownSchemaVersionException : Exception
{
    public UnknownSchemaVersionException(IReadOnlyList<long> unknownVersions)
        : base($"The database contains migrations unknown to this version of the app: {string.Join(", ", unknownVersions)}")
    {
        UnknownVersions = unknownVersions;
    }

    /// <summary>
    /// applied migrations missing in this version of the app
    /// </summary>
    public IReadOnlyList<long> UnknownVersions { get; }
}
