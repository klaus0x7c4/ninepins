using NinePins.Contracts.Validation;

namespace NinePins.Desktop.I18n;

/// <summary>
/// texts of violated domain rules (ADR-0011): key "ValidationError.&lt;code&gt;" with the arguments of
/// the exception, e.g. the maximum length
/// </summary>
public static class ValidationTexts
{
    public static ILocalizable ToLocalizable(this DomainValidationException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return new Localized($"{nameof(ValidationError)}.{exception.Error}", [.. exception.Arguments]);
    }

    /// <summary>
    /// the text of <paramref name="error"/>, for a rule checked by the form itself, e.g. a required date
    /// </summary>
    public static ILocalizable ToLocalizable(this ValidationError error, params object?[] args) =>
        new Localized($"{nameof(ValidationError)}.{error}", args);

    /// <summary>
    /// runs <paramref name="assign"/>, typically a property setter of an entity, and returns the text of
    /// the violated rule
    /// </summary>
    /// <returns>null if no rule is violated</returns>
    public static ILocalizable? Check(Action assign)
    {
        ArgumentNullException.ThrowIfNull(assign);

        try
        {
            assign();
            return null;
        }
        catch (DomainValidationException exception)
        {
            return exception.ToLocalizable();
        }
    }
}
