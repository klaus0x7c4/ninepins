using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.GameSystems;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the check, finishing, reopening and deleting in the area "Finish" with a stored report of 4 players per team
/// (120 throws), all players lined up
/// </summary>
public sealed class FinishCheckTests : DatabaseTestBase, IDisposable
{
    // finishing writes the PDF of the report
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "NinePins.Tests", $"FinishCheck-{Guid.NewGuid():N}"));
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly NavigationService _navigation = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 14, 16, 5, 0, TimeSpan.FromHours(1)));
    private readonly Guid _reportId;

    public FinishCheckTests()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        var club = TestData.Club();
        var otherClub = TestData.Club("SG Eichberg");
        var league = new League("Landesklasse", season, association, LeagueCategory.Men, GameSystem.Throws120, 4);
        var host = new Team("KSV Musterstadt I", club);
        var guest = new Team("SG Eichberg I", otherClub);
        var hostRegistration = host.Register(league);
        var guestRegistration = guest.Register(league);
        var report = new MatchReport(league, GameSystem.Throws120, 4, host, guest, new DateOnly(2026, 11, 14));
        var entities = new List<object> { club, otherClub, association, season, league };
        for (var number = 1; number <= 4; number++)
        {
            var hostPlayer = new Player("Heim", $"Spieler {number}", new DateOnly(1990, 1, number), Gender.Male, club);
            var guestPlayer = new Player("Gast", $"Spieler {number}", new DateOnly(1991, 1, number), Gender.Male, otherClub);
            hostRegistration.GrantPlayingRight(hostPlayer);
            guestRegistration.GrantPlayingRight(guestPlayer);
            report.HostTeam.GetPosition(number).SetPlayer(hostPlayer, []);
            report.GuestTeam.GetPosition(number).SetPlayer(guestPlayer, []);
            entities.Add(hostPlayer);
            entities.Add(guestPlayer);
        }
        entities.AddRange([host, guest, report]);
        Save([.. entities]);
        _reportId = report.Id;
    }

    void IDisposable.Dispose()
    {
        Dispose();
        if (Directory.Exists(_paths.DataDirectory))
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public void Open_NothingEntered_MissingDataListedWithTheirAreas()
    {
        var finish = Open().Finish;

        Assert.True(finish.IsInProgress);
        Assert.Equal(
            [
                ("ValidationError.ResultsIncomplete", MatchReportArea.Results),
                ("ValidationError.StartTimeRequired", MatchReportArea.Game),
                ("ValidationError.EndTimeRequired", MatchReportArea.Game),
                ("ValidationError.CaptainNameRequired", MatchReportArea.Finish),
            ],
            finish.Errors.Select(issue => (issue.Text.Get(_localizer), issue.Area)));
        Assert.False(finish.IsReady);
        Assert.Equal("GameDataView.MissingCount.Other", finish.Badge.Get(_localizer));
        Assert.True(finish.IsDeletable);
    }

    [Fact]
    public void Open_DrawWithSuddenVictoryUndecided_SuddenVictoryMissingInResults()
    {
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            report.SuddenVictory = true;
            MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Sample4PlayersHost);
            MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample4PlayersHost);
        });

        var finish = Open().Finish;

        Assert.Equal(
            ("ValidationError.SuddenVictoryRequired", MatchReportArea.Results),
            (finish.Errors[0].Text.Get(_localizer), finish.Errors[0].Area));
    }

    [Fact]
    public void GoToCommand_Issue_AreaShown()
    {
        var page = Open();

        var issue = page.Finish.Errors[0];
        issue.GoToCommand!.Execute(issue);

        Assert.Equal(MatchReportArea.Results, page.SelectedArea);
    }

    [Fact]
    public void Open_UnusualLane_WarningWithPositionAndLane()
    {
        Complete();
        InTransaction(session => session.Get<MatchReport>(_reportId).GuestTeam.GetPosition(2).SetLaneResult(3, new LaneResult(60, 60, 0)));

        var finish = Open().Finish;

        Assert.True(finish.IsReady);
        var warning = Assert.Single(finish.Warnings);
        Assert.Equal("ResultsView.SideTag, ResultsView.Lane.Throws120: WarningCode.TotalPinsLow", warning.Text.Get(_localizer));
        Assert.Equal(MatchReportArea.Results, warning.Area);
        Assert.Equal("FinishView.Ready", finish.Badge.Get(_localizer));
    }

    [Fact]
    public async Task FinishCommand_DataMissing_ListedAndFirstAreaShown()
    {
        var page = Open();

        await page.Finish.FinishCommand.ExecuteAsync(null);

        var message = Assert.Single(_dialogs.Shown);
        Assert.Equal("FinishView.CannotFinishTitle", message.Title.Get(_localizer));
        Assert.Equal(MatchReportArea.Results, page.SelectedArea);
        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
    }

    [Fact]
    public async Task FinishCommand_Complete_FinishedAndReadOnly()
    {
        Complete();
        var page = Open();

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.FinishTitle", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        var report = LoadReport();
        Assert.Equal(MatchReportState.Finished, report.State);
        Assert.Equal(16 * 150, report.HostTotalPins);
        Assert.True(page.Finish.IsFinished);
        Assert.False(page.Finish.IsEditable);
        Assert.False(page.Game.IsEditable);
        Assert.False(page.Results.IsEditable);
        Assert.Equal("MatchReportsView.MatchPointsResult", page.Finish.FinalScore?.Get(_localizer));
        Assert.Equal("FinishView.TablePointsValue", page.Finish.TablePoints?.Get(_localizer));
        Assert.Null(page.Finish.Reopened);
        Assert.Empty(page.Finish.Errors);
    }

    [Fact]
    public async Task FinishCommand_DecidedBySuddenVictory_WinnerInsteadOfTablePoints()
    {
        Complete();
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            report.SuddenVictory = true;
            foreach (var position in report.GuestTeam.Positions)
            {
                foreach (var lane in Enumerable.Range(1, report.Rules.LaneCount))
                {
                    position.SetLaneResult(lane, new LaneResult(100, 150, 1));
                }
            }
            report.AddSuddenVictoryRound(22, 25);
        });
        var page = Open();

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal(MatchSide.Guest, LoadReport().SuddenVictoryWinner);
        Assert.Null(page.Finish.TablePoints);
        Assert.Equal("FinishView.SuddenVictoryValue", page.Finish.SuddenVictory?.Get(_localizer));
        Assert.Equal("WinCriterion.SuddenVictory", page.Finish.Winner?.Get(_localizer));
    }

    [Fact]
    public async Task FinishCommand_SuddenVictoryNotNeeded_WinnerInsteadOfTablePoints()
    {
        Complete();
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            report.SuddenVictory = true;
            report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 151, 1));
            report.GuestTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 150, 1));
        });
        var page = Open();

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Null(LoadReport().HostTablePoints);
        Assert.Null(page.Finish.TablePoints);
        Assert.Null(page.Finish.SuddenVictory);
        Assert.Equal("WinCriterion.MatchPoints", page.Finish.Winner?.Get(_localizer));
        Assert.Equal("ScoreBar.WinnerScore", page.ScoreBar.ScoreLabel?.Get(_localizer));
    }

    [Fact]
    public async Task FinishCommand_Cancelled_StaysInProgress()
    {
        Complete();
        var page = Open();
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsCancel);

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
        Assert.False(page.Finish.IsFinished);
    }

    [Fact]
    public async Task FinishCommand_Warnings_ConfirmedBeforeFinishing()
    {
        Complete();
        InTransaction(session => session.Get<MatchReport>(_reportId).GuestTeam.GetPosition(2).SetLaneResult(3, new LaneResult(60, 60, 0)));
        var page = Open();
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsCancel);

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.FinishWithWarningsTitle", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
    }

    [Fact]
    public async Task FinishCommand_OnlyEndTimeMissing_CurrentTimeEnteredAndFinished()
    {
        Complete();
        InTransaction(session => session.Get<MatchReport>(_reportId).EndTime = null);
        var page = Open();

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.EndTimeMissingTitle", _dialogs.Shown[0].Title.Get(_localizer));
        var report = LoadReport();
        Assert.Equal(new TimeOnly(16, 5), report.EndTime);
        Assert.Equal(MatchReportState.Finished, report.State);
        Assert.Equal("16:05", page.Game.EndTime);
    }

    [Fact]
    public async Task FinishCommand_InputNotStored_NotFinished()
    {
        Complete();
        var page = Open();
        page.Game.StartTime = "abc";

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.CannotFinishTitle", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        Assert.Equal(MatchReportArea.Game, page.SelectedArea);
        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
    }

    [Fact]
    public async Task ReopenCommand_Finished_InProgressAndCorrectionNoted()
    {
        Complete();
        InTransaction(session => session.Get<MatchReport>(_reportId).Finish());
        var page = Open();

        await page.Finish.ReopenCommand.ExecuteAsync(null);

        var report = LoadReport();
        Assert.Equal(MatchReportState.InProgress, report.State);
        Assert.Equal(1, report.ReopenCount);
        Assert.Null(report.HostTotalPins);
        Assert.True(page.Finish.IsInProgress);
        Assert.True(page.Game.IsEditable);
    }

    [Fact]
    public void Open_FinishedReport_NotDeletable()
    {
        Complete();
        InTransaction(session => session.Get<MatchReport>(_reportId).Finish());

        var finish = Open().Finish;

        Assert.True(finish.IsFinished);
        Assert.False(finish.IsDeletable);
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_DeletedAndPageLeft()
    {
        var page = Open();
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsDestructive);

        await page.Finish.DeleteCommand.ExecuteAsync(null);

        Assert.Equal("MatchReportsView.DeleteQuestion", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        using var session = Database.OpenSession();
        Assert.Null(session.Get<MatchReport>(_reportId));
        Assert.IsType<StartViewModel>(_navigation.CurrentPage);
    }

    [Fact]
    public async Task DeleteCommand_Cancelled_Kept()
    {
        var page = Open();

        await page.Finish.DeleteCommand.ExecuteAsync(null);

        Assert.NotNull(LoadReport());
        Assert.Same(page, _navigation.CurrentPage);
    }

    [Fact]
    public async Task AbortCommand_RemarksEmpty_ReasonSuggestedAndRemarksFocused()
    {
        var page = Open();
        page.SelectedArea = MatchReportArea.Results;
        var focused = false;
        page.Finish.RemarksFocusRequested += (_, _) => focused = true;

        await page.Finish.AbortCommand.ExecuteAsync(null);

        var question = Assert.Single(_dialogs.Shown);
        Assert.Equal(3, question.Buttons.Count);
        Assert.Equal("FinishView.EnterReason", question.Buttons.Single(button => button.IsDefault).Text.Get(_localizer));
        Assert.True(focused);
        Assert.Equal(MatchReportArea.Finish, page.SelectedArea);
        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
    }

    [Fact]
    public async Task AbortCommand_RemarksEntered_ContinuePlayingIsDefault()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).Remarks = "Stromausfall im 2. Satz.");
        var page = Open();

        await page.Finish.AbortCommand.ExecuteAsync(null);

        var question = Assert.Single(_dialogs.Shown);
        Assert.Equal(2, question.Buttons.Count);
        Assert.Equal("FinishView.ContinuePlaying", question.Buttons.Single(button => button.IsDefault).Text.Get(_localizer));
        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
    }

    [Fact]
    public async Task AbortCommand_Confirmed_AbortedReadOnlyWithScoreAtTheAbort()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 150, 1)));
        var page = Open();
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsDestructive);

        await page.Finish.AbortCommand.ExecuteAsync(null);

        var report = LoadReport();
        Assert.Equal(MatchReportState.Aborted, report.State);
        Assert.Null(report.HostTotalPins);
        Assert.True(page.Finish.IsAborted);
        Assert.False(page.Finish.IsInProgress);
        Assert.False(page.Finish.IsDeletable);
        Assert.False(page.Game.IsEditable);
        Assert.False(page.Results.IsEditable);
        Assert.Equal("MatchReportView.AbortedBanner", page.Finish.StateBanner?.Get(_localizer));
        Assert.Equal("FinishView.LanesEntered.Throws120", page.Finish.AbortedProgress?.Get(_localizer));
        Assert.Equal("MatchReportsView.MatchPointsResult", page.Finish.AbortedScore?.Get(_localizer));
        Assert.Equal("ScoreBar.AbortedScore", page.ScoreBar.ScoreLabel?.Get(_localizer));
    }

    [Fact]
    public async Task AbortCommand_InputNotStored_NotAborted()
    {
        var page = Open();
        page.Game.EndTime = "abc";

        await page.Finish.AbortCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.CannotAbortTitle", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        Assert.Equal(MatchReportArea.Game, page.SelectedArea);
        Assert.Equal(MatchReportState.InProgress, LoadReport().State);
    }

    [Fact]
    public async Task AbortCommand_AbortedMeanwhile_CannotAbortMessage()
    {
        var page = Open();
        _dialogs.Answer = box =>
        {
            if (box.Buttons.FirstOrDefault(button => button.IsDestructive) is not { } abort)
            {
                return box.Buttons[0];
            }
            // e.g. aborted on another page while the question was open
            InTransaction(session => session.Get<MatchReport>(_reportId).Abort());
            return abort;
        };

        await page.Finish.AbortCommand.ExecuteAsync(null);

        var message = _dialogs.Shown[^1];
        Assert.Equal("FinishView.CannotAbortTitle", message.Title.Get(_localizer));
        Assert.Equal("ValidationError.MatchReportAborted", message.Message.Get(_localizer));
        Assert.True(page.Finish.IsAborted);
    }

    [Fact]
    public async Task ReopenCommand_Aborted_InProgressWithoutCorrection()
    {
        InTransaction(session => session.Get<MatchReport>(_reportId).Abort());
        var page = Open();

        await page.Finish.ReopenCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.ReopenAbortedQuestion", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        var report = LoadReport();
        Assert.Equal(MatchReportState.InProgress, report.State);
        Assert.Equal(0, report.ReopenCount);
        Assert.True(page.Finish.IsInProgress);
    }

    [Fact]
    public void StartArea_Aborted_Finish()
    {
        var item = new MatchReportListItem(_reportId, new DateOnly(2026, 11, 14), "A – B", "Landesklasse", null,
            MatchReportState.Aborted, false, null, null, true, Guid.NewGuid(), null);

        Assert.True(item.IsAborted);
        Assert.False(item.IsInProgress);
        Assert.Equal(MatchReportArea.Finish, item.StartArea);
    }

    /// <summary>
    /// all results (host 150, guest 140 pins per lane), start and end time, both team captains
    /// </summary>
    private void Complete()
    {
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(_reportId);
            foreach (var number in Enumerable.Range(1, 4))
            {
                foreach (var lane in Enumerable.Range(1, report.Rules.LaneCount))
                {
                    report.HostTeam.GetPosition(number).SetLaneResult(lane, new LaneResult(100, 150, 1));
                    report.GuestTeam.GetPosition(number).SetLaneResult(lane, new LaneResult(95, 140, 2));
                }
            }
            report.StartTime = new TimeOnly(13, 0);
            report.EndTime = new TimeOnly(16, 0);
            report.HostTeam.CaptainName = "Heim Spieler 1";
            report.GuestTeam.CaptainName = "Gast Spieler 1";
        });
    }

    private MatchReportViewModel Open()
    {
        _navigation.Start(TestPages.CreateStart(_navigation, Database, _dialogs, _time));
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time, _navigation, paths: _paths);
        page.ReportId = _reportId;
        page.SelectedArea = MatchReportArea.Finish;
        _navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }

    private MatchReport LoadReport()
    {
        using var session = Database.OpenSession();
        return session.Get<MatchReport>(_reportId);
    }
}
