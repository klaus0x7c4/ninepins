using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NHibernate.Linq;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// first-time setup, shown instead of the start page as long as no venue is stored (ADR-0016): step 1
/// the venue, step 2 the first association with the default checklist (Q81); finishing also creates the
/// current season and the league "Freundschaftsspiel" of that association (Q82). Everything is stored
/// together when the setup is finished, an interrupted setup starts again on the next app start
/// </summary>
public sealed partial class SetupViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("SetupView.Title");
    private static readonly ILocalizable CannotFinishTitle = new Localized("SetupView.CannotFinish");

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly NavigationService _navigation;
    private readonly Func<StartViewModel> _startPage;
    private readonly TimeProvider _time;
    private readonly ILogger<SetupViewModel> _log;

    public SetupViewModel(
        Database database,
        IDialogService dialogs,
        NavigationService navigation,
        Func<StartViewModel> startPage,
        TimeProvider time,
        ILogger<SetupViewModel> log)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(startPage);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(log);

        _database = database;
        _dialogs = dialogs;
        _navigation = navigation;
        _startPage = startPage;
        _time = time;
        _log = log;
    }

    public override ILocalizable Title => PageTitle;

    public override bool ShowsLanguageSelection => true;

    /// <summary>
    /// the checklist the new association starts with, shown as a preview (always German, Q76)
    /// </summary>
    public static IReadOnlyList<string> ChecklistItems => DefaultChecklist.ItemTexts;

    public static int MaxAssociationNameLength => Association.MaxNameLength;

    public static int MaxAssociationAbbreviationLength => Association.MaxAbbreviationLength;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVenueStep), nameof(IsAssociationStep))]
    public partial SetupStep Step { get; private set; }

    public bool IsVenueStep => Step == SetupStep.Venue;

    public bool IsAssociationStep => Step == SetupStep.Association;

    /// <summary>
    /// step 1: the venue of this installation
    /// </summary>
    public VenueFormViewModel Venue { get; } = new();

    [ObservableProperty]
    public partial string? AssociationName { get; set; }

    [ObservableProperty]
    public partial string? AssociationAbbreviation { get; set; }

    [ObservableProperty]
    public partial ILocalizable? AssociationNameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? AssociationAbbreviationError { get; private set; }

    /// <summary>
    /// goes to step 2 if the venue is valid; otherwise the errors are shown at the fields
    /// </summary>
    [RelayCommand]
    private void Next()
    {
        if (Venue.Validate().Count == 0)
        {
            Step = SetupStep.Association;
        }
    }

    [RelayCommand]
    private void Previous() => Step = SetupStep.Venue;

    /// <summary>
    /// stores the venue and the association with the default checklist in one transaction and shows the
    /// start page
    /// </summary>
    [RelayCommand]
    private async Task FinishAsync()
    {
        if (!ValidateAssociation())
        {
            return;
        }
        if (Venue.Validate().Count > 0)
        {
            Step = SetupStep.Venue;
            return;
        }

        try
        {
            Save();
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Setup not finished: {Error}", exception.Error);
            await _dialogs.ShowAsync(new MessageBoxViewModel(
                MessageBoxKind.Warning, CannotFinishTitle, exception.ToLocalizable(), [MessageBoxButton.Ok()]));

            // set up meanwhile, e.g. by a second instance of the app: nothing left to set up
            if (exception.Error != ValidationError.VenueAlreadyExists)
            {
                return;
            }
        }

        _navigation.Start(_startPage());
    }

    partial void OnAssociationNameChanged(string? value) => AssociationNameError = null;

    partial void OnAssociationAbbreviationChanged(string? value) => AssociationAbbreviationError = null;

    /// <summary>
    /// checks the input with the rules of <see cref="Association"/> and shows the errors at the fields
    /// </summary>
    private bool ValidateAssociation()
    {
        // an association only for checking the input; its constructor value is a valid placeholder
        var probe = new Association("-");
        AssociationNameError = ValidationTexts.Check(() => probe.Name = AssociationName!);
        AssociationAbbreviationError = ValidationTexts.Check(() => probe.Abbreviation = AssociationAbbreviation);
        return AssociationNameError is null && AssociationAbbreviationError is null;
    }

    private void Save()
    {
        using var session = _database.OpenSession();
        using var transaction = session.BeginTransaction();

        session.Save(Venue.CreateVenue());
        var association = new Association(AssociationName!, AssociationAbbreviation);
        DefaultChecklist.AddTo(association);
        session.Save(association);

        // a stored season containing today is used, otherwise the current sports year is created
        var today = _time.GetLocalToday();
        var season = Season.FindContaining(session.Query<Season>().ToList(), today)
            ?? Season.CreateSportsYearContaining(today);
        session.SaveOrUpdate(season);
        session.Save(DefaultLeague.CreateFriendlyMatch(season, association));

        transaction.Commit();
        _log.LogInformation("First-time setup finished");
    }
}
