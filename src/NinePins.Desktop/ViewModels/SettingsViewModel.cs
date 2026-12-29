using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// settings page: UI language, the venue of this installation, the way to the about page
/// (ADR-0016, ADR-0018); the venue is saved automatically when the page is left
/// </summary>
public sealed partial class SettingsViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("SettingsView.Title");

    private readonly Database _database;
    private readonly IDialogService _dialogs;
    private readonly NavigationService _navigation;
    private readonly Func<AboutViewModel> _aboutPage;
    private readonly ILogger<SettingsViewModel> _log;

    /// <summary>
    /// id of the stored venue; null if there is none yet
    /// </summary>
    private Guid? _venueId;

    public SettingsViewModel(
        Localizer localizer,
        AppVersion version,
        Database database,
        IDialogService dialogs,
        NavigationService navigation,
        Func<AboutViewModel> aboutPage,
        ILogger<SettingsViewModel> log)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(aboutPage);
        ArgumentNullException.ThrowIfNull(log);

        Localizer = localizer;
        Version = version;
        _database = database;
        _dialogs = dialogs;
        _navigation = navigation;
        _aboutPage = aboutPage;
        _log = log;
    }

    public override ILocalizable Title => PageTitle;

    /// <summary>
    /// supported languages and the current UI language (applied immediately, stored in the
    /// settings file when the app is closed, ADR-0024)
    /// </summary>
    public Localizer Localizer { get; }

    /// <summary>
    /// shown in the section "About NinePins"
    /// </summary>
    public AppVersion Version { get; }

    /// <summary>
    /// the venue of this installation
    /// </summary>
    public VenueFormViewModel Venue { get; } = new();

    protected internal override void OnNavigatedTo() => LoadVenue();

    /// <summary>
    /// saves the venue; if it cannot be saved, asks whether to correct the input (stay) or to discard
    /// the changes (leave)
    /// </summary>
    protected internal override async Task<bool> OnNavigatingFromAsync()
    {
        if (!Venue.HasChanges)
        {
            return true;
        }

        var errors = Venue.Validate();
        if (errors.Count == 0 && TrySaveVenue() is { } saveError)
        {
            errors = [saveError];
        }
        if (errors.Count == 0)
        {
            return true;
        }

        var messageBox = new UnsavedChangesMessageBox(errors);
        if (await _dialogs.ShowAsync(messageBox.ViewModel) != messageBox.Discard)
        {
            return false;
        }

        LoadVenue();
        return true;
    }

    [RelayCommand]
    private Task OpenAboutAsync() => _navigation.NavigateToAsync(_aboutPage());

    private void LoadVenue()
    {
        using var session = _database.OpenSession();
        var venue = session.Query<Venue>().FirstOrDefault();
        _venueId = venue?.Id;
        Venue.Load(venue);
    }

    /// <summary>
    /// stores the input in a short session of its own (ADR-0014); an empty form without a stored venue
    /// stores nothing
    /// </summary>
    /// <returns>the error detected when saving, e.g. <see cref="ValidationError.VenueAlreadyExists"/>; null
    /// if saved</returns>
    private ILocalizable? TrySaveVenue()
    {
        if (_venueId is null && Venue.IsEmpty)
        {
            return null;
        }

        try
        {
            using var session = _database.OpenSession();
            using var transaction = session.BeginTransaction();
            var venue = _venueId is { } id ? session.Get<Venue>(id) : null;
            if (venue is null)
            {
                venue = Venue.CreateVenue();
                session.Save(venue);
            }
            else
            {
                Venue.ApplyTo(venue);
            }
            transaction.Commit();

            _venueId = venue.Id;
            Venue.AcceptChanges();
            _log.LogInformation("Venue saved");
            return null;
        }
        catch (DomainValidationException exception)
        {
            _log.LogWarning("Venue not saved: {Error}", exception.Error);
            return exception.ToLocalizable();
        }
    }
}
