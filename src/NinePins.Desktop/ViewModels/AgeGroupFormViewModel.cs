using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form of an age group: name, gender, age range on the reference date of the season (Q29) and an optional
/// validity period (Q48). The input is checked by the rules of <see cref="AgeGroup"/> itself (ADR-0011); the
/// overlap with other age groups is checked when saving (<see cref="ShowOverlap"/>).
/// </summary>
public sealed partial class AgeGroupFormViewModel : ViewModelBase, IMasterDataForm
{
    /// <summary>
    /// highest age that can be entered
    /// </summary>
    public const int MaxAge = 120;

    /// <summary>
    /// <see cref="MaxAge"/> for the number box, which works with decimal
    /// </summary>
    public static decimal MaxAgeValue => MaxAge;

    private static readonly ILocalizable NewTitle = new Localized("AgeGroupForm.New");
    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");

    private FormValues? _loaded;

    public static int MaxNameLength => AgeGroup.MaxNameLength;

    public static IReadOnlyList<Choice<Gender>> Genders => Choice<Gender>.Values;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? Name { get; set; }

    /// <summary>
    /// null until chosen for a new age group
    /// </summary>
    [ObservableProperty]
    public partial Choice<Gender>? Gender { get; set; }

    /// <summary>
    /// decimal, because the number box works with decimal; null: no lower limit
    /// </summary>
    [ObservableProperty]
    public partial decimal? MinimumAge { get; set; }

    /// <summary>
    /// null: no upper limit
    /// </summary>
    [ObservableProperty]
    public partial decimal? MaximumAge { get; set; }

    /// <summary>
    /// DateTime, because the date picker works with DateTime; null: no limit
    /// </summary>
    [ObservableProperty]
    public partial DateTime? ValidFrom { get; set; }

    /// <summary>
    /// null: no limit
    /// </summary>
    [ObservableProperty]
    public partial DateTime? ValidUntil { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GenderError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? AgeRangeError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? ValidityError { get; private set; }

    /// <summary>
    /// header of the form: the name, "New age group" while none is entered
    /// </summary>
    public ILocalizable Heading => string.IsNullOrWhiteSpace(Name) ? NewTitle : new NotLocalized(Name.Trim());

    /// <summary>
    /// below the header: the hint that a new entry is saved when it is left
    /// </summary>
    public ILocalizable? SubHeading => IsNew ? NewSubtitle : null;

    public bool HasChanges => CurrentValues() != _loaded;

    /// <summary>
    /// shows <paramref name="ageGroup"/>; null: a new age group, which counts as unchanged until something is
    /// entered
    /// </summary>
    public void Load(AgeGroup? ageGroup)
    {
        Name = ageGroup?.Name;
        Gender = ageGroup is null ? null : Choice<Gender>.For(ageGroup.Gender);
        MinimumAge = ageGroup?.MinimumAge;
        MaximumAge = ageGroup?.MaximumAge;
        ValidFrom = ageGroup?.ValidFrom?.ToDateTime(TimeOnly.MinValue);
        ValidUntil = ageGroup?.ValidUntil?.ToDateTime(TimeOnly.MinValue);
        IsNew = ageGroup is null;
        NameError = null;
        GenderError = null;
        AgeRangeError = null;
        ValidityError = null;
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="AgeGroup"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // an age group only for checking the input; its constructor values are valid placeholders
        var probe = new AgeGroup("-", Contracts.Gender.Female, null, null);
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        GenderError = Gender is null ? ValidationError.AgeGroupGenderRequired.ToLocalizable() : null;
        AgeRangeError = ValidationTexts.Check(() => probe.SetAgeRange(ToAge(MinimumAge), ToAge(MaximumAge)));
        ValidityError = ValidationTexts.Check(() => probe.SetValidity(ToDate(ValidFrom), ToDate(ValidUntil)));
        return new[] { NameError, GenderError, AgeRangeError, ValidityError }.OfType<ILocalizable>().ToList();
    }

    /// <summary>
    /// shows at the age range that the age group overlaps with another one
    /// </summary>
    public void ShowOverlap(ILocalizable error) => AgeRangeError = error;

    /// <summary>
    /// a new age group with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    public AgeGroup CreateAgeGroup()
    {
        var ageGroup = new AgeGroup(Name!, Gender!.RequiredValue, ToAge(MinimumAge), ToAge(MaximumAge));
        ApplyTo(ageGroup);
        return ageGroup;
    }

    /// <summary>
    /// copies the input into <paramref name="ageGroup"/>; <see cref="Validate"/> must have succeeded
    /// </summary>
    public void ApplyTo(AgeGroup ageGroup)
    {
        ArgumentNullException.ThrowIfNull(ageGroup);

        ageGroup.Name = Name!;
        ageGroup.Gender = Gender!.RequiredValue;
        ageGroup.SetAgeRange(ToAge(MinimumAge), ToAge(MaximumAge));
        ageGroup.SetValidity(ToDate(ValidFrom), ToDate(ValidUntil));
    }

    /// <summary>
    /// marks the current input as saved
    /// </summary>
    public void AcceptChanges()
    {
        IsNew = false;
        _loaded = CurrentValues();
    }

    partial void OnNameChanged(string? value) => NameError = null;

    partial void OnGenderChanged(Choice<Gender>? value) => GenderError = null;

    partial void OnMinimumAgeChanged(decimal? value) => AgeRangeError = null;

    partial void OnMaximumAgeChanged(decimal? value) => AgeRangeError = null;

    partial void OnValidFromChanged(DateTime? value) => ValidityError = null;

    partial void OnValidUntilChanged(DateTime? value) => ValidityError = null;

    /// <summary>
    /// the number box allows whole numbers only; rounding only guards against a pasted fraction
    /// </summary>
    private static int? ToAge(decimal? age) => age is { } value ? (int)Math.Round(value) : null;

    private static DateOnly? ToDate(DateTime? date) => date is { } value ? DateOnly.FromDateTime(value) : null;

    /// <summary>
    /// the name is compared trimmed, as the entity stores it; ages as whole numbers, dates without time
    /// </summary>
    private FormValues CurrentValues() => new(
        string.IsNullOrWhiteSpace(Name) ? null : Name.Trim(),
        Gender?.Value,
        ToAge(MinimumAge),
        ToAge(MaximumAge),
        ToDate(ValidFrom),
        ToDate(ValidUntil));

    private sealed record FormValues(
        string? Name,
        Gender? Gender,
        int? MinimumAge,
        int? MaximumAge,
        DateOnly? ValidFrom,
        DateOnly? ValidUntil);
}
