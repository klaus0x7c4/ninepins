using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form of a season: name and period (Q37); the last day is the reference date of the age groups (Q29).
/// The input is checked by the rules of <see cref="Season"/> itself (ADR-0011).
/// </summary>
public sealed partial class SeasonFormViewModel : ViewModelBase, IMasterDataForm
{
    private static readonly ILocalizable NewTitle = new Localized("SeasonForm.New");
    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");

    private FormValues? _loaded;

    public static int MaxNameLength => Season.MaxNameLength;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? Name { get; set; }

    /// <summary>
    /// first day; DateTime, because the date picker works with DateTime – only the date is used
    /// </summary>
    [ObservableProperty]
    public partial DateTime? StartDate { get; set; }

    /// <summary>
    /// last day, the reference date of the age groups
    /// </summary>
    [ObservableProperty]
    public partial DateTime? EndDate { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? StartDateError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? EndDateError { get; private set; }

    /// <summary>
    /// header of the form: the name, "New season" while none is entered
    /// </summary>
    public ILocalizable Heading => string.IsNullOrWhiteSpace(Name) ? NewTitle : new NotLocalized(Name.Trim());

    /// <summary>
    /// below the header: the hint that a new entry is saved when it is left
    /// </summary>
    public ILocalizable? SubHeading => IsNew ? NewSubtitle : null;

    public bool HasChanges => CurrentValues() != _loaded;

    /// <summary>
    /// shows <paramref name="season"/>
    /// </summary>
    public void Load(Season season)
    {
        ArgumentNullException.ThrowIfNull(season);

        Show(season.Name, season.StartDate, season.EndDate);
        IsNew = false;
        _loaded = CurrentValues();
    }

    /// <summary>
    /// shows a new season filled with <paramref name="suggestion"/>, e.g. the next sports year; unlike an
    /// empty new entry, the suggestion counts as input and is saved when the form is left (it can be
    /// discarded with *Discard*)
    /// </summary>
    /// <param name="suggestion">null: an empty form</param>
    public void LoadNew(Season? suggestion)
    {
        Show(suggestion?.Name, suggestion?.StartDate, suggestion?.EndDate);
        IsNew = true;
        _loaded = new FormValues(null, null, null);
    }

    /// <summary>
    /// checks the input with the rules of <see cref="Season"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // a season only for checking the input; its constructor values are valid placeholders
        var probe = Season.CreateSportsYear(Season.MinSportsYear);
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        StartDateError = StartDate is null ? ValidationError.SeasonStartRequired.ToLocalizable() : null;
        EndDateError = EndDate is null ? ValidationError.SeasonEndRequired.ToLocalizable() : null;
        if (StartDate is { } start && EndDate is { } end)
        {
            // an end before the start is shown at the end date, the field to correct
            EndDateError = ValidationTexts.Check(() => probe.SetPeriod(DateOnly.FromDateTime(start), DateOnly.FromDateTime(end)));
        }

        return new[] { NameError, StartDateError, EndDateError }.OfType<ILocalizable>().ToList();
    }

    /// <summary>
    /// a new season with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    public Season CreateSeason()
    {
        return new Season(Name!, DateOnly.FromDateTime(StartDate!.Value), DateOnly.FromDateTime(EndDate!.Value));
    }

    /// <summary>
    /// copies the input into <paramref name="season"/>; <see cref="Validate"/> must have succeeded
    /// </summary>
    public void ApplyTo(Season season)
    {
        ArgumentNullException.ThrowIfNull(season);

        season.Name = Name!;
        season.SetPeriod(DateOnly.FromDateTime(StartDate!.Value), DateOnly.FromDateTime(EndDate!.Value));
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

    partial void OnStartDateChanged(DateTime? value) => StartDateError = null;

    partial void OnEndDateChanged(DateTime? value) => EndDateError = null;

    private void Show(string? name, DateOnly? startDate, DateOnly? endDate)
    {
        Name = name;
        StartDate = startDate?.ToDateTime(TimeOnly.MinValue);
        EndDate = endDate?.ToDateTime(TimeOnly.MinValue);
        NameError = null;
        StartDateError = null;
        EndDateError = null;
    }

    /// <summary>
    /// the name is compared trimmed, as the entity stores it; the dates without time
    /// </summary>
    private FormValues CurrentValues() => new(
        string.IsNullOrWhiteSpace(Name) ? null : Name.Trim(),
        StartDate?.Date,
        EndDate?.Date);

    private sealed record FormValues(string? Name, DateTime? StartDate, DateTime? EndDate);
}
