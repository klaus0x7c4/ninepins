using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// club; teams and players belong to a club (Q43, Q45)
/// </summary>
public class Club : Entity
{
    public const int MaxNameLength = 80;

    private string _name = string.Empty;
    // always set by the public constructor; the protected one is only used by NHibernate, which sets it
    private Association _association = null!;

    /// <exception cref="DomainValidationException">see <see cref="Name"/></exception>
    public Club(string name, Association association)
    {
        Name = name;
        Association = association;
    }

    protected Club()
    {
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    public virtual Association Association
    {
        get => _association;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            _association = value;
        }
    }

    public virtual Image? Logo { get; set; }
}
