using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class SetupViewModelTests : DatabaseTestBase
{
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    // in the sports year 2026/2027
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 3, 14, 10, 0, 0, TimeSpan.FromHours(1)));

    [Fact]
    public void Constructor_New_VenueStepWithLanguageSelection()
    {
        var page = Open();

        Assert.True(page.IsVenueStep);
        Assert.False(page.IsAssociationStep);
        Assert.True(page.ShowsLanguageSelection);
        Assert.Equal("SetupView.Title", page.Title.Get(_localizer));
    }

    [Fact]
    public void NextCommand_VenueInvalid_StaysWithErrors()
    {
        var page = Open();
        page.Venue.Town = "Eichberg";

        page.NextCommand.Execute(null);

        Assert.True(page.IsVenueStep);
        Assert.NotNull(page.Venue.NameError);
    }

    [Fact]
    public void NextCommand_VenueValid_AssociationStep()
    {
        var page = OpenWithVenue();

        page.NextCommand.Execute(null);

        Assert.True(page.IsAssociationStep);
    }

    [Fact]
    public void PreviousCommand_AssociationStep_VenueStepWithInput()
    {
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);

        page.PreviousCommand.Execute(null);

        Assert.True(page.IsVenueStep);
        Assert.Equal("Kegelbahn am Markt", page.Venue.Name);
    }

    [Fact]
    public async Task FinishCommand_AssociationNameMissing_ErrorAndNothingStored()
    {
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);

        await page.FinishCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.NameRequired", page.AssociationNameError?.Get(_localizer));
        Assert.Same(page, _navigation.CurrentPage);
        Assert.Empty(Query<Venue>());
    }

    [Fact]
    public async Task FinishCommand_AbbreviationTooLong_Error()
    {
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);
        page.AssociationName = "Testkegelverband";
        page.AssociationAbbreviation = new string('T', Association.MaxAbbreviationLength + 1);

        await page.FinishCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.AbbreviationTooLong", page.AssociationAbbreviationError?.Get(_localizer));
        Assert.Null(page.AssociationNameError);
    }

    [Fact]
    public async Task FinishCommand_ValidInput_StoresVenueAndAssociationWithDefaultChecklistAndShowsStartPage()
    {
        var page = OpenWithVenue();
        page.Venue.LaneCount = 4;
        page.NextCommand.Execute(null);
        page.AssociationName = "Testkegelverband";
        page.AssociationAbbreviation = "TKV";

        await page.FinishCommand.ExecuteAsync(null);

        var venue = Assert.Single(Query<Venue>());
        Assert.Equal("Kegelbahn am Markt", venue.Name);
        Assert.Equal(4, venue.LaneCount);
        using (var session = Database.OpenSession())
        {
            var association = session.Query<Association>().Single();
            Assert.Equal("TKV", association.Abbreviation);
            Assert.Equal(DefaultChecklist.ItemTexts, association.ChecklistItems.Select(item => item.Text));
        }
        Assert.IsType<StartViewModel>(_navigation.CurrentPage);
        Assert.False(_navigation.CanGoBack);
    }

    [Fact]
    public async Task FinishCommand_VenueStoredMeanwhile_MessageAndStartPage()
    {
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);
        page.AssociationName = "Testkegelverband";
        Save(new Venue("Kegelsportzentrum Lindental", "Lindental"));

        await page.FinishCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal("ValidationError.VenueAlreadyExists", messageBox.Message.Get(_localizer));
        Assert.Empty(Query<Association>());
        Assert.Empty(Query<League>());
        Assert.IsType<StartViewModel>(_navigation.CurrentPage);
    }

    [Fact]
    public async Task FinishCommand_ValidInput_CreatesCurrentSeasonAndFriendlyMatchLeague()
    {
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);
        page.AssociationName = "Testkegelverband";

        await page.FinishCommand.ExecuteAsync(null);

        using var session = Database.OpenSession();
        var league = session.Query<League>().Fetch(l => l.Season).Fetch(l => l.Association).Single();
        Assert.Equal("2026/2027", league.Season.Name);
        Assert.Equal("Testkegelverband", league.Association.Name);
        Assert.Equal(("Freundschaftsspiel", LeagueCategory.Mixed, GameSystem.Throws120, 6),
            (league.Name, league.Category, league.GameSystem, league.PlayersPerTeam));
        Assert.True(league.AllClubPlayersEligible);
        Assert.Equal(MatchKind.ClubMatch, league.MatchType);
    }

    [Fact]
    public async Task FinishCommand_SeasonOfTodayStored_SeasonUsed()
    {
        var season = new Season("Saison 26/27", new DateOnly(2026, 8, 1), new DateOnly(2027, 7, 31));
        Save(season);
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);
        page.AssociationName = "Testkegelverband";

        await page.FinishCommand.ExecuteAsync(null);

        Assert.Equal(season.Id, Assert.Single(Query<Season>()).Id);
        Assert.Single(Query<League>());
    }

    [Fact]
    public void AssociationName_ChangedAfterError_ErrorCleared()
    {
        var page = OpenWithVenue();
        page.NextCommand.Execute(null);
        page.FinishCommand.Execute(null);

        page.AssociationName = "Testkegelverband";

        Assert.Null(page.AssociationNameError);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_Interrupted_LeavesWithoutStoring()
    {
        var page = OpenWithVenue();

        Assert.True(await page.OnNavigatingFromAsync());

        Assert.Empty(Query<Venue>());
    }

    private SetupViewModel Open()
    {
        var page = TestPages.CreateSetup(_navigation, Database, _dialogs, _time);
        _navigation.Start(page);
        return page;
    }

    private SetupViewModel OpenWithVenue()
    {
        var page = Open();
        page.Venue.Name = "Kegelbahn am Markt";
        page.Venue.Town = "Eichberg";
        return page;
    }

    private List<T> Query<T>()
    {
        using var session = Database.OpenSession();
        return session.Query<T>().ToList();
    }
}
