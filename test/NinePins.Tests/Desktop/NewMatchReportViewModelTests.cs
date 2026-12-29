using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

public class NewMatchReportViewModelTests : DatabaseTestBase
{
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    // in the sports year 2026/2027
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 15, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly Association _association = TestData.Association();
    private readonly Season _previous = TestData.Season(2025);
    private readonly Season _current = TestData.Season(2026);
    private readonly Club _club = TestData.Club();
    private readonly Club _otherClub = TestData.Club("SG Eichberg");

    [Fact]
    public void Open_NoReport_LeaguesOfCurrentSeasonFirstPreselectedDateToday()
    {
        var landesklasse = League("Landesklasse", _current);
        var cup = League("TKV-Pokal", _current, GameSystem.Throws100, 4);
        SaveMasterData(landesklasse, cup, League("Kreisliga", _previous));

        var page = Open();

        Assert.Equal(["Landesklasse (TKX)", "TKV-Pokal (TKX)"], page.Leagues.Select(league => league.Name));
        Assert.Equal(landesklasse.Id, page.League?.Id);
        Assert.False(page.IsLeagueFromLastReport);
        Assert.Equal("NewMatchReportView.LeagueSeason", page.LeagueHint?.Get(_localizer));
        Assert.Equal(new DateTime(2026, 11, 15), page.Date);
        Assert.Equal(MatchKind.LeagueMatch, page.MatchType.Value);
        Assert.Null(page.MatchDay);
        Assert.Null(page.LastMatchDay);
        Assert.Equal(GameSystem.Throws120, page.GameSystem.Value);
        Assert.Equal(6, page.PlayersPerTeam);
        Assert.False(page.IsGameSystemCustomized);
    }

    [Fact]
    public void League_Changed_MatchTypeOfLeague()
    {
        var landesklasse = League("Landesklasse", _current);
        var cup = League("TKV-Pokal", _current);
        cup.MatchType = MatchKind.CupMatch;
        SaveMasterData(landesklasse, cup);
        var page = Open();
        page.MatchType = Choice<MatchKind>.For(MatchKind.InternationalMatch);

        page.League = page.Leagues.Single(league => league.Id == cup.Id);
        Assert.Equal(MatchKind.CupMatch, page.MatchType.Value);
        page.League = page.Leagues.Single(league => league.Id == landesklasse.Id);
        Assert.Equal(MatchKind.LeagueMatch, page.MatchType.Value);
    }

    [Fact]
    public void Open_NoLeague_NoLeagueAndNoTooFewTeamsHint()
    {
        var page = Open();

        Assert.Empty(page.Leagues);
        Assert.Null(page.League);
        Assert.False(page.HasTooFewTeams);
    }

    [Fact]
    public void Open_TeamsRegistered_ActiveTeamsOfLeagueSortedByName()
    {
        var landesklasse = League("Landesklasse", _current);
        var second = Team("KSV Musterstadt II", _club, landesklasse);
        var first = Team("KSV Musterstadt I", _club, landesklasse);
        var archived = Team("KSV Musterstadt III", _club, landesklasse);
        archived.Archive(DateTime.UtcNow);
        var otherLeague = Team("SG Eichberg I", _otherClub, League("Verbandsliga", _current));
        SaveMasterData(second, first, archived, otherLeague);

        var page = Open();

        Assert.Equal(["KSV Musterstadt I", "KSV Musterstadt II"], page.Teams.Select(team => team.Name));
        Assert.Null(page.HostTeam);
        Assert.Null(page.GuestTeam);
        Assert.False(page.HasTooFewTeams);
    }

    [Fact]
    public void Open_OneTeamRegistered_TooFewTeams()
    {
        var landesklasse = League("Landesklasse", _current);
        SaveMasterData(Team("KSV Musterstadt I", _club, landesklasse));

        var page = Open();

        Assert.True(page.HasTooFewTeams);
    }

    [Fact]
    public void Open_Reports_PreselectsLeagueAndHostOfLastReportAndNextMatchDay()
    {
        var landesklasse = League("Landesklasse", _current);
        var kreisliga = League("Kreisliga", _current);
        var host = Team("KSV Musterstadt I", _club, landesklasse, kreisliga);
        var guest = Team("SG Eichberg I", _otherClub, landesklasse, kreisliga);
        SaveMasterData(host, guest);
        // the last report by date is in the Landesklasse; its last host is the guest of the earlier report
        SaveReport(kreisliga, host, guest, new DateOnly(2026, 11, 7), matchDay: 3);
        SaveReport(landesklasse, host, guest, new DateOnly(2026, 10, 31), matchDay: 4);
        SaveReport(landesklasse, guest, host, new DateOnly(2026, 11, 8), matchDay: 2);

        var page = Open();

        Assert.Equal(landesklasse.Id, page.League?.Id);
        Assert.True(page.IsLeagueFromLastReport);
        Assert.Equal(
            "NewMatchReportView.LeagueSeason · NewMatchReportView.LeagueFromLastReport",
            page.LeagueHint?.Get(_localizer));
        Assert.Equal(guest.Id, page.HostTeam?.Id);
        Assert.True(page.IsHostTeamFromLastReport);
        Assert.Null(page.GuestTeam);
        Assert.Equal(4, page.LastMatchDay);
        Assert.Equal(5, page.MatchDay);
    }

    [Fact]
    public void Open_LastReportInPreviousSeason_PreselectsLeagueWithSameName()
    {
        var oldLeague = League("Landesklasse", _previous);
        var newLeague = League("Landesklasse", _current);
        var host = Team("KSV Musterstadt I", _club, oldLeague, newLeague);
        var guest = Team("SG Eichberg I", _otherClub, oldLeague, newLeague);
        SaveMasterData(League("Bezirksliga", _current), host, guest);
        SaveReport(oldLeague, host, guest, new DateOnly(2026, 5, 2), matchDay: 18);

        var page = Open();

        Assert.Equal(newLeague.Id, page.League?.Id);
        Assert.True(page.IsLeagueFromLastReport);
        // the reports of the previous season give no defaults
        Assert.Null(page.HostTeam);
        Assert.Null(page.MatchDay);
    }

    [Fact]
    public void League_Changed_TeamsHostMatchDayAndGameSystemOfThatLeague()
    {
        var landesklasse = League("Landesklasse", _current);
        var cup = League("TKV-Pokal", _current, GameSystem.Throws100, 4);
        var host = Team("KSV Musterstadt I", _club, landesklasse, cup);
        var guest = Team("SG Eichberg I", _otherClub, landesklasse);
        SaveMasterData(host, guest);
        SaveReport(landesklasse, host, guest, new DateOnly(2026, 11, 7), matchDay: 4);
        var page = Open();
        page.GuestTeam = page.Teams.Single(team => team.Id == guest.Id);
        page.CustomizeGameSystemCommand.Execute(null);

        page.League = page.Leagues.Single(league => league.Id == cup.Id);

        Assert.False(page.IsLeagueFromLastReport);
        Assert.Equal([host.Id], page.Teams.Select(team => team.Id));
        Assert.Null(page.HostTeam);
        Assert.False(page.IsHostTeamFromLastReport);
        Assert.Null(page.GuestTeam);
        Assert.Null(page.MatchDay);
        Assert.Equal(GameSystem.Throws100, page.GameSystem.Value);
        Assert.Equal(4, page.PlayersPerTeam);
        Assert.False(page.IsGameSystemCustomized);
        Assert.True(page.HasTooFewTeams);
    }

    [Fact]
    public void HostTeam_ChangedByUser_NoLongerFromLastReport()
    {
        var landesklasse = League("Landesklasse", _current);
        var host = Team("KSV Musterstadt I", _club, landesklasse);
        var guest = Team("SG Eichberg I", _otherClub, landesklasse);
        SaveMasterData(host, guest);
        SaveReport(landesklasse, host, guest, new DateOnly(2026, 11, 7));
        var page = Open();

        page.HostTeam = page.Teams.Single(team => team.Id == guest.Id);

        Assert.False(page.IsHostTeamFromLastReport);
    }

    [Fact]
    public void GameSystem_200Throws_SixPlayers()
    {
        SaveMasterData(League("Freundschaftsspiel", _current, GameSystem.Throws120, 4));
        var page = Open();
        page.CustomizeGameSystemCommand.Execute(null);

        page.GameSystem = Choice<GameSystem>.For(GameSystem.Throws200);

        Assert.True(page.IsGameSystemCustomized);
        Assert.Equal([6], page.PlayersPerTeamChoices);
        Assert.Equal(6, page.PlayersPerTeam);
    }

    [Fact]
    public async Task CreateCommand_NothingChosen_ErrorsAndNothingStored()
    {
        SaveMasterData(League("Landesklasse", _current));
        var page = Open();
        page.Date = null;

        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.MatchReportHostTeamRequired", page.HostTeamError?.Get(_localizer));
        Assert.Equal("ValidationError.MatchReportGuestTeamRequired", page.GuestTeamError?.Get(_localizer));
        Assert.Equal("ValidationError.MatchReportDateRequired", page.DateError?.Get(_localizer));
        Assert.Null(page.LeagueError);
        Assert.Same(page, _navigation.CurrentPage);
        Assert.Empty(Query<MatchReport>());
    }

    [Fact]
    public async Task CreateCommand_NoLeague_LeagueError()
    {
        var page = Open();

        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.MatchReportLeagueRequired", page.LeagueError?.Get(_localizer));
    }

    [Fact]
    public async Task CreateCommand_HostIsGuest_GuestErrorClearedWhenHostChanged()
    {
        var landesklasse = League("Landesklasse", _current);
        var host = Team("KSV Musterstadt I", _club, landesklasse);
        var guest = Team("SG Eichberg I", _otherClub, landesklasse);
        SaveMasterData(host, guest);
        var page = Open();
        page.HostTeam = page.Teams.Single(team => team.Id == host.Id);
        page.GuestTeam = page.HostTeam;

        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal("ValidationError.HostAndGuestTeamSame", page.GuestTeamError?.Get(_localizer));
        page.HostTeam = page.Teams.Single(team => team.Id == guest.Id);
        Assert.Null(page.GuestTeamError);
    }

    [Fact]
    public async Task CreateCommand_ValidInput_StoresReportWithVenueAndOpensItInsteadOfThisPage()
    {
        var landesklasse = League("Landesklasse", _current);
        var host = Team("KSV Musterstadt I", _club, landesklasse);
        var guest = Team("SG Eichberg I", _otherClub, landesklasse);
        SaveMasterData(host, guest, new Venue("Kegelbahn am Markt", "Eichberg") { LaneCount = 4 });
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);
        _navigation.Start(start);
        await start.NewMatchReportCommand.ExecuteAsync(null);
        var page = Assert.IsType<NewMatchReportViewModel>(_navigation.CurrentPage);
        page.HostTeam = page.Teams.Single(team => team.Id == host.Id);
        page.GuestTeam = page.Teams.Single(team => team.Id == guest.Id);
        page.Date = new DateTime(2026, 11, 14);
        page.StartTime = "1305";
        page.MatchType = Choice<MatchKind>.For(MatchKind.CupMatch);
        page.MatchNumber = " LK-05-03 ";
        page.MatchDay = 5;

        await page.CreateCommand.ExecuteAsync(null);

        using (var session = Database.OpenSession())
        {
            var report = session.Query<MatchReport>().Single();
            Assert.Equal(landesklasse.Id, report.League.Id);
            Assert.Equal(host.Id, report.HostTeam.Team.Id);
            Assert.Equal(guest.Id, report.GuestTeam.Team.Id);
            Assert.Equal(new DateOnly(2026, 11, 14), report.Date);
            Assert.Equal(new TimeOnly(13, 5), report.StartTime);
            Assert.Equal(MatchKind.CupMatch, report.MatchType);
            Assert.Equal("LK-05-03", report.MatchNumber);
            Assert.Equal(5, report.MatchDay);
            Assert.Equal(GameSystem.Throws120, report.GameSystem);
            Assert.Equal(6, report.PlayersPerTeam);
            Assert.Equal("Kegelbahn am Markt", report.VenueName);
            Assert.Equal(4, report.LaneCount);
            Assert.Equal(MatchReportState.InProgress, report.State);
        }
        var reportPage = Assert.IsType<MatchReportViewModel>(_navigation.CurrentPage);
        Assert.Equal(MatchReportArea.LineUp, reportPage.SelectedArea);
        Assert.Equal("0/12", reportPage.LineUp.Progress);
        Assert.Equal("KSV Musterstadt I – SG Eichberg I", reportPage.Subtitle?.Get(_localizer));
        await _navigation.GoBackAsync();
        Assert.Same(start, _navigation.CurrentPage);
    }

    [Fact]
    public async Task CreateCommand_GameSystemCustomized_StoresGameSystemOfInput()
    {
        var friendly = League("Freundschaftsspiel", _current);
        var host = Team("KSV Musterstadt I", _club, friendly);
        var guest = Team("SG Eichberg I", _otherClub, friendly);
        SaveMasterData(host, guest);
        var page = Open();
        page.HostTeam = page.Teams.Single(team => team.Id == host.Id);
        page.GuestTeam = page.Teams.Single(team => team.Id == guest.Id);
        page.CustomizeGameSystemCommand.Execute(null);
        page.GameSystem = Choice<GameSystem>.For(GameSystem.Throws100);
        page.PlayersPerTeam = 4;

        await page.CreateCommand.ExecuteAsync(null);

        var report = Assert.Single(Query<MatchReport>());
        Assert.Equal(GameSystem.Throws100, report.GameSystem);
        Assert.Equal(4, report.PlayersPerTeam);
        Assert.Null(report.MatchDay);
        Assert.Null(report.StartTime);
        Assert.Null(report.VenueName);
    }

    [Fact]
    public async Task CreateCommand_StartTimeNoTime_ErrorUntilChangedAndNothingStored()
    {
        var landesklasse = League("Landesklasse", _current);
        var host = Team("KSV Musterstadt I", _club, landesklasse);
        var guest = Team("SG Eichberg I", _otherClub, landesklasse);
        SaveMasterData(host, guest);
        var page = Open();
        page.HostTeam = page.Teams.Single(team => team.Id == host.Id);
        page.GuestTeam = page.Teams.Single(team => team.Id == guest.Id);
        page.StartTime = "25:00";

        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal("GameDataView.TimeInvalid", page.StartTimeError?.Get(_localizer));
        Assert.Empty(Query<MatchReport>());
        page.StartTime = "13:00";
        Assert.Null(page.StartTimeError);
    }

    [Fact]
    public async Task CancelCommand_Execute_ReturnsToStartPage()
    {
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);
        _navigation.Start(start);
        await start.NewMatchReportCommand.ExecuteAsync(null);
        var page = Assert.IsType<NewMatchReportViewModel>(_navigation.CurrentPage);

        await page.CancelCommand.ExecuteAsync(null);

        Assert.Same(start, _navigation.CurrentPage);
        Assert.Empty(Query<MatchReport>());
    }

    private NewMatchReportViewModel Open()
    {
        var page = TestPages.CreateNewMatchReport(_navigation, Database, _dialogs, _time);
        _navigation.Start(page);
        return page;
    }

    private League League(string name, Season season, GameSystem gameSystem = GameSystem.Throws120, int playersPerTeam = 6) =>
        new(name, season, _association, LeagueCategory.Men, gameSystem, playersPerTeam);

    private static Team Team(string name, Club club, params League[] leagues)
    {
        var team = new Team(name, club);
        foreach (var league in leagues)
        {
            team.Register(league);
        }
        return team;
    }

    /// <summary>
    /// saves the clubs, the association, the seasons, the leagues and <paramref name="entities"/>
    /// </summary>
    private void SaveMasterData(params object[] entities)
    {
        var leagues = entities.OfType<Team>()
            .SelectMany(team => team.Registrations.Select(registration => registration.League))
            .Concat(entities.OfType<Contracts.League>())
            .Distinct();
        Save([_club, _otherClub, _association, _previous, _current, .. leagues, .. entities.Where(entity => entity is not Contracts.League)]);
    }

    private void SaveReport(League league, Team host, Team guest, DateOnly date, int? matchDay = null)
    {
        InTransaction(session =>
        {
            var report = new MatchReport(
                session.Get<League>(league.Id), league.GameSystem, league.PlayersPerTeam,
                session.Get<Team>(host.Id), session.Get<Team>(guest.Id), date)
            {
                MatchDay = matchDay,
            };
            session.Save(report);
        });
    }

    private List<T> Query<T>()
    {
        using var session = Database.OpenSession();
        return session.Query<T>().ToList();
    }
}
