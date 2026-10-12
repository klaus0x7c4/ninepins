namespace NinePins.Contracts.Validation;

/// <summary>
/// a domain rule is violated, e.g. a required name is missing; entities throw it instead of accepting
/// an invalid state (ADR-0011)
/// </summary>
/// <remarks>
/// the message is English and meant for log files; the UI shows the localized text of
/// <see cref="Error"/> instead. Arguments must not contain personal data.
/// </remarks>
public sealed class DomainValidationException : Exception
{
    public DomainValidationException(ValidationError error, params object[]? arguments)
        : base(CreateMessage(error, arguments ?? []))
    {
        Error = error;
        Arguments = arguments ?? [];
    }

    public ValidationError Error { get; }

    /// <summary>
    /// format arguments of the localized text, documented at the <see cref="ValidationError"/> values
    /// </summary>
    public IReadOnlyList<object> Arguments { get; }

    private static string CreateMessage(ValidationError error, object[] arguments)
    {
        return arguments.Length == 0
            ? $"Domain validation failed: {error}"
            : $"Domain validation failed: {error} ({string.Join(", ", arguments)})";
    }
}
