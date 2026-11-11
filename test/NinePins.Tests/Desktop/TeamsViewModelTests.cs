using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class TeamsViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2027, 3, 14, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly Club _club = new("KSV Musterstadt");
    private readonly Club _otherClub = new("SV Beispielhausen");
    private readonly Association _association = TestData.Association();
    private readonly Season _previous = TestData.Season(2025);
    private readonly Season _current = TestData.Season(2026);

    [Fact]
    public void Load_NoSeason_TeamsWithClubOnly()
    {
        Save(_club, new Team("KSV Musterstadt I", _club));

        var category = Open();

        var item = Assert.Single(category.Items);
        Assert.Equal("KSV Musterstadt", item.Subtitle);
    }

    [Fact]
    public void Load_Teams_ClubAndLeaguesOfCurrentSeason()
    {
        var landesklasse = League("Landesklasse", _current);
        var cup = League("TKV-Pokal", _current);
        var first = new Team("KSV Musterstadt I", _club);
        first.Register(landesklasse);
        first.Register(cup);
        first.Register(League("Kreisliga", _previous));
        SaveMasterData(first, new Team("KSV Musterstadt II", _club));

        var category = Open();

        Assert.Equal(["KSV Musterstadt I", "KSV Musterstadt II"], category.Items.Select(item => item.Title));
        Assert.Equal(
            ["KSV Musterstadt · Landesklasse, TKV-Pokal", "KSV Musterstadt · TeamForm.NotRegisteredShort"],
            category.Items.Select(item => item.Subtitle));
        Assert.Equal("TeamForm.Search", category.SearchPlaceholder.Get(_localizer));
    }

    [Fact]
    public void Load_Team_RegistrationsOfCurrentSeasonWithGuests()
    {
        var landesklasse = League("Landesklasse", _current);
        var team = new Team("KSV Musterstadt I", _club);
        var registration = team.Register(landesklasse);
        var own = Player("Max", "Mustermann", _club);
        var guest = Player("Erika", "Beispiel", _otherClub);
        registration.GrantPlayingRight(own);
        registration.GrantPlayingRight(guest);
        team.Register(League("Kreisliga", _previous));
        SaveMasterData(own, guest, team);

        var form = Form(Open());

        Assert.Equal("2026/2027", form.Season?.Name);
        Assert.Equal(["2026/2027", "2025/2026"], form.Seasons.Select(season => season.Name));
        var shown = Assert.Single(form.SeasonRegistrations);
        Assert.Equal("Landesklasse", shown.League.Name);
        Assert.Equal([("Beispiel, Erika", true), ("Mustermann, Max", false)],
            shown.PlayingRights.Select(row => (row.Player.Name, row.IsGuest)));
        Assert.Empty(shown.AvailablePlayers);
        Assert.Empty(form.AvailableLeagues);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public async Task SelectedItem_OtherTeam_RegistrationsShownOnce()
    {
        var landesklasse = League("Landesklasse", _current);
        var first = new Team("KSV Musterstadt I", _club);
        first.Register(landesklasse);
        var second = new Team("KSV Musterstadt II", _club);
        second.Register(League("Kreisliga", _current));
        SaveMasterData(first, second);
        var category = Open();
        var form = Form(category);
        var cleared = 0;
        form.SeasonRegistrations.CollectionChanged += (_, e) =>
        {
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
            {
                cleared++;
            }
        };

        category.SelectedItem = category.Items[1];
        await Task.Yield();

        Assert.Equal(1, cleared);
        Assert.Equal(["Kreisliga"], form.SeasonRegistrations.Select(registration => registration.League.Name));
        Assert.Equal("2026/2027", form.Season?.Name);
    }

    [Fact]
    public async Task SelectedItem_TeamOfOtherClub_RowsOfPreviousTeamNotRechecked()
    {
        var own = Player("Max", "Mustermann", _club);
        var first = new Team("KSV Musterstadt I", _club);
        first.Register(League("Landesklasse", _current)).GrantPlayingRight(own);
        var second = new Team("SV Beispielhausen I", _otherClub);
        SaveMasterData(own, first, second);
        var category = Open();
        var previousRow = Assert.Single(Assert.Single(Form(category).SeasonRegistrations).PlayingRights);
        Assert.False(previousRow.IsGuest);

        category.SelectedItem = category.Items.Single(item => item.Title == "SV Beispielhausen I");
        await Task.Yield();

        Assert.Equal("SV Beispielhausen", Form(category).Club?.Name);
        Assert.False(previousRow.IsGuest);
    }

    [Fact]
    public void Season_Changed_RegistrationsOfThatSeasonShown()
    {
        var team = new Team("KSV Musterstadt I", _club);
        team.Register(League("Kreisliga", _previous));
        SaveMasterData(team, League("Landesklasse", _current));
        var form = Form(Open());
        Assert.Empty(form.SeasonRegistrations);
        Assert.Equal(["Landesklasse"], form.AvailableLeagues.Select(league => league.Name));

        form.Season = form.Seasons.Single(season => season.Name == "2025/2026");

        Assert.Equal(["Kreisliga"], form.SeasonRegistrations.Select(registration => registration.League.Name));
        Assert.Empty(form.AvailableLeagues);
    }

    [Fact]
    public async Task CanLeaveAsync_RegisteredWithPlayers_Saved()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var own = Player("Max", "Mustermann", _club);
        var guest = Player("Erika", "Beispiel", _otherClub);
        SaveMasterData(own, guest, team, League("Landesklasse", _current), League("TKV-Pokal", _current));
        var category = Open();
        var form = Form(category);

        form.SelectedLeague = form.AvailableLeagues.Single(league => league.Name == "Landesklasse");
        form.RegisterCommand.Execute(null);
        var registration = Assert.Single(form.SeasonRegistrations);
        registration.SelectedPlayer = registration.AvailablePlayers.Single(player => player.Name == "Mustermann, Max");
        registration.AddPlayerCommand.Execute(null);
        registration.SelectedPlayer = registration.AvailablePlayers.Single(player => player.Name == "Beispiel, Erika");
        registration.AddPlayerCommand.Execute(null);

        Assert.Equal(["Beispiel, Erika", "Mustermann, Max"], registration.PlayingRights.Select(row => row.Player.Name));
        Assert.Equal(["TKV-Pokal"], form.AvailableLeagues.Select(league => league.Name));
        Assert.True(form.HasChanges);
        Assert.True(await category.CanLeaveAsync());

        var stored = Assert.Single(Load("KSV Musterstadt I").Registrations);
        Assert.Equal("Landesklasse", stored.League.Name);
        Assert.Equal([("Beispiel", true), ("Mustermann", false)],
            stored.PlayingRights.Select(right => (right.Player.LastName, right.IsGuestPlayer)).OrderBy(right => right.LastName));
        Assert.Equal(
            ["KSV Musterstadt · Landesklasse"],
            category.Items.Select(item => item.Subtitle));
    }

    [Fact]
    public async Task CanLeaveAsync_PlayerRemoved_PlayingRightRevoked()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var registration = team.Register(League("Landesklasse", _current));
        var max = Player("Max", "Mustermann", _club);
        var moritz = Player("Moritz", "Mustermann", _club);
        registration.GrantPlayingRight(max);
        registration.GrantPlayingRight(moritz);
        SaveMasterData(max, moritz, team);
        var category = Open();
        var shown = Assert.Single(Form(category).SeasonRegistrations);

        shown.RemovePlayerCommand.Execute(shown.PlayingRights.Single(row => row.Player.Name == "Mustermann, Max"));

        Assert.Contains(shown.AvailablePlayers, player => player.Name == "Mustermann, Max");
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(["Moritz"], Load("KSV Musterstadt I").Registrations.Single().PlayingRights.Select(right => right.Player.FirstName));
        Assert.Equal(1, CountRows("PlayingRight"));
    }

    [Fact]
    public async Task RemoveRegistrationCommand_WithPlayersConfirmed_RegistrationDeleted()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var player = Player("Max", "Mustermann", _club);
        team.Register(League("Landesklasse", _current)).GrantPlayingRight(player);
        SaveMasterData(player, team);
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();
        var form = Form(category);

        await form.RemoveRegistrationCommand.ExecuteAsync(form.SeasonRegistrations[0]);

        Assert.Equal("TeamForm.RemoveRegistrationQuestion.One", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        Assert.Empty(form.SeasonRegistrations);
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(0, CountRows("TeamRegistration"));
        Assert.Equal(0, CountRows("PlayingRight"));
    }

    [Fact]
    public async Task RemoveRegistrationCommand_Cancelled_RegistrationKept()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var player = Player("Max", "Mustermann", _club);
        team.Register(League("Landesklasse", _current)).GrantPlayingRight(player);
        SaveMasterData(player, team);
        var form = Form(Open());

        await form.RemoveRegistrationCommand.ExecuteAsync(form.SeasonRegistrations[0]);

        Assert.Single(form.SeasonRegistrations);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public async Task NewCommand_AfterTeamOfClub_ClubPreselectedAndGuestsFollowClub()
    {
        var guest = Player("Erika", "Beispiel", _otherClub);
        SaveMasterData(guest, new Team("KSV Musterstadt I", _club), League("Landesklasse", _current));
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);
        var form = Form(category);
        Assert.Equal("KSV Musterstadt", form.Club?.Name);
        Assert.False(form.HasChanges);
        form.Name = "SV Beispielhausen I";
        form.RegisterCommand.Execute(null);
        var registration = form.SeasonRegistrations[0];
        registration.SelectedPlayer = registration.AvailablePlayers[0];
        registration.AddPlayerCommand.Execute(null);
        Assert.True(registration.PlayingRights[0].IsGuest);

        form.Club = form.Clubs.Single(club => club.Name == "SV Beispielhausen");

        Assert.False(registration.PlayingRights[0].IsGuest);
        Assert.True(await category.CanLeaveAsync());
        var stored = Load("SV Beispielhausen I");
        Assert.Equal(_otherClub.Id, stored.Club.Id);
        Assert.False(stored.Registrations.Single().PlayingRights.Single().IsGuestPlayer);
    }

    [Fact]
    public async Task TakeOverCommand_LeagueOfSameNameInNextSeason_RegisteredWithPlayersAndSeasonShown()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var max = Player("Max", "Mustermann", _club);
        var guest = Player("Erika", "Beispiel", _otherClub);
        var previousRegistration = team.Register(League("Landesklasse", _previous));
        previousRegistration.GrantPlayingRight(max);
        previousRegistration.GrantPlayingRight(guest);
        SaveMasterData(max, guest, team, League("Bezirksliga", _current), League("Landesklasse", _current));
        var category = Open();
        var form = Form(category);
        form.Season = form.Seasons.Single(season => season.Name == "2025/2026");
        var registration = Assert.Single(form.SeasonRegistrations);
        Assert.Equal("2026/2027", registration.NextSeason?.Name);

        form.StartTakeOverCommand.Execute(registration);

        Assert.True(registration.IsTakingOver);
        Assert.Equal(["Bezirksliga", "Landesklasse"], registration.TakeOverLeagues.Select(league => league.Name));
        Assert.Equal("Landesklasse", registration.TakeOverLeague?.Name);
        Assert.Equal("TeamForm.TakeOverConfirm.Other", registration.TakeOverText.Get(_localizer));

        form.TakeOverCommand.Execute(registration);

        Assert.Equal("2026/2027", form.Season?.Name);
        var taken = Assert.Single(form.SeasonRegistrations);
        Assert.Equal("Landesklasse", taken.League.Name);
        Assert.Equal(_current.Id, taken.League.SeasonId);
        Assert.Equal([("Beispiel, Erika", true), ("Mustermann, Max", false)], taken.PlayingRights.Select(row => (row.Player.Name, row.IsGuest)));
        Assert.Null(taken.NextSeason);
        Assert.True(await category.CanLeaveAsync());
        Assert.Equal(2, Load("KSV Musterstadt I").Registrations.Count);
        Assert.Equal(4, CountRows("PlayingRight"));
    }

    [Fact]
    public void StartTakeOverCommand_NoFreeLeagueInNextSeason_NoLeagueToChoose()
    {
        var team = new Team("KSV Musterstadt I", _club);
        team.Register(League("Landesklasse", _previous));
        team.Register(League("Landesklasse", _current));
        SaveMasterData(team);
        var form = Form(Open());
        form.Season = form.Seasons.Single(season => season.Name == "2025/2026");
        var registration = form.SeasonRegistrations[0];

        form.StartTakeOverCommand.Execute(registration);

        Assert.True(registration.IsTakingOver);
        Assert.False(registration.HasTakeOverLeagues);
        Assert.Null(registration.TakeOverLeague);
        registration.CancelTakeOverCommand.Execute(null);
        Assert.False(registration.IsTakingOver);
        Assert.False(form.HasChanges);
    }

    [Fact]
    public void Load_ArchivedPlayer_KeepsPlayingRightButIsNotOffered()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var former = Player("Erika", "Beispiel", _club);
        former.Archive(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var archivedToo = Player("Moritz", "Mustermann", _club);
        archivedToo.Archive(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        team.Register(League("Landesklasse", _current)).GrantPlayingRight(former);
        SaveMasterData(former, archivedToo, Player("Max", "Mustermann", _club), team);

        var registration = Assert.Single(Form(Open()).SeasonRegistrations);

        Assert.Equal(["Beispiel, Erika"], registration.PlayingRights.Select(row => row.Player.Name));
        Assert.Equal(["Mustermann, Max"], registration.AvailablePlayers.Select(player => player.Name));
    }

    [Fact]
    public async Task NewCommand_ArchivedClub_NotOffered()
    {
        _otherClub.Archive(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        SaveMasterData();
        var category = Open();

        await category.NewCommand.ExecuteAsync(null);

        Assert.Equal(["KSV Musterstadt"], Form(category).Clubs.Select(club => club.Name));
        Assert.True(category.CanArchive);
    }

    [Fact]
    public async Task CanLeaveAsync_NameEmpty_ErrorAtName()
    {
        SaveMasterData(new Team("KSV Musterstadt I", _club));
        var category = Open();
        Form(category).Name = " ";

        Assert.False(await category.CanLeaveAsync());

        Assert.Equal("ValidationError.NameRequired", Form(category).NameError?.Get(_localizer));
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_TeamAndRegistrationsDeleted()
    {
        var team = new Team("KSV Musterstadt I", _club);
        var player = Player("Max", "Mustermann", _club);
        team.Register(League("Landesklasse", _current)).GrantPlayingRight(player);
        SaveMasterData(player, team);
        _dialogs.Answer = messageBox => messageBox.Buttons.First(button => button.IsDestructive);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(0, CountRows("Team"));
        Assert.Equal(0, CountRows("TeamRegistration"));
        Assert.Equal(0, CountRows("PlayingRight"));
        Assert.Equal(1, CountRows("Player"));
    }

    [Fact]
    public async Task DeleteCommand_ReportBelongsToIt_NotDeletedAndExplained()
    {
        var data = new MatchReportTestData();
        Save([data.Association, data.HostClub, data.GuestClub, data.Season, data.League, .. data.HostPlayers, .. data.GuestPlayers, data.HostTeam, data.GuestTeam, data.CreateReport()]);
        var category = Open();

        await category.DeleteCommand.ExecuteAsync(null);

        Assert.Equal(
            string.Join(Environment.NewLine, "TeamForm.UsedByReports.One", "MasterDataView.ArchiveInsteadHint"),
            Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        Assert.Equal(2, CountRows("Team"));
    }

    private TeamsViewModel Open()
    {
        var category = new TeamsViewModel(Database, _dialogs, _localizer, _time);
        category.Load();
        return category;
    }

    private static TeamFormViewModel Form(TeamsViewModel category) => (TeamFormViewModel)category.Form;

    private League League(string name, Season season) =>
        new(name, season, _association, LeagueCategory.Men, GameSystem.Throws120, 6);

    private static Player Player(string firstName, string lastName, Club club) =>
        new(firstName, lastName, new DateOnly(1990, 5, 17), Gender.Male, club);

    /// <summary>
    /// saves clubs, association and seasons, then <paramref name="entities"/>; the leagues (also those of the
    /// registrations) before the others
    /// </summary>
    private void SaveMasterData(params object[] entities)
    {
        var leagues = entities.OfType<Team>()
            .SelectMany(team => team.Registrations.Select(registration => registration.League))
            .Concat(entities.OfType<Contracts.League>())
            .Distinct();
        Save([_club, _otherClub, _association, _previous, _current, .. leagues, .. entities.Where(entity => entity is not Contracts.League)]);
    }

    private Team Load(string name)
    {
        using var session = Database.OpenSession();
        var team = session.Query<Team>().Fetch(t => t.Club).Single(t => t.Name == name);
        foreach (var registration in team.Registrations)
        {
            NHibernate.NHibernateUtil.Initialize(registration.League);
            foreach (var right in registration.PlayingRights)
            {
                NHibernate.NHibernateUtil.Initialize(right.Player);
            }
        }
        return team;
    }
}
