using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class LeaguesViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 3, 14, 10, 0, 0, TimeSpan.FromHours(1)));

    [Fact]
    public void Load_Leagues_NewestSeasonFirstThenByNameWithDetails()
    {
        var previous = TestData.Season(2025);
        var current = TestData.Season(2026);
        var association = TestData.Association();
        Save(previous, current, association,
            League("Landesklasse", previous, association),
            League("Landesklasse", current, association),
            League("Bezirksliga", current, association));

        var category = Open();

        Assert.Equal(["Bezirksliga", "Landesklasse", "Landesklasse"], category.Items.Select(item => item.Title));
        Assert.Equal(
            ["2026/2027", "2026/2027", "2025/2026"],
            category.Items.Select(item => item.Subtitle!.Split(" · ")[0]));
        Assert.Equal("2026/2027 · TKX · GameSystem.Throws120 · LeagueForm.PlayersPerTeamCount.Other", category.Items[0].Subtitle);
        Assert.Equal("LeagueForm.Search", category.SearchPlaceholder.Get(_localizer));
    }

    [Fact]
    public void Load_League_FormShowsValuesAndFixedSeason()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        var league = new League("TKV-Pokal", season, association, LeagueCategory.Mixed, GameSystem.Throws100, 4)
        {
            AllClubPlayersEligible = true,
            MatchType = MatchKind.CupMatch,
        };
        Save(season, association, new Association("Anderer Verband"), league);

        var form = Form(Open());

        Assert.Equal("TKV-Pokal", form.Name);
        Assert.False(form.IsNew);
        Assert.Equal(["2026/2027"], form.Seasons.Select(choice => choice.Name));
        Assert.Equal(association.Id, form.Association?.Id);
        Assert.Equal(["Anderer Verband", "Testkegelverband"], form.Associations.Select(choice => choice.Name));
        Assert.Equal(LeagueCategory.Mixed, form.Category.Value);
        Assert.Equal(MatchKind.CupMatch, form.MatchType.Value);
        Assert.Equal(GameSystem.Throws100, form.GameSystem.Value);
        Assert.Equal(4, form.PlayersPerTeam);
        Assert.True(form.AllClubPlayersEligible);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public void Load_LeagueWithOwnMaxSubstitutions_FormShowsStoredValueUnchanged()
    {
        // the players per team reset the substitutions to their default while loading, the stored value must win
        var season = TestData.Season(2026);
        var association = TestData.Association();
        var league = new League("Jugendliga", season, association, LeagueCategory.YouthMale, GameSystem.Throws120, 4)
        {
            MaxSubstitutionsPerTeam = 2,
        };
        Save(season, association, league);

        var form = Form(Open());

        Assert.Equal(2, form.MaxSubstitutionsPerTeam);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public async Task NewCommand_SeasonsExist_CurrentSeasonPreselectedAndUnchanged()
    {
        Save(TestData.Season(2025), TestData.Season(2026), TestData.Season(2027), TestData.Association());
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);

        var form = Form(category);
        Assert.Equal(["2027/2028", "2026/2027", "2025/2026"], form.Seasons.Select(choice => choice.Name));
        Assert.Equal("2026/2027", form.Season?.Name);
        Assert.Equal("Testkegelverband", form.Association?.Name);
        Assert.Equal((LeagueCategory.Men, GameSystem.Throws120, 6), (form.Category.Value, form.GameSystem.Value, form.PlayersPerTeam));
        Assert.False(form.HasChanges);
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(0, CountRows("League"));
    }

    [Fact]
    public async Task CanLeaveAsync_NewLeagueWithName_Saved()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        Save(season, association);
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);

        form.Name = "DKBC-Pokal";
        form.Category = Choice<LeagueCategory>.For(LeagueCategory.Women);
        form.GameSystem = Choice<GameSystem>.For(GameSystem.Throws200);
        form.AllClubPlayersEligible = true;
        Assert.Equal(MatchKind.LeagueMatch, form.MatchType.Value);
        form.MatchType = Choice<MatchKind>.For(MatchKind.CupMatch);

        Assert.True(await category.CanLeaveAsync());
        var league = Load("DKBC-Pokal");
        Assert.Equal(season.Id, league.Season.Id);
        Assert.Equal(association.Id, league.Association.Id);
        Assert.Equal((LeagueCategory.Women, MatchKind.CupMatch, GameSystem.Throws200, 6, true),
            (league.Category, league.MatchType, league.GameSystem, league.PlayersPerTeam, league.AllClubPlayersEligible));
        Assert.False(form.IsNew);
    }

    [Fact]
    public async Task CanLeaveAsync_NewCupWithSuddenVictory_Saved()
    {
        Save(TestData.Season(2026), TestData.Association());
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);
        Assert.True(form.CanHaveSuddenVictory);

        form.Name = "DKBC-Pokal";
        form.SuddenVictory = true;

        Assert.True(await category.CanLeaveAsync());
        Assert.True(Load("DKBC-Pokal").SuddenVictory);
    }

    [Fact]
    public async Task GameSystem_WithoutSuddenVictory_SuddenVictoryOff()
    {
        Save(TestData.Season(2026), TestData.Association());
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);
        form.SuddenVictory = true;

        form.GameSystem = Choice<GameSystem>.For(GameSystem.Throws100);

        Assert.False(form.CanHaveSuddenVictory);
        Assert.False(form.SuddenVictory);
    }

    [Fact]
    public async Task CanLeaveAsync_NoSeasonAndNoAssociation_ErrorsAtBoth()
    {
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        Form(category).Name = "Kreisliga";

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.LeagueSeasonRequired", Form(category).SeasonError?.Get(_localizer));
        Assert.Equal("ValidationError.LeagueAssociationRequired", Form(category).AssociationError?.Get(_localizer));
    }

    [Fact]
    public async Task CanLeaveAsync_AssociationAndGameSystemChanged_Saved()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        var other = new Association("Kreisverband Musterland", "KVM");
        Save(season, association, other, League("Kreisliga", season, association));
        var category = Open();
        var form = Form(category);

        form.Association = form.Associations.Single(choice => choice.Id == other.Id);
        form.GameSystem = Choice<GameSystem>.For(GameSystem.Throws100);
        form.PlayersPerTeam = 4;

        Assert.True(await category.CanLeaveAsync());
        var league = Load("Kreisliga");
        Assert.Equal((other.Id, GameSystem.Throws100, 4), (league.Association.Id, league.GameSystem, league.PlayersPerTeam));
    }

    [Fact]
    public async Task CanLeaveAsync_MaxSubstitutionsChanged_Saved()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        Save(season, association, League("Kreisliga", season, association));
        var category = Open();
        var form = Form(category);

        form.PlayersPerTeam = 4;
        Assert.Equal(1, form.MaxSubstitutionsPerTeam);
        Assert.Equal([0, 1, 2, 3, 4], form.SubstitutionChoices);
        form.MaxSubstitutionsPerTeam = 2;

        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(2, Load("Kreisliga").MaxSubstitutionsPerTeam);
    }

    [Theory]
    [InlineData(GameSystem.Throws100, 4, 4)]
    [InlineData(GameSystem.Throws200, 4, 6)]
    public void GameSystem_Changed_PlayersPerTeamKeptIfAllowed(GameSystem gameSystem, int players, int expected)
    {
        var form = new LeagueFormViewModel(_dialogs) { PlayersPerTeam = players };

        form.GameSystem = Choice<GameSystem>.For(gameSystem);

        Assert.Equal(expected, form.PlayersPerTeam);
        Assert.Contains(expected, form.PlayersPerTeamChoices);
    }

    [Fact]
    public void Validate_MaxSubstitutionsAbovePlayers_ErrorAtTheField()
    {
        var form = new LeagueFormViewModel(_dialogs) { PlayersPerTeam = 4, MaxSubstitutionsPerTeam = 5 };

        var errors = form.Validate();

        Assert.NotNull(form.MaxSubstitutionsPerTeamError);
        Assert.Contains(form.MaxSubstitutionsPerTeamError, errors);
    }

    [Fact]
    public void PlayersPerTeam_Changed_ChoicesBeforeSelectionNotified()
    {
        var form = new LeagueFormViewModel(_dialogs) { PlayersPerTeam = 6 };
        var changed = new List<string?>();
        form.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        form.PlayersPerTeam = 4;

        Assert.Equal(nameof(form.MaxSubstitutionsPerTeam), changed.Last(name => name is nameof(form.SubstitutionChoices) or nameof(form.MaxSubstitutionsPerTeam)));
        Assert.Equal(1, form.MaxSubstitutionsPerTeam);
    }

    [Fact]
    public async Task CanLeaveAsync_NameEmpty_ErrorAtName()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        Save(season, association, League("Kreisliga", season, association));
        var category = Open();
        Form(category).Name = "";

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.NameRequired", Form(category).NameError?.Get(_localizer));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_LeagueDeleted()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        Save(season, association, League("Kreisliga", season, association));
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(0, CountRows("League"));
    }

    [Fact]
    public async Task DeleteCommand_TeamsRegisteredAndReports_NotDeletedAndExplained()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReport();
        Save([data.Association, data.HostClub, data.GuestClub, data.Season, data.League, .. data.HostPlayers, .. data.GuestPlayers, data.HostTeam, data.GuestTeam, report]);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        var messageBox = Assert.Single(_dialogs.Shown);
        Assert.Equal(
            string.Join(Environment.NewLine, "LeagueForm.UsedByTeams.Other", "LeagueForm.UsedByReports.One", "LeagueForm.CannotDeleteHint"),
            messageBox.Message.Get(_localizer));
        Assert.Equal(1, CountRows("League"));
    }

    [Fact]
    public void Load_TeamsRegistered_ShownWithPlayingRightsOthersOffered()
    {
        var (season, association, club, league) = LeagueWithClub();
        var registered = new Team("KSV Musterstadt I", club);
        var registration = registered.Register(league);
        var players = new[] { TestData.Player(club), TestData.Player(club) };
        foreach (var player in players)
        {
            registration.GrantPlayingRight(player);
        }
        var other = new Team("KSV Musterstadt II", club);
        var archived = new Team("KSV Musterstadt III", club);
        archived.Archive(new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
        Save([season, association, club, league, .. players, registered, other, archived]);

        var form = Form(Open());

        var row = Assert.Single(form.RegisteredTeams);
        Assert.Equal(("KSV Musterstadt I", "KSV Musterstadt", 2), (row.Team.Name, row.Team.ClubName, row.PlayingRightCount));
        Assert.Equal(["KSV Musterstadt II"], form.AvailableTeams.Select(team => team.Name));
        Assert.False(form.HasChanges);
    }

    [Fact]
    public async Task RegisterTeamCommand_TeamChosen_RegisteredWhenLeft()
    {
        var (season, association, club, league) = LeagueWithClub();
        Save(season, association, club, league, new Team("KSV Musterstadt I", club));
        var category = Open();
        var form = Form(category);

        form.SelectedTeam = Assert.Single(form.AvailableTeams);
        form.RegisterTeamCommand.Execute(null);

        Assert.Equal(["KSV Musterstadt I"], form.RegisteredTeams.Select(row => row.Team.Name));
        Assert.Empty(form.AvailableTeams);
        Assert.Null(form.SelectedTeam);
        Assert.True(form.HasChanges);
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(1, CountRows("TeamRegistration"));
    }

    [Fact]
    public async Task RegisterTeamCommand_NewLeague_RegisteredWithLeague()
    {
        var (season, association, club, _) = LeagueWithClub();
        Save(season, association, club, new Team("KSV Musterstadt I", club));
        var category = Open();
        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);

        form.Name = "Kreisliga";
        form.SelectedTeam = Assert.Single(form.AvailableTeams);
        form.RegisterTeamCommand.Execute(null);

        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(1, CountRows("League"));
        Assert.Equal(1, CountRows("TeamRegistration"));
    }

    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 1)]
    public async Task RemoveTeamCommand_PlayingRights_AskedFirst(bool confirm, int expectedRegistrations)
    {
        var (season, association, club, league) = LeagueWithClub();
        var team = new Team("KSV Musterstadt I", club);
        var player = TestData.Player(club);
        team.Register(league).GrantPlayingRight(player);
        Save(season, association, club, league, player, team);
        if (confirm)
        {
            _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        }
        var category = Open();
        var form = Form(category);

        await form.RemoveTeamCommand.ExecuteAsync(form.RegisteredTeams[0]);

        var question = Assert.Single(_dialogs.Shown);
        Assert.Equal("LeagueForm.RemoveTeamQuestion.One", question.Message.Get(_localizer));
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(expectedRegistrations, CountRows("TeamRegistration"));
        Assert.Equal(expectedRegistrations, CountRows("PlayingRight"));
    }

    [Fact]
    public async Task RemoveTeamCommand_NoPlayingRights_RemovedWithoutQuestion()
    {
        var (season, association, club, league) = LeagueWithClub();
        var team = new Team("KSV Musterstadt I", club);
        team.Register(league);
        Save(season, association, club, league, team);
        var category = Open();
        var form = Form(category);

        await form.RemoveTeamCommand.ExecuteAsync(form.RegisteredTeams[0]);

        Assert.Empty(_dialogs.Shown);
        Assert.Equal(["KSV Musterstadt I"], form.AvailableTeams.Select(available => available.Name));
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(0, CountRows("TeamRegistration"));
    }

    private static (Season Season, Association Association, Club Club, League League) LeagueWithClub()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        return (season, association, TestData.Club(), League("Kreisliga", season, association));
    }

    private LeaguesViewModel Open()
    {
        var category = new LeaguesViewModel(Database, _dialogs, _localizer, _time);
        category.Load();
        return category;
    }

    private static LeagueFormViewModel Form(LeaguesViewModel category) => (LeagueFormViewModel)category.Form;

    private static League League(string name, Season season, Association association) =>
        new(name, season, association, LeagueCategory.Men, GameSystem.Throws120, 6);

    private League Load(string name)
    {
        using var session = Database.OpenSession();
        var league = session.Query<League>().Fetch(l => l.Season).Fetch(l => l.Association).Single(l => l.Name == name);
        return league;
    }
}
