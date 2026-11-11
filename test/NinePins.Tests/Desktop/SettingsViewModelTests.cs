using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class SettingsViewModelTests : DatabaseTestBase
{
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();

    [Fact]
    public async Task OpenAboutCommand_Execute_OpensAboutPageWithWayBack()
    {
        var page = Open();

        await page.OpenAboutCommand.ExecuteAsync(null);

        Assert.IsType<AboutViewModel>(_navigation.CurrentPage);
        await _navigation.GoBackAsync();
        Assert.Same(page, _navigation.CurrentPage);
    }

    [Fact]
    public void Version_Always_VersionOfTheApp()
    {
        Assert.Same(TestPages.Version, TestPages.CreateSettings(_navigation, Database).Version);
    }

    [Fact]
    public void OnNavigatedTo_StoredVenue_ShownInForm()
    {
        Save(new Venue("Kegelbahn am Markt", "Eichberg") { LaneCount = 2 });

        var page = Open();

        Assert.Equal("Kegelbahn am Markt", page.Venue.Name);
        Assert.Equal(2m, page.Venue.LaneCount);
        Assert.False(page.Venue.HasChanges);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_NoChanges_LeavesWithoutSaving()
    {
        var page = Open();

        Assert.True(await page.OnNavigatingFromAsync());

        Assert.Null(LoadVenue());
        Assert.Empty(_dialogs.Shown);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_NewValidVenue_CreatesVenue()
    {
        var page = Open();
        page.Venue.Name = "Kegelbahn am Markt";
        page.Venue.Town = "Eichberg";
        page.Venue.LaneSurface = Choice<LaneSurface>.For(LaneSurface.Plastic);

        Assert.True(await page.OnNavigatingFromAsync());

        var venue = LoadVenue();
        Assert.Equal("Kegelbahn am Markt", venue?.Name);
        Assert.Equal(LaneSurface.Plastic, venue?.LaneSurface);
        Assert.False(page.Venue.HasChanges);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_ChangedVenue_UpdatesStoredVenue()
    {
        Save(new Venue("Kegelbahn am Markt", "Eichberg"));
        var page = Open();
        page.Venue.LaneCount = 4;

        Assert.True(await page.OnNavigatingFromAsync());

        Assert.Equal(4, LoadVenue()?.LaneCount);
        Assert.Empty(_dialogs.Shown);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_SavedTwice_StillOneVenue()
    {
        var page = Open();
        page.Venue.Name = "Kegelbahn am Markt";
        page.Venue.Town = "Eichberg";
        await page.OnNavigatingFromAsync();
        page.Venue.LaneCount = 2;

        Assert.True(await page.OnNavigatingFromAsync());

        using var session = Database.OpenSession();
        Assert.Equal(2, session.Query<Venue>().Single().LaneCount);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_InvalidInputCorrect_StaysWithErrorsAndSavesNothing()
    {
        var page = Open();
        page.Venue.Town = "Eichberg";

        Assert.False(await page.OnNavigatingFromAsync());

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(MessageBoxKind.Warning, messageBox.Kind);
        Assert.NotNull(page.Venue.NameError);
        Assert.True(page.Venue.HasChanges);
        Assert.Null(LoadVenue());
    }

    [Fact]
    public async Task OnNavigatingFromAsync_InvalidInputDiscard_LeavesAndRestoresStoredVenue()
    {
        Save(new Venue("Kegelbahn am Markt", "Eichberg"));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var page = Open();
        page.Venue.Name = " ";

        Assert.True(await page.OnNavigatingFromAsync());

        Assert.Equal("Kegelbahn am Markt", page.Venue.Name);
        Assert.False(page.Venue.HasChanges);
        Assert.Equal("Kegelbahn am Markt", LoadVenue()?.Name);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_VenueCreatedMeanwhile_ShowsVenueAlreadyExists()
    {
        var page = Open();
        Save(new Venue("Kegelbahn am Markt", "Eichberg"));
        page.Venue.Name = "Kegelsportzentrum Lindental";
        page.Venue.Town = "Lindental";

        Assert.False(await page.OnNavigatingFromAsync());

        var message = Assert.Single(_dialogs.Shown).Message.Get(new NoopLocalizer());
        Assert.Contains("ValidationError.VenueAlreadyExists", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GoBack_InvalidInput_NavigationCancelled()
    {
        _navigation.Start(new StartViewModel(Database, _navigation, () => TestPages.CreateMasterData(Database), () => TestPages.CreateSettings(_navigation, Database, _dialogs)));
        var page = TestPages.CreateSettings(_navigation, Database, _dialogs);
        await _navigation.NavigateToAsync(page);
        page.Venue.Town = "Eichberg";

        Assert.False(await _navigation.GoBackAsync());

        Assert.Same(page, _navigation.CurrentPage);
    }

    private SettingsViewModel Open()
    {
        var page = TestPages.CreateSettings(_navigation, Database, _dialogs);
        _navigation.Start(page);
        return page;
    }

    private Venue? LoadVenue()
    {
        using var session = Database.OpenSession();
        return session.Query<Venue>().SingleOrDefault();
    }
}
