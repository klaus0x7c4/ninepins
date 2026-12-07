using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the area "Game" of the report page with a stored report: KSV Musterstadt I (host) against SG Eichberg I in
/// the Landesklasse of the season 2026/27, venue with 4 lanes
/// </summary>
public class GameDataViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly NavigationService _navigation = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 15, 16, 42, 30, TimeSpan.FromHours(1)));
    private readonly Club _club = TestData.Club();
    private readonly League _league;
    private readonly League _cup;
    private readonly Team _host;
    private readonly Team _secondTeam;
    private readonly Team _guest;
    private readonly Player _max;
    private readonly Guid _reportId;

    public GameDataViewModelTests()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        var otherClub = TestData.Club("SG Eichberg");
        _league = new League("Landesklasse", season, association, LeagueCategory.Men, GameSystem.Throws120, 4);
        _cup = new League("Kreispokal", season, association, LeagueCategory.Men, GameSystem.Throws120, 4);
        _host = new Team("KSV Musterstadt I", _club);
        _secondTeam = new Team("KSV Musterstadt II", _club);
        _guest = new Team("SG Eichberg I", otherClub);
        _max = new Player("Max", "Mustermann", new DateOnly(1990, 5, 17), Gender.Male, _club);
        _host.Register(_league).GrantPlayingRight(_max);
        _secondTeam.Register(_league);
        _guest.Register(_league);
        var venue = new Venue("Kegelsportzentrum", "Musterstadt") { LaneCount = 4 };
        var report = MatchReport.CreateLeagueMatch(_league, _host, _guest, new DateOnly(2026, 11, 14), venue);
        Save(_club, otherClub, association, season, _league, _cup, _max, _host, _secondTeam, _guest, venue, report);
        _reportId = report.Id;
    }

    [Fact]
    public void Open_NewReport_ShowsHeaderDataAndVenue()
    {
        var game = Open().Game;

        Assert.True(game.IsEditable);
        Assert.Equal(["Kreispokal (TKX)", "Landesklasse (TKX)"], game.Leagues.Select(league => league.Name));
        Assert.Equal(_league.Id, game.League?.Id);
        Assert.Equal(["KSV Musterstadt I", "KSV Musterstadt II"], game.HostTeams.Select(team => team.Name));
        Assert.Equal(_host.Id, game.HostTeam?.Id);
        Assert.Equal(["KSV Musterstadt II", "SG Eichberg I"], game.GuestTeams.Select(team => team.Name));
        Assert.Equal(_guest.Id, game.GuestTeam?.Id);
        Assert.True(game.CanChangeHostTeam);
        Assert.Equal(new DateTime(2026, 11, 14), game.Date);
        Assert.Equal(string.Empty, game.StartTime);
        Assert.Equal("TKX", game.AssociationName);
        Assert.Equal("Kegelsportzentrum", game.VenueName);
        Assert.Equal(4, game.LaneCount);
        Assert.Equal(2, game.MissingCount);
        Assert.False(game.IsComplete);
        Assert.Null(game.DurationHint);
        Assert.False(game.ShowsRefreshSuggestion);
    }

    [Fact]
    public void StartTime_Typed_StoredAndFormatted()
    {
        var game = Open().Game;

        game.StartTime = "905";

        Assert.Equal(new TimeOnly(9, 5), LoadReport().StartTime);
        Assert.Equal("09:05", game.StartTime);
        Assert.Null(game.StartTimeError);
        Assert.Equal(1, game.MissingCount);
    }

    [Fact]
    public void StartTime_Cleared_Removed()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).StartTime = new TimeOnly(13, 0));
        var game = Open().Game;

        game.StartTime = " ";

        Assert.Null(LoadReport().StartTime);
        Assert.Equal(string.Empty, game.StartTime);
    }

    [Fact]
    public void StartTime_NoTime_ErrorAtFieldAndNotStored()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).StartTime = new TimeOnly(13, 0));
        var game = Open().Game;

        game.StartTime = "25:00";
        game.RefereeName = "Bernd Thiele";

        Assert.Equal(new TimeOnly(13, 0), LoadReport().StartTime);
        Assert.Equal("GameDataView.TimeInvalid", game.StartTimeError?.Get(_localizer));
        // showing the report after another change keeps the rejected input
        Assert.Equal("25:00", game.StartTime);
        Assert.True(game.HasPendingInput);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_RejectedTimeCorrect_StaysInArea()
    {
        var page = Open();
        page.SelectedArea = MatchReportArea.Results;
        page.Game.EndTime = "abc";
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsDefault);

        var canLeave = await page.OnNavigatingFromAsync();

        Assert.False(canLeave);
        Assert.Single(_dialogs.Shown);
        Assert.Equal(MatchReportArea.Game, page.SelectedArea);
        Assert.Equal("abc", page.Game.EndTime);
    }

    [Fact]
    public async Task OnNavigatingFromAsync_RejectedTimeDiscarded_StoredValueShown()
    {
        var page = Open();
        page.Game.EndTime = "abc";
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsDestructive);

        var canLeave = await page.OnNavigatingFromAsync();

        Assert.True(canLeave);
        Assert.Equal(string.Empty, page.Game.EndTime);
        Assert.Null(page.Game.EndTimeError);
        Assert.False(page.Game.HasPendingInput);
    }

    [Fact]
    public void SetEndTimeNowCommand_StartEntered_CurrentTimeStoredAndDurationShown()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).StartTime = new TimeOnly(14, 0));
        var game = Open().Game;

        game.SetEndTimeNowCommand.Execute(null);

        Assert.Equal(new TimeOnly(16, 42), LoadReport().EndTime);
        Assert.Equal("16:42", game.EndTime);
        Assert.True(game.IsComplete);
        Assert.Equal("GameDataView.Duration · GameDataView.PlayingTime", game.DurationHint?.Get(_localizer));
    }

    [Fact]
    public void Date_Changed_StoredAndRefreshSuggested()
    {
        var page = Open();

        page.Game.Date = new DateTime(2026, 11, 21);

        Assert.Equal(new DateOnly(2026, 11, 21), LoadReport().Date);
        Assert.True(page.Game.ShowsRefreshSuggestion);
        // a date in the future is unusual (Q65)
        Assert.Equal(["WarningCode.MatchDateInFuture"], page.Game.Warnings.Select(warning => warning.Get(_localizer)));
    }

    [Fact]
    public void Date_Cleared_ErrorAndNotStored()
    {
        var game = Open().Game;

        game.Date = null;

        Assert.Equal(new DateOnly(2026, 11, 14), LoadReport().Date);
        Assert.Equal("ValidationError.MatchReportDateRequired", game.DateError?.Get(_localizer));
    }

    [Fact]
    public void League_Changed_StoredWithItsNameAndTeamsKept()
    {
        var page = Open();

        page.Game.League = page.Game.Leagues.Single(league => league.Id == _cup.Id);

        var report = LoadReport();
        Assert.Equal(_cup.Id, report.League.Id);
        Assert.Equal("Kreispokal", report.LeagueName);
        Assert.True(page.Game.ShowsRefreshSuggestion);
        // no team is registered in the cup: the teams of the report stay selectable
        Assert.Equal(["KSV Musterstadt I"], page.Game.HostTeams.Select(team => team.Name));
        Assert.Equal(_host.Id, page.Game.HostTeam?.Id);
    }

    [Fact]
    public void HostTeam_Changed_StoredAndTitleUpdated()
    {
        var page = Open();

        page.Game.HostTeam = page.Game.HostTeams.Single(team => team.Id == _secondTeam.Id);

        var report = LoadReport();
        Assert.Equal(_secondTeam.Id, report.HostTeam.Team.Id);
        Assert.Equal("KSV Musterstadt II", report.HostTeam.TeamName);
        Assert.Equal("KSV Musterstadt II – SG Eichberg I", page.Teams);
        Assert.Equal("KSV Musterstadt II", page.ScoreBar.HostTeamName);
        Assert.DoesNotContain(page.Game.GuestTeams, team => team.Id == _secondTeam.Id);
    }

    [Fact]
    public void Open_PlayerLinedUp_TeamFixed()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).HostTeam.GetPosition(1).SetPlayer(session.Get<Player>(_max.Id), []));

        var game = Open().Game;

        Assert.True(game.IsHostTeamFixed);
        Assert.False(game.CanChangeHostTeam);
        Assert.Equal("KSV Musterstadt I", game.HostTeamName);
        Assert.True(game.CanChangeGuestTeam);
    }

    [Fact]
    public async Task LineUp_PlayerChosen_TeamFixedInGameArea()
    {
        var page = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_max.Id, null, null, false);

        await page.LineUp.ChoosePlayerCommand.ExecuteAsync(page.LineUp.Teams[0].Positions[0]);

        Assert.True(page.Game.IsHostTeamFixed);
    }

    [Fact]
    public async Task RefreshMasterDataCommand_TeamRenamed_NameCopiedAgain()
    {
        var page = Open();
        page.Game.Date = new DateTime(2026, 11, 13);
        InTransaction(session => session.Get<Team>(_host.Id).Name = "KSV Musterstadt 1");

        await page.Game.RefreshMasterDataCommand.ExecuteAsync(null);

        Assert.Equal("KSV Musterstadt 1", LoadReport().HostTeam.TeamName);
        Assert.Equal("KSV Musterstadt 1 – SG Eichberg I", page.Teams);
        Assert.False(page.Game.ShowsRefreshSuggestion);
        Assert.Equal("GameDataView.MasterDataRefreshed", page.Game.Notice?.Get(_localizer));
    }

    [Fact]
    public void DismissRefreshCommand_Suggested_Hidden()
    {
        var game = Open().Game;
        game.Date = new DateTime(2026, 11, 13);

        game.DismissRefreshCommand.Execute(null);

        Assert.False(game.ShowsRefreshSuggestion);
    }

    [Fact]
    public void Venue_Changed_StoredForThisReportOnly()
    {
        var game = Open().Game;

        game.VenueName = "Kegelhalle Nord";
        game.LaneCount = 6;
        game.LaneSurface = Choice<LaneSurface>.For(LaneSurface.Segment);

        var report = LoadReport();
        Assert.Equal(("Kegelhalle Nord", 6, LaneSurface.Segment), (report.VenueName, report.LaneCount, report.LaneSurface));
        Assert.Equal("Kegelhalle Nord, GameDataView.LaneCount.Other", game.VenueSummary?.Get(_localizer));
        using var session = Database.OpenSession();
        Assert.Equal("Kegelsportzentrum", session.Query<Venue>().Single().Name);
    }

    [Fact]
    public void SuddenVictory_Changed_Stored()
    {
        var game = Open().Game;
        Assert.True(game.CanHaveSuddenVictory);
        Assert.False(game.SuddenVictory);

        game.SuddenVictory = true;

        Assert.True(LoadReport().SuddenVictory);
    }

    [Fact]
    public void MatchNumberAndMatchDay_Changed_Stored()
    {
        var game = Open().Game;

        game.MatchNumber = " 4711 ";
        game.MatchDay = 7;
        game.MatchType = Choice<MatchKind>.For(MatchKind.CupMatch);

        var report = LoadReport();
        Assert.Equal(("4711", 7, MatchKind.CupMatch), (report.MatchNumber, report.MatchDay, report.MatchType));
        Assert.Equal("4711", game.MatchNumber);
    }

    [Fact]
    public void OnNavigatedTo_TeamRegisteredMeanwhile_TeamOffered()
    {
        var page = Open();
        InTransaction(session =>
        {
            var team = new Team("KSV Musterstadt III", session.Get<Club>(_club.Id));
            team.Register(session.Get<League>(_league.Id));
            session.Save(team);
        });

        page.OnNavigatedTo();

        Assert.Contains("KSV Musterstadt III", page.Game.HostTeams.Select(team => team.Name));
    }

    private MatchReportViewModel Open()
    {
        _navigation.Start(TestPages.CreateStart(_navigation, Database, _dialogs, _time));
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time);
        page.ReportId = _reportId;
        page.SelectedArea = MatchReportArea.Game;
        _navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }

    private MatchReport LoadReport()
    {
        using var session = Database.OpenSession();
        var report = session.Get<MatchReport>(_reportId);
        _ = report.Teams.Select(team => team.Team.Id).ToList();
        _ = report.League.Name;
        return report;
    }
}
