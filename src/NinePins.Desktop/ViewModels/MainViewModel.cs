using CommunityToolkit.Mvvm.Input;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the main window: header bar (back, page title, language selection) and the current page (ADR-0016)
/// </summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private readonly Database _database;
    private readonly MatchDocumentOpener _opener;
    private readonly Func<StartViewModel> _startPage;
    private readonly Func<SetupViewModel> _setupPage;
    private readonly Func<AboutViewModel> _aboutPage;
    private bool _isCheckingClose;

    public MainViewModel(
        NavigationService navigation,
        DialogService dialogs,
        Localizer localizer,
        AppVersion version,
        Database database,
        MatchDocumentOpener opener,
        Func<StartViewModel> startPage,
        Func<SetupViewModel> setupPage,
        Func<AboutViewModel> aboutPage)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(opener);
        ArgumentNullException.ThrowIfNull(startPage);
        ArgumentNullException.ThrowIfNull(setupPage);
        ArgumentNullException.ThrowIfNull(aboutPage);

        Navigation = navigation;
        Dialogs = dialogs;
        Localizer = localizer;
        Version = version;
        _database = database;
        _opener = opener;
        _startPage = startPage;
        _setupPage = setupPage;
        _aboutPage = aboutPage;
    }

    public NavigationService Navigation { get; }

    /// <summary>
    /// the message box shown as an overlay; the page is disabled while it is open
    /// </summary>
    public DialogService Dialogs { get; }

    public Localizer Localizer { get; }

    /// <summary>
    /// shown in the footer of every page, so screenshots identify the version (ADR-0018)
    /// </summary>
    public AppVersion Version { get; }

    /// <summary>
    /// shows the first page: the first-time setup as long as no venue is stored, otherwise the start
    /// page; called once the database is ready, because the pages load their data
    /// </summary>
    public void ShowFirstPage()
    {
        bool venueExists;
        using (var session = _database.OpenSession())
        {
            venueExists = session.Query<Venue>().Any();
        }

        Navigation.Start(venueExists ? _startPage() : _setupPage());
    }

    /// <summary>
    /// called before the window is closed: documents being printed are sent first, then the current page
    /// saves its changes or asks the user (ADR-0016); a further close request meanwhile, e.g. a second
    /// click on the close button while the message of the page is open, is ignored
    /// </summary>
    /// <returns>false if the window has to stay open</returns>
    public async Task<bool> CanCloseAsync()
    {
        if (_isCheckingClose)
        {
            return false;
        }

        _isCheckingClose = true;
        try
        {
            return await _opener.WaitForPrintingAsync() && await Navigation.CanLeaveCurrentPageAsync();
        }
        finally
        {
            _isCheckingClose = false;
        }
    }

    [RelayCommand]
    private Task GoBackAsync() => Navigation.GoBackAsync();

    /// <summary>
    /// opens the about page from the version in the footer; nothing happens if it is already shown
    /// </summary>
    [RelayCommand]
    private Task OpenAboutAsync()
    {
        return Navigation.CurrentPage is AboutViewModel
            ? Task.CompletedTask
            : Navigation.NavigateToAsync(_aboutPage());
    }
}
