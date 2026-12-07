using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.GameSystems;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the area "Results" and the score bar of the report page with a stored report of <see cref="MatchReportTestData"/>
/// (120 throws, 4 players, complete line-up)
/// </summary>
public class ResultsViewModelTests : DatabaseTestBase
{
    private readonly MatchReportTestData _data = new();
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 15, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly Guid _reportId;

    public ResultsViewModelTests()
    {
        var report = _data.CreateReportWithLineUp();
        var entities = new List<object> { _data.Association, _data.HostClub, _data.GuestClub, _data.Season, _data.League };
        entities.AddRange(_data.HostPlayers);
        entities.AddRange(_data.GuestPlayers);
        entities.AddRange([_data.HostTeam, _data.GuestTeam, report]);
        Save([.. entities]);
        _reportId = report.Id;
    }

    [Fact]
    public void Open_LineUpWithoutResults_CardsPerDuelAndEmptyScore()
    {
        var page = Open();
        var results = page.Results;

        Assert.True(results.HasPlayers);
        Assert.True(results.HasSetPoints);
        Assert.Equal([1, 2, 3, 4], results.Duels.Select(duel => duel.Number));
        Assert.Equal(4, results.Duels[0].Host.Lanes.Count);
        Assert.Equal("Spieler1 Heim", results.Duels[0].Host.Names);
        Assert.Equal("0/32", results.Progress);
        Assert.False(results.IsComplete);
        Assert.True(results.Duels[0].Host.CanSetDidNotPlay);
        Assert.Null(page.ScoreBar.Difference);
        Assert.Equal("ScoreBar.IntermediateMatchPoints", page.ScoreBar.ScoreLabel?.Get(_localizer));
    }

    [Fact]
    public void LaneInput_CompleteAndValid_StoredAndScoreUpdated()
    {
        var page = Open();
        var host = page.Results.Duels[0].Host.Lanes[0];
        var guest = page.Results.Duels[0].Guest.Lanes[0];

        Enter(host, "100", "150", "1");
        Enter(guest, "95", "140", "2");

        Assert.Equal(new LaneResult(100, 150, 1), LoadReport().HostTeam.GetPosition(1).GetLaneResult(1));
        Assert.Equal("50", host.ClearingPins);
        Assert.True(host.IsSetWon);
        Assert.Equal("2/32", page.Results.Progress);
        Assert.Equal("MatchReportView.HostLeads", page.ScoreBar.Difference?.Get(_localizer));
        Assert.Equal("MatchReportView.HostLeads", page.Results.Duels[0].Difference?.Get(_localizer));
        Assert.False(page.Results.Duels[0].Host.CanSetDidNotPlay);
    }

    [Fact]
    public void LaneInput_Incomplete_NotStoredAndShownAsPending()
    {
        var page = Open();
        var lane = page.Results.Duels[1].Guest.Lanes[2];

        lane.FullPins = "100";
        lane.TotalPins = "150";

        Assert.Null(LoadReport().GuestTeam.GetPosition(2).GetLaneResult(3));
        Assert.True(page.Results.HasPendingInput);
        Assert.Equal("100", lane.FullPins);
        var message = Assert.Single(page.Results.Duels[1].Guest.Messages);
        Assert.True(message.IsHint);
    }

    [Fact]
    public void LaneInput_Invalid_NotStoredAndErrorCounted()
    {
        var page = Open();
        var lane = page.Results.Duels[0].Host.Lanes[0];

        Enter(lane, "100", "90", "0");

        Assert.Null(LoadReport().HostTeam.GetPosition(1).GetLaneResult(1));
        Assert.True(lane.IsTotalPinsInvalid);
        Assert.Equal(1, page.Results.ErrorCount);
        Assert.True(Assert.Single(page.Results.Duels[0].Host.Messages).IsError);
    }

    [Fact]
    public void LaneInput_AllValuesCleared_StoredLaneRemoved()
    {
        var page = Open();
        var lane = page.Results.Duels[0].Host.Lanes[0];
        Enter(lane, "100", "150", "1");

        Enter(lane, "", "", "");

        Assert.Null(LoadReport().HostTeam.GetPosition(1).GetLaneResult(1));
        Assert.Equal("0/32", page.Results.Progress);
    }

    [Fact]
    public void LaneInput_UnusualValue_StoredWithWarning()
    {
        var page = Open();
        var lane = page.Results.Duels[0].Host.Lanes[0];

        Enter(lane, "40", "50", "0");

        Assert.NotNull(LoadReport().HostTeam.GetPosition(1).GetLaneResult(1));
        Assert.True(lane.IsTotalPinsUnusual);
        Assert.Equal(1, page.Results.WarningCount);
        Assert.True(Assert.Single(page.Results.Duels[0].Host.Messages).IsWarning);
    }

    [Fact]
    public void DidNotPlayCommand_Player_ZeroOnEveryLane()
    {
        var page = Open();
        var side = page.Results.Duels[3].Guest;

        side.DidNotPlayCommand.Execute(side);

        var position = LoadReport().GuestTeam.GetPosition(4);
        Assert.All(Enumerable.Range(1, 4), lane => Assert.Equal(LaneResult.Zero, position.GetLaneResult(lane)));
        Assert.Equal(["0", "0", "0", "0"], side.Lanes.Select(lane => lane.TotalPins));
        Assert.False(side.CanSetDidNotPlay);
    }

    [Fact]
    public void Open_AllResultsEntered_FinalScoreAndComplete()
    {
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Sample4PlayersHost);
            MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample4PlayersGuest);
        });

        var page = Open();

        Assert.True(page.Results.IsComplete);
        Assert.Equal("32/32", page.Results.Progress);
        Assert.Equal("ScoreBar.FinalScore", page.ScoreBar.ScoreLabel?.Get(_localizer));
        Assert.NotNull(page.ScoreBar.HostAdditionalMatchPoints);
        Assert.NotNull(page.Results.Duels[0].MatchPoints);
        Assert.NotNull(page.Results.Duels[0].Host.Placement);
    }

    [Fact]
    public void Open_DrawWithoutSuddenVictory_NoCard()
    {
        EnterDraw(suddenVictory: false);

        var results = Open().Results;

        Assert.False(results.HasSuddenVictory);
        Assert.Empty(results.SuddenVictoryRounds);
        Assert.Equal("32/32", results.Progress);
    }

    [Fact]
    public void Open_DrawWithSuddenVictory_CardWithRowAndOpenInBadge()
    {
        EnterDraw();

        var page = Open();
        var results = page.Results;

        Assert.True(results.HasSuddenVictory);
        Assert.Equal("ResultsView.SuddenVictoryRound", Assert.Single(results.SuddenVictoryRounds).Label.Get(_localizer));
        Assert.True(results.SuddenVictoryRounds[0].IsEditable);
        Assert.Equal("32/33", results.Progress);
        Assert.False(results.IsComplete);
        Assert.Null(results.SuddenVictoryWinner);
        Assert.Equal("MatchReportView.SuddenVictoryOpen", page.ScoreBar.ScoreLabel?.Get(_localizer));
    }

    [Fact]
    public void SuddenVictoryInput_Equal_StoredAndNextRow()
    {
        EnterDraw();
        var results = Open().Results;
        var row = results.SuddenVictoryRounds[0];

        row.HostPins = "20";
        row.GuestPins = "20";

        Assert.Equal([(20, 20)], LoadReport().SuddenVictoryRounds.Select(s => (s.HostPins, s.GuestPins)));
        Assert.Same(row, results.SuddenVictoryRounds[0]);
        Assert.Equal(2, results.SuddenVictoryRounds.Count);
        Assert.Equal("32/33", results.Progress);
        Assert.Null(results.SuddenVictoryHostPins);
    }

    [Fact]
    public void SuddenVictoryInput_Decided_WinnerShownAndComplete()
    {
        EnterDraw();
        var page = Open();
        var results = page.Results;
        var row = results.SuddenVictoryRounds[0];

        row.HostPins = "25";
        row.GuestPins = "22";

        Assert.Single(results.SuddenVictoryRounds);
        Assert.True(row.IsHostWinner);
        Assert.Equal("ResultsView.SuddenVictoryWinner", results.SuddenVictoryWinner?.Get(_localizer));
        Assert.Equal("33/33", results.Progress);
        Assert.True(results.IsComplete);
        Assert.Equal("ScoreBar.SuddenVictoryScore", page.ScoreBar.ScoreLabel?.Get(_localizer));
    }

    [Fact]
    public void SuddenVictoryInput_SecondRoundDecided_SumOfBothRoundsShown()
    {
        EnterDraw();
        var results = Open().Results;
        results.SuddenVictoryRounds[0].HostPins = "20";
        results.SuddenVictoryRounds[0].GuestPins = "20";

        results.SuddenVictoryRounds[1].HostPins = "18";
        results.SuddenVictoryRounds[1].GuestPins = "25";

        Assert.Equal((38, 45), (results.SuddenVictoryHostPins, results.SuddenVictoryGuestPins));
        Assert.True(results.SuddenVictoryRounds[1].IsGuestWinner);
        Assert.True(results.IsComplete);
    }

    [Fact]
    public void SuddenVictoryInput_OnlyHostPins_PendingNotStored()
    {
        EnterDraw();
        var results = Open().Results;

        results.SuddenVictoryRounds[0].HostPins = "25";

        Assert.Empty(LoadReport().SuddenVictoryRounds);
        Assert.True(results.HasPendingInput);
        Assert.Single(results.GetPendingInput());
    }

    [Fact]
    public void SuddenVictoryInput_DecidedByCorrectingLastRound_PendingNextRowRemoved()
    {
        EnterDraw();
        var results = Open().Results;
        results.SuddenVictoryRounds[0].HostPins = "20";
        results.SuddenVictoryRounds[0].GuestPins = "20";
        results.SuddenVictoryRounds[1].HostPins = "25";

        results.SuddenVictoryRounds[0].GuestPins = "22";

        Assert.Single(results.SuddenVictoryRounds);
        Assert.False(results.HasPendingInput);
    }

    [Fact]
    public void SuddenVictoryInput_TooManyPins_ErrorNotStored()
    {
        EnterDraw();
        var results = Open().Results;
        var row = results.SuddenVictoryRounds[0];

        row.HostPins = "55";
        row.GuestPins = "20";

        Assert.Empty(LoadReport().SuddenVictoryRounds);
        Assert.Equal("ValidationError.SuddenVictoryPinsOutOfRange", row.Error?.Get(_localizer));
        Assert.Equal(1, results.ErrorCount);
        Assert.Equal("55", row.HostPins);
    }

    [Fact]
    public void SuddenVictoryInput_LastCleared_Removed()
    {
        EnterDraw();
        var results = Open().Results;
        var row = results.SuddenVictoryRounds[0];
        row.HostPins = "25";
        row.GuestPins = "22";

        row.HostPins = null;
        row.GuestPins = null;

        Assert.Empty(LoadReport().SuddenVictoryRounds);
        Assert.Single(results.SuddenVictoryRounds);
        Assert.False(results.HasPendingInput);
    }

    [Fact]
    public void SuddenVictoryInput_EarlierOneCleared_ErrorNotRemoved()
    {
        EnterDraw();
        var results = Open().Results;
        var first = results.SuddenVictoryRounds[0];
        first.HostPins = "20";
        first.GuestPins = "20";
        results.SuddenVictoryRounds[1].HostPins = "25";
        results.SuddenVictoryRounds[1].GuestPins = "22";

        first.HostPins = null;
        first.GuestPins = null;

        Assert.Equal(2, LoadReport().SuddenVictoryRounds.Count);
        Assert.Equal("ResultsView.SuddenVictoryNotLast", first.Error?.Get(_localizer));
    }

    [Fact]
    public void SuddenVictoryInput_LastClearedWithPendingNextRow_NextRowDiscarded()
    {
        EnterDraw();
        var results = Open().Results;
        var first = results.SuddenVictoryRounds[0];
        first.HostPins = "20";
        first.GuestPins = "20";
        results.SuddenVictoryRounds[1].HostPins = "25";

        first.HostPins = null;
        first.GuestPins = null;

        Assert.Empty(LoadReport().SuddenVictoryRounds);
        Assert.Same(first, Assert.Single(results.SuddenVictoryRounds));
        Assert.False(results.HasPendingInput);
    }

    [Fact]
    public void Open_SuddenVictoryPinsTooHighAfterLaneCountLowered_WarningShownAndCounted()
    {
        EnterDraw();
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            report.LaneCount = 4;
            report.AddSuddenVictoryRound(54, 50);
            report.LaneCount = 2;
        });

        var results = Open().Results;

        Assert.Equal("WarningCode.SuddenVictoryPinsTooHigh", results.SuddenVictoryPinsWarning?.Get(_localizer));
        Assert.Equal(1, results.WarningCount);
    }

    [Fact]
    public void RemoveSuddenVictoryRoundsCommand_LeftFromCorrectedResult_Removed()
    {
        EnterDraw();
        var page = Open();
        var results = page.Results;
        results.SuddenVictoryRounds[0].HostPins = "25";
        results.SuddenVictoryRounds[0].GuestPins = "22";
        Enter(results.Duels[0].Host.Lanes[0], "60", "95", "1");
        Assert.True(results.IsSuddenVictoryLeftOver);
        Assert.False(results.SuddenVictoryRounds[0].IsEditable);

        results.RemoveSuddenVictoryRoundsCommand.Execute(null);

        Assert.Empty(LoadReport().SuddenVictoryRounds);
        Assert.False(results.HasSuddenVictory);
    }

    [Fact]
    public async Task LeavePage_PendingInputCorrect_StaysInResults()
    {
        var page = Open();
        page.SelectedArea = MatchReportArea.Game;
        page.Results.Duels[0].Host.Lanes[0].FullPins = "100";

        var left = await _navigation.GoBackAsync();

        Assert.False(left);
        Assert.Equal("UnsavedChangesMessageBox.Title", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        Assert.Equal(MatchReportArea.Results, page.SelectedArea);
        Assert.Equal("100", page.Results.Duels[0].Host.Lanes[0].FullPins);
    }

    [Fact]
    public async Task LeavePage_PendingInputDiscarded_Left()
    {
        var page = Open();
        page.Results.Duels[0].Host.Lanes[0].FullPins = "100";
        _dialogs.Answer = messageBox => messageBox.Buttons.Single(button => button.IsDestructive);

        var left = await _navigation.GoBackAsync();

        Assert.True(left);
        Assert.False(page.Results.HasPendingInput);
    }

    [Fact]
    public async Task LineUpChanged_PlayerRemoved_ResultCardsUpdated()
    {
        var page = Open();

        await page.LineUp.RemovePlayerCommand.ExecuteAsync(page.LineUp.Teams[1].Positions[3]);

        var side = page.Results.Duels[3].Guest;
        Assert.True(side.IsEmpty);
        Assert.True(side.CanShowLineUp);
        Assert.Equal("0/28", page.Results.Progress);
        side.ShowLineUpCommand.Execute(null);
        Assert.Equal(MatchReportArea.LineUp, page.SelectedArea);
    }

    [Fact]
    public async Task LineUpChanged_PendingInputOnOtherPosition_InputKept()
    {
        var page = Open();
        var lane = page.Results.Duels[0].Host.Lanes[1];
        lane.FullPins = "100";
        lane.TotalPins = "150";

        await page.LineUp.RemovePlayerCommand.ExecuteAsync(page.LineUp.Teams[1].Positions[3]);

        Assert.Same(lane, page.Results.Duels[0].Host.Lanes[1]);
        Assert.Equal(("100", "150"), (lane.FullPins, lane.TotalPins));
        Assert.True(page.Results.HasPendingInput);
    }

    [Fact]
    public async Task LineUpChanged_PendingInputOnEmptiedPosition_InputDiscarded()
    {
        var page = Open();
        var lane = page.Results.Duels[3].Guest.Lanes[0];
        lane.FullPins = "100";

        await page.LineUp.RemovePlayerCommand.ExecuteAsync(page.LineUp.Teams[1].Positions[3]);

        Assert.Null(lane.FullPins);
        Assert.False(page.Results.HasPendingInput);
    }

    [Fact]
    public async Task RefreshMasterData_PlayerRenamed_NameOnCardUpdated()
    {
        var page = Open();
        InTransaction(session => session.Get<Player>(_data.HostPlayers[0].Id).LastName = "Heimann");

        await page.Game.RefreshMasterDataCommand.ExecuteAsync(null);

        Assert.Equal("Spieler1 Heimann", page.Results.Duels[0].Host.Names);
    }

    private MatchReportViewModel Open()
    {
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);
        _navigation.Start(start);
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time);
        page.ReportId = _reportId;
        page.SelectedArea = MatchReportArea.Results;
        _navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }

    /// <summary>
    /// the view hands the values over when a field is left, one after the other
    /// </summary>
    private static void Enter(ResultLaneRow lane, string full, string total, string misses)
    {
        lane.FullPins = full;
        lane.TotalPins = total;
        lane.Misses = misses;
    }

    /// <summary>
    /// both teams with the results of the sample host team: a draw with 3 : 3 MP and 8 : 8 SP
    /// </summary>
    private void EnterDraw(bool suddenVictory = true)
    {
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            report.SuddenVictory = suddenVictory;
            MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Sample4PlayersHost);
            MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample4PlayersHost);
        });
    }

    private MatchReport LoadReport()
    {
        using var session = Database.OpenSession();
        var report = session.Get<MatchReport>(_reportId);
        _ = report.Teams.SelectMany(team => team.Positions).SelectMany(position => position.Lanes).ToList();
        _ = report.Teams.SelectMany(team => team.Positions).SelectMany(position => position.Players).ToList();
        _ = report.SuddenVictoryRounds;
        return report;
    }
}
