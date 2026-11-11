using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form for the venue of this installation, used in the settings and the first-time setup (ADR-0016);
/// the input is checked by the rules of <see cref="Venue"/> itself (ADR-0011)
/// </summary>
public sealed partial class VenueFormViewModel : ViewModelBase
{
    /// <summary>
    /// preset for a new venue; most bowling alleys have 4 lanes
    /// </summary>
    public const int DefaultLaneCount = 4;

    private FormValues _loaded = FormValues.New;

    public VenueFormViewModel()
    {
        Load(null);
    }

    public static IReadOnlyList<Choice<LaneSurface>> LaneSurfaces => Choice<LaneSurface>.All;

    public static IReadOnlyList<Choice<LaneClassification>> LaneClassifications => Choice<LaneClassification>.All;

    public static int MaxNameLength => Venue.MaxNameLength;

    public static int MaxTownLength => Venue.MaxTownLength;

    public static int MaxPinMaterialLength => Venue.MaxPinMaterialLength;

    [ObservableProperty]
    public partial string? Name { get; set; }

    [ObservableProperty]
    public partial string? Town { get; set; }

    /// <summary>
    /// decimal, because the NumericUpDown control works with decimals
    /// </summary>
    [ObservableProperty]
    public partial decimal? LaneCount { get; set; }

    [ObservableProperty]
    public partial Choice<LaneSurface> LaneSurface { get; set; }

    [ObservableProperty]
    public partial Choice<LaneClassification> LaneClassification { get; set; }

    /// <summary>
    /// DateTime, because the date picker works with DateTime; only the date is used
    /// </summary>
    [ObservableProperty]
    public partial DateTime? LaneCertificationValidUntil { get; set; }

    [ObservableProperty]
    public partial string? PinMaterial { get; set; }

    // errors of the last Validate call, shown below the fields; cleared when the field is changed

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? TownError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? LaneCountError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? PinMaterialError { get; private set; }

    /// <summary>
    /// whether the input differs from the venue loaded last
    /// </summary>
    public bool HasChanges => CurrentValues() != _loaded;

    /// <summary>
    /// whether nothing is entered apart from the presets of a new venue (no venue is created from it)
    /// </summary>
    public bool IsEmpty => CurrentValues() == FormValues.New;

    /// <summary>
    /// shows <paramref name="venue"/> (null: a new venue with the presets) and clears the errors
    /// </summary>
    public void Load(Venue? venue)
    {
        Name = venue?.Name;
        Town = venue?.Town;
        LaneCount = venue is null ? DefaultLaneCount : venue.LaneCount;
        LaneSurface = Choice<LaneSurface>.For(venue?.LaneSurface);
        LaneClassification = Choice<LaneClassification>.For(venue?.LaneClassification);
        LaneCertificationValidUntil = venue?.LaneCertificationValidUntil?.ToDateTime(TimeOnly.MinValue);
        PinMaterial = venue?.PinMaterial;
        ClearErrors();
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="Venue"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // a venue only for checking the input; its constructor values are valid placeholders
        var probe = new Venue("-", "-");
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        TownError = ValidationTexts.Check(() => probe.Town = Town!);
        LaneCountError = ValidationTexts.Check(() => probe.LaneCount = ToLaneCount(LaneCount));
        PinMaterialError = ValidationTexts.Check(() => probe.PinMaterial = PinMaterial);

        return new[] { NameError, TownError, LaneCountError, PinMaterialError }.OfType<ILocalizable>().ToList();
    }

    /// <summary>
    /// a new venue with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <exception cref="DomainValidationException">the input is invalid</exception>
    public Venue CreateVenue()
    {
        var venue = new Venue(Name!, Town!);
        ApplyTo(venue);
        return venue;
    }

    /// <summary>
    /// copies the input into <paramref name="venue"/>; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <exception cref="DomainValidationException">the input is invalid</exception>
    public void ApplyTo(Venue venue)
    {
        ArgumentNullException.ThrowIfNull(venue);

        venue.Name = Name!;
        venue.Town = Town!;
        venue.LaneCount = ToLaneCount(LaneCount);
        venue.LaneSurface = LaneSurface.Value;
        venue.LaneClassification = LaneClassification.Value;
        venue.LaneCertificationValidUntil = LaneCertificationValidUntil is { } date ? DateOnly.FromDateTime(date) : null;
        venue.PinMaterial = PinMaterial;
    }

    /// <summary>
    /// marks the current input as saved, e.g. after it was stored
    /// </summary>
    public void AcceptChanges() => _loaded = CurrentValues();

    partial void OnNameChanged(string? value) => NameError = null;

    partial void OnTownChanged(string? value) => TownError = null;

    partial void OnLaneCountChanged(decimal? value) => LaneCountError = null;

    partial void OnPinMaterialChanged(string? value) => PinMaterialError = null;

    private static int? ToLaneCount(decimal? value) => value is { } count ? (int)decimal.Round(count) : null;

    private void ClearErrors()
    {
        NameError = null;
        TownError = null;
        LaneCountError = null;
        PinMaterialError = null;
    }

    /// <summary>
    /// texts are compared trimmed and with empty as null, as the entity stores them
    /// </summary>
    private FormValues CurrentValues() => new(
        Normalize(Name),
        Normalize(Town),
        ToLaneCount(LaneCount),
        LaneSurface.Value,
        LaneClassification.Value,
        LaneCertificationValidUntil?.Date,
        Normalize(PinMaterial));

    private static string? Normalize(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private sealed record FormValues(
        string? Name,
        string? Town,
        int? LaneCount,
        LaneSurface? LaneSurface,
        LaneClassification? LaneClassification,
        DateTime? LaneCertificationValidUntil,
        string? PinMaterial)
    {
        /// <summary>
        /// a new venue: only the presets
        /// </summary>
        public static FormValues New { get; } = new(null, null, DefaultLaneCount, null, null, null, null);
    }
}
