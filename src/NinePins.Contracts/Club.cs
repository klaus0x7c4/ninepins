using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// club; teams and players belong to a club (Q43, Q45); the association depends on the league a team
/// plays in, not on the club (Q82)
/// </summary>
public class Club : ArchivableEntity
{
    public const int MaxNameLength = 80;

    private string _name = string.Empty;

    /// <exception cref="DomainValidationException">see <see cref="Name"/></exception>
    public Club(string name)
    {
        Name = name;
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

    public virtual Image? Logo { get; set; }
}
