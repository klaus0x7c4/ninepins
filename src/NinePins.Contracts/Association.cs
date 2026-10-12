using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// (state) association a club belongs to, e.g. TKV (Thüringer Kegelverband)
/// </summary>
public class Association : Entity
{
    public const int MaxNameLength = 80;
    public const int MaxAbbreviationLength = 10;

    private string _name = string.Empty;
    private string? _abbreviation;

    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="Abbreviation"/></exception>
    public Association(string name, string? abbreviation = null)
    {
        Name = name;
        Abbreviation = abbreviation;
    }

    protected Association()
    {
    }

    /// <summary>
    /// full name, e.g. "Thüringer Kegelverband"
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    /// <summary>
    /// optional short name used in the report header, e.g. "TKV"
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.AbbreviationTooLong"/></exception>
    public virtual string? Abbreviation
    {
        get => _abbreviation;
        set => _abbreviation = Guard.OptionalText(value, MaxAbbreviationLength, ValidationError.AbbreviationTooLong);
    }
}
