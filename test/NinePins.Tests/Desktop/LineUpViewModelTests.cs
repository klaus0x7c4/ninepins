using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the area "Line-up" of the report page with a stored report: KSV Musterstadt I (host) against SG Eichberg I
/// in a league with 4 players per team
/// </summary>
public class LineUpViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 15, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly Club _club = TestData.Club();
    private readonly Club _otherClub = TestData.Club("SG Eichberg");
    private readonly League _league;
    private readonly Team _host;
    private readonly Team _secondTeam;
    private readonly Team _guest;
    private readonly Player _max;
    private readonly Player _erika;
    private readonly Player _karl;
    private readonly Player _archived;
    private readonly Player _otto;
    private readonly Guid _reportId;

    public LineUpViewModelTests()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        _league = new League("Landesklasse", season, association, LeagueCategory.Men, GameSystem.Throws120, 4);
        _host = new Team("KSV Musterstadt I", _club);
        _secondTeam = new Team("KSV Musterstadt II", _club);
        _guest = new Team("SG Eichberg I", _otherClub);
        _max = new Player("Max", "Mustermann", new DateOnly(1990, 5, 17), Gender.Male, _club) { PassNumber = "P-1" };
        _erika = new Player("Erika", "Beispiel", new DateOnly(1985, 2, 3), Gender.Female, _club);
        _karl = new Player("Karl", "Ersatz", new DateOnly(1992, 8, 1), Gender.Male, _club);
        _archived = new Player("Alfred", "Alt", new DateOnly(1950, 1, 1), Gender.Male, _club);
        _archived.Archive(DateTime.UtcNow);
        _otto = new Player("Otto", "Fremd", new DateOnly(1988, 4, 4), Gender.Male, _otherClub);
        var registration = _host.Register(_league);
        registration.GrantPlayingRight(_max);
        registration.GrantPlayingRight(_erika);
        _guest.Register(_league);
        _secondTeam.Register(_league).GrantPlayingRight(_karl);
        var report = new MatchReport(_league, GameSystem.Throws120, 4, _host, _guest, new DateOnly(2026, 11, 14));
        Save(_club, _otherClub, association, season, _league, _max, _erika, _karl, _archived, _otto, _host, _secondTeam, _guest, report);
        _reportId = report.Id;
    }

    [Fact]
    public void Open_NewReport_EmptyPositionsOfBothTeams()
    {
        var lineUp = Open();

        Assert.Equal([MatchSide.Host, MatchSide.Guest], lineUp.Teams.Select(team => team.Side));
        Assert.All(lineUp.Teams, team => Assert.Equal([1, 2, 3, 4], team.Positions.Select(position => position.Number)));
        Assert.All(lineUp.Teams.SelectMany(team => team.Positions), position => Assert.True(position.CanChoosePlayer));
        Assert.Equal("0/8", lineUp.Progress);
        Assert.False(lineUp.IsComplete);
        Assert.Equal("LineUpView.Substitutions", lineUp.Teams[0].Substitutions.Get(_localizer));
    }

    [Fact]
    public async Task ChoosePlayerCommand_Open_OffersPlayersOfLeagueStandInsAndOthers()
    {
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => null;

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 2));

        var selection = Assert.IsType<PlayerSelectionViewModel>(Assert.Single(_dialogs.ShownDialogs));
        Assert.Equal("KSV Musterstadt I · Landesklasse", selection.Subheading);
        Assert.False(selection.IsSubstitute);
        Assert.Equal(["Erika Beispiel", "Max Mustermann"], selection.EligiblePlayers.Select(player => player.FullName));
        var standIn = Assert.Single(selection.StandInPlayers);
        Assert.Equal(("Karl Ersatz", "KSV Musterstadt II"), (standIn.FullName, standIn.Detail));
        selection.SearchText = "fremd";
        var other = Assert.Single(selection.OtherPlayers);
        Assert.Equal(("Otto Fremd", "SG Eichberg"), (other.FullName, other.Detail));
    }

    [Fact]
    public async Task ChoosePlayerCommand_PlayerChosen_StoredWithAgeGroupAndShown()
    {
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_max.Id, null, null, false);

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 2));

        var stored = LoadReport().HostTeam.GetPosition(2).StartingPlayer;
        Assert.NotNull(stored);
        Assert.Equal(_max.Id, stored.Player.Id);
        Assert.NotNull(stored.AgeGroupName);
        var shown = Position(lineUp, MatchSide.Host, 2);
        Assert.Equal("Max Mustermann", shown.Player?.Name);
        Assert.False(shown.Player?.HasNoPlayingRight);
        Assert.True(shown.CanAddSubstitute);
        Assert.Equal("1/8", lineUp.Progress);
    }

    [Fact]
    public async Task ChoosePlayerCommand_StandIn_StoredWithMarker()
    {
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_karl.Id, StandInMarker.FromHigherTeam, null, false);

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        Assert.Equal(StandInMarker.FromHigherTeam, LoadReport().HostTeam.GetPosition(1).StartingPlayer?.StandIn);
        var shown = Position(lineUp, MatchSide.Host, 1).Player;
        Assert.Equal("[OE]", shown?.StandIn);
        Assert.False(shown?.HasNoPlayingRight);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ChoosePlayerCommand_Open_SelectionMarksStandInsAsTheAssociation(bool markStandIns)
    {
        InTransaction(session => session.Get<Association>(_league.Association.Id).MarkStandIns = markStandIns);
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => null;

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        var selection = Assert.IsType<PlayerSelectionViewModel>(Assert.Single(_dialogs.ShownDialogs));
        Assert.Equal(markStandIns, selection.MarkStandIns);
    }

    [Fact]
    public async Task ChoosePlayerCommand_UnmarkedStandIn_StoredWithoutTagAndNoPlayingRightWarning()
    {
        // the association does not mark stand-ins (Q112): still a stand-in, so no warning
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_karl.Id, StandInMarker.Unmarked, null, false);

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        Assert.Equal(StandInMarker.Unmarked, LoadReport().HostTeam.GetPosition(1).StartingPlayer?.StandIn);
        var shown = Position(lineUp, MatchSide.Host, 1).Player;
        Assert.Null(shown?.StandIn);
        Assert.Null(shown?.StandInHint);
        Assert.False(shown?.HasNoPlayingRight);
    }

    [Fact]
    public async Task ChoosePlayerCommand_PlayerOfOtherClub_NoPlayingRightShown()
    {
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_otto.Id, null, null, false);

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        Assert.True(Position(lineUp, MatchSide.Host, 1).Player?.HasNoPlayingRight);
    }

    [Fact]
    public async Task ChoosePlayerCommand_PlayerLinedUpOnOtherPosition_ShownAsUsed()
    {
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_max.Id, null, null, false);
        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));
        _dialogs.DialogAnswer = _ => null;

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 2));

        var selection = Assert.IsType<PlayerSelectionViewModel>(_dialogs.ShownDialogs[^1]);
        var max = selection.EligiblePlayers.Single(player => player.Id == _max.Id);
        Assert.Equal("PlayerSelectionView.UsedAsPlayer", max.UsedAt?.Get(_localizer));
    }

    [Fact]
    public async Task ChoosePlayerCommand_Cancelled_NothingStored()
    {
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => null;

        await lineUp.ChoosePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Guest, 1));

        Assert.True(LoadReport().GuestTeam.GetPosition(1).IsEmpty);
        Assert.Empty(_dialogs.Shown);
    }

    [Fact]
    public async Task ChooseSubstituteCommand_FromThrow_StoredAndRemarkAppended()
    {
        SetUpPlayer(1, _max);
        InTransaction(session => session.Get<MatchReport>(_reportId).Remarks = "Bahn 3 ab 14:10 gesperrt.");
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_erika.Id, null, 61, true);

        await lineUp.ChooseSubstituteCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        var selection = Assert.IsType<PlayerSelectionViewModel>(Assert.Single(_dialogs.ShownDialogs));
        Assert.Equal("Max Mustermann", selection.ReplacedPlayerName);
        var report = LoadReport();
        Assert.Equal(_erika.Id, report.HostTeam.GetPosition(1).Substitute?.Player.Id);
        Assert.Equal("Bahn 3 ab 14:10 gesperrt.\nErika Beispiel für Max Mustermann ab Wurf 61.", report.Remarks);
        Assert.Equal("LineUpView.RemarkAppended", lineUp.Notice?.Get(_localizer));
        Assert.Equal("Erika Beispiel", Position(lineUp, MatchSide.Host, 1).Substitute?.Name);
    }

    [Fact]
    public async Task ChooseSubstituteCommand_InWarmUp_WarmUpRemarkAppended()
    {
        SetUpPlayer(1, _max);
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_erika.Id, null, null, true, InWarmUp: true);

        await lineUp.ChooseSubstituteCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        var report = LoadReport();
        Assert.Equal(_erika.Id, report.HostTeam.GetPosition(1).Substitute?.Player.Id);
        Assert.Equal("Erika Beispiel für Max Mustermann in der Einspielzeit.", report.Remarks);
    }

    [Fact]
    public async Task ChooseSubstituteCommand_RemarkWithoutThrowOrWarmUp_RemarksUnchanged()
    {
        SetUpPlayer(1, _max);
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_erika.Id, null, null, true);

        await lineUp.ChooseSubstituteCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        Assert.Equal(_erika.Id, LoadReport().HostTeam.GetPosition(1).Substitute?.Player.Id);
        Assert.Null(LoadReport().Remarks);
    }

    [Fact]
    public async Task ChooseSubstituteCommand_RemarksTooLong_StoredWithoutRemark()
    {
        SetUpPlayer(1, _max);
        var remarks = new string('x', MatchReport.MaxRemarksLength);
        InTransaction(session => session.Get<MatchReport>(_reportId).Remarks = remarks);
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_erika.Id, null, 61, true);

        await lineUp.ChooseSubstituteCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        var report = LoadReport();
        Assert.Equal(_erika.Id, report.HostTeam.GetPosition(1).Substitute?.Player.Id);
        Assert.Equal(remarks, report.Remarks);
        Assert.Empty(_dialogs.Shown);
        Assert.Equal("LineUpView.RemarkNotAppended", lineUp.Notice?.Get(_localizer));
    }

    [Fact]
    public async Task ChooseSubstituteCommand_WithoutRemark_RemarksUnchanged()
    {
        SetUpPlayer(1, _max);
        var lineUp = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_erika.Id, null, null, false);

        await lineUp.ChooseSubstituteCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        Assert.Null(LoadReport().Remarks);
        Assert.Null(lineUp.Notice);
    }

    [Fact]
    public async Task RemoveSubstituteCommand_RemarksEntered_RemovedAndReminded()
    {
        SetUpPlayer(1, _max, _erika);
        InTransaction(session => session.Get<MatchReport>(_reportId).Remarks = "Erika Beispiel für Max Mustermann ab Wurf 61.");
        var lineUp = Open();

        await lineUp.RemoveSubstituteCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        var report = LoadReport();
        Assert.Null(report.HostTeam.GetPosition(1).Substitute);
        Assert.Equal("Erika Beispiel für Max Mustermann ab Wurf 61.", report.Remarks);
        Assert.Equal("LineUpView.SubstituteRemoved", lineUp.Notice?.Get(_localizer));
    }

    [Fact]
    public async Task RemovePlayerCommand_NoResults_PositionEmpty()
    {
        SetUpPlayer(3, _max);
        var lineUp = Open();

        await lineUp.RemovePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 3));

        Assert.True(LoadReport().HostTeam.GetPosition(3).IsEmpty);
        Assert.True(Position(lineUp, MatchSide.Host, 3).CanChoosePlayer);
    }

    [Fact]
    public async Task RemovePlayerCommand_ResultsEntered_WarningAndKept()
    {
        SetUpPlayer(1, _max);
        InTransaction(session => session.Get<MatchReport>(_reportId).HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 150, 2)));
        var lineUp = Open();

        await lineUp.RemovePlayerCommand.ExecuteAsync(Position(lineUp, MatchSide.Host, 1));

        var message = Assert.Single(_dialogs.Shown);
        Assert.Equal("ValidationError.PlayerHasResults", message.Message.Get(_localizer));
        Assert.False(LoadReport().HostTeam.GetPosition(1).IsEmpty);
        Assert.Equal("Max Mustermann", Position(lineUp, MatchSide.Host, 1).Player?.Name);
    }

    [Fact]
    public void Open_TooManySubstitutions_Warning()
    {
        SetUpPlayer(1, _max, _erika);
        SetUpPlayer(2, _karl, _otto);
        var lineUp = Open();

        Assert.True(lineUp.Teams[0].HasTooManySubstitutions);
        Assert.False(lineUp.Teams[1].HasTooManySubstitutions);
    }

    [Fact]
    public void Open_EveryPositionFilled_Complete()
    {
        var guests = Enumerable.Range(1, 4)
            .Select(number => new Player("Gast", $"Spieler {number}", new DateOnly(1980 + number, 1, 1), Gender.Male, _otherClub))
            .ToList();
        Save([.. guests]);
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            var hosts = new[] { _max, _erika, _karl, _otto };
            for (var number = 1; number <= 4; number++)
            {
                report.HostTeam.GetPosition(number).SetPlayer(session.Get<Player>(hosts[number - 1].Id), []);
                report.GuestTeam.GetPosition(number).SetPlayer(session.Get<Player>(guests[number - 1].Id), []);
            }
        });

        var lineUp = Open();

        Assert.Equal("8/8", lineUp.Progress);
        Assert.True(lineUp.IsComplete);
    }

    private LineUpViewModel Open()
    {
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time);
        page.ReportId = _reportId;
        page.OnNavigatedTo();
        return page.LineUp;
    }

    private static LineUpPosition Position(LineUpViewModel lineUp, MatchSide side, int number)
    {
        return lineUp.Teams.Single(team => team.Side == side).Positions.Single(position => position.Number == number);
    }

    private void SetUpPlayer(int number, Player player, Player? substitute = null)
    {
        InTransaction(session =>
        {
            var position = session.Get<MatchReport>(_reportId).HostTeam.GetPosition(number);
            position.SetPlayer(session.Get<Player>(player.Id), []);
            if (substitute is not null)
            {
                position.SetSubstitute(session.Get<Player>(substitute.Id), []);
            }
        });
    }

    private MatchReport LoadReport()
    {
        using var session = Database.OpenSession();
        var report = session.Get<MatchReport>(_reportId);
        // load the line-up before the session is closed
        _ = report.Teams.SelectMany(team => team.Positions).SelectMany(position => position.Players).Select(player => player.Player.Id).ToList();
        return report;
    }
}
