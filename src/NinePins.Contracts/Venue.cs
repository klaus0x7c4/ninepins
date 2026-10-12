using NinePins.Contracts.Validation;

namespace NinePins.Contracts;

/// <summary>
/// bowling alley of this installation (*Bahnanlage*); entered once and copied into every match report
/// as defaults, which can be overridden per report (Q13, Q34, Q42)
/// </summary>
public class Venue : Entity
{
    public const int MaxNameLength = 80;
    public const int MaxTownLength = 80;
    public const int MaxPinMaterialLength = 80;

    private string _name = string.Empty;
    private string _town = string.Empty;
    private string? _pinMaterial;
    private LaneClassification? _laneClassification;
    private LaneSurface? _laneSurface;

    /// <exception cref="DomainValidationException">see <see cref="Name"/>, <see cref="Town"/></exception>
    public Venue(string name, string town)
    {
        Name = name;
        Town = town;
    }

    protected Venue()
    {
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.NameRequired"/>,
    /// <see cref="ValidationError.NameTooLong"/></exception>
    public virtual string Name
    {
        get => _name;
        set => _name = Guard.RequiredText(value, MaxNameLength, ValidationError.NameRequired, ValidationError.NameTooLong);
    }

    /// <exception cref="DomainValidationException"><see cref="ValidationError.TownRequired"/>,
    /// <see cref="ValidationError.TownTooLong"/></exception>
    public virtual string Town
    {
        get => _town;
        set => _town = Guard.RequiredText(value, MaxTownLength, ValidationError.TownRequired, ValidationError.TownTooLong);
    }

    /// <summary>
    /// expiry date of the lane certification (*Bahnabnahme*); null: unknown
    /// </summary>
    public virtual DateOnly? LaneCertificationValidUntil { get; set; }

    public virtual LaneClassification? LaneClassification
    {
        get => _laneClassification;
        set => _laneClassification = Guard.Defined(value, nameof(LaneClassification));
    }

    public virtual LaneSurface? LaneSurface
    {
        get => _laneSurface;
        set => _laneSurface = Guard.Defined(value, nameof(LaneSurface));
    }

    /// <summary>
    /// e.g. "Syndur Top"
    /// </summary>
    /// <exception cref="DomainValidationException"><see cref="ValidationError.PinMaterialTooLong"/></exception>
    public virtual string? PinMaterial
    {
        get => _pinMaterial;
        set => _pinMaterial = Guard.OptionalText(value, MaxPinMaterialLength, ValidationError.PinMaterialTooLong);
    }

    /// <summary>
    /// whether the lane certification has expired on <paramref name="date"/>; false if the expiry date
    /// is unknown
    /// </summary>
    public virtual bool IsLaneCertificationExpired(DateOnly date)
    {
        return date > LaneCertificationValidUntil;
    }
}
