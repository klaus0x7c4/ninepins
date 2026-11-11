using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// start page with large tiles for the main functions (ADR-0016); tiles of functions that are not
/// implemented yet are not shown
/// </summary>
public sealed partial class StartViewModel : PageViewModel
{
    private static readonly ILocalizable PageTitle = new Localized("ProgramName");

    private readonly Database _database;
    private readonly NavigationService _navigation;
    private readonly Func<MasterDataViewModel> _masterDataPage;
    private readonly Func<SettingsViewModel> _settingsPage;

    public StartViewModel(
        Database database,
        NavigationService navigation,
        Func<MasterDataViewModel> masterDataPage,
        Func<SettingsViewModel> settingsPage)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(masterDataPage);
        ArgumentNullException.ThrowIfNull(settingsPage);

        _database = database;
        _navigation = navigation;
        _masterDataPage = masterDataPage;
        _settingsPage = settingsPage;
    }

    public override ILocalizable Title => PageTitle;

    public override bool ShowsLanguageSelection => true;

    /// <summary>
    /// name of the bowling alley of this installation; null if it is not entered yet
    /// </summary>
    [ObservableProperty]
    public partial string? VenueName { get; private set; }

    /// <summary>
    /// town, number of lanes, lane surface and certification of the venue, as far as entered
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? VenueDetails { get; private set; }

    protected internal override void OnNavigatedTo()
    {
        // reloaded every time, the venue may have been changed in the settings
        LoadVenue();
    }

    [RelayCommand]
    private Task OpenMasterDataAsync() => _navigation.NavigateToAsync(_masterDataPage());

    [RelayCommand]
    private Task OpenSettingsAsync() => _navigation.NavigateToAsync(_settingsPage());

    private void LoadVenue()
    {
        using var session = _database.OpenSession();
        var venue = session.Query<Venue>().FirstOrDefault();

        VenueName = venue?.Name;
        VenueDetails = venue is null ? null : new LocalizedJoin(" · ", GetVenueDetails(venue));
    }

    private static IEnumerable<ILocalizable> GetVenueDetails(Venue venue)
    {
        yield return new NotLocalized(venue.Town);
        if (venue.LaneCount is { } laneCount)
        {
            yield return new Localized("StartView.LaneCount", laneCount);
        }
        if (venue.LaneSurface is { } laneSurface)
        {
            yield return new Localized($"{nameof(LaneSurface)}.{laneSurface}");
        }
        if (venue.LaneCertificationValidUntil is { } validUntil)
        {
            yield return new Localized("StartView.LaneCertificationValidUntil", validUntil);
        }
    }
}
