using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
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
/// the live score of a stored report (ADR-0022) with <see cref="MatchReportTestData"/>: KSV Musterstadt I against
/// SV Beispielhausen II; texts in English
/// </summary>
public class LiveScoreViewModelTests : DatabaseTestBase
{
    private const string Host = "KSV Musterstadt I";
    private const string Guest = "SV Beispielhausen II";

    private readonly Localizer _localizer = new(NullLogger<LocalizerBase>.Instance) { CurrentUICulture = CultureInfo.GetCultureInfo("en-US") };
    private readonly MatchReportNotifier _notifier = new();
    private readonly AppSettings _settings = new();
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 9, 26, 15, 12, 0, TimeSpan.FromHours(2)));

    [Fact]
    public void Open_LineUpWithoutResults_LiveWithEmptyRows()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());

        var live = Open(reportId);

        Assert.Equal($"Live score – {Host} : {Guest}", Text(live.WindowTitle));
        Assert.Equal(Host, live.Host?.Name);
        Assert.Equal(Guest, live.Guest?.Name);
        Assert.True(live.HasSetPoints);
        Assert.False(live.HasSixPlayers);
        Assert.Equal(LiveScoreState.Live, live.State);
        Assert.True(live.IsLive);
        Assert.Equal("0 : 0", Text(live.Score));
        Assert.Equal("MP · INTERMEDIATE SCORE", Text(live.ScoreLabel));
        var table = Assert.IsType<LiveScore120TableViewModel>(live.Table);
        Assert.Equal(4, table.Rows.Count);
        var host = table.Rows[0].Host;
        Assert.Equal("S. Heim", host.Name);
        Assert.False(host.HasSubstitute);
        Assert.Null(host.Throws);
        Assert.Null(host.TotalPins);
        Assert.Null(host.SetPoints);
        Assert.All(host.Lanes, lane => Assert.Equal(LiveScoreCell.NotPlayed, lane));
        Assert.Equal(LaneOutcome.NotPlayed, host.MatchPoints.Outcome);
        Assert.Equal("–", Text(live.Difference));
        Assert.Null(live.DifferenceText);
        Assert.Equal("Additional MP after the last set", Text(live.AdditionalMatchPoints));
        Assert.Equal("0 of 32 sets played", Text(live.LanesPlayed));
    }

    [Fact]
    public void Open_DrawDecidedBySuddenVictory_SuddenVictoryWithPinsOfAllRoundsInsteadOfFinalScore()
    {
        var data = new MatchReportTestData();
        var report = MatchReportTestData.CreateSuddenVictoryDraw(data);
        report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(25, 22);

        var live = Open(Store(report, data));

        Assert.Equal("3 : 3", Text(live.Score));
        Assert.Equal($"MP · Sudden Victory 45 : 42\nWinner: {Host}", Text(live.ScoreLabel));
    }

    [Fact]
    public void Open_DrawUndecided_SuddenVictoryOpen()
    {
        var data = new MatchReportTestData();

        var live = Open(Store(MatchReportTestData.CreateSuddenVictoryDraw(data), data));

        Assert.Equal("MP · Draw · Sudden Victory open", Text(live.ScoreLabel));
    }

    [Fact]
    public void Open_SampleReportComplete_FinalScoreWithOutcomes()
    {
        var reportId = StoreSample();

        var live = Open(reportId);

        Assert.Equal(LiveScoreState.Final, live.State);
        Assert.False(live.IsLive);
        Assert.Equal("2 : 4", Text(live.Score));
        Assert.Equal("MP · FINAL SCORE", Text(live.ScoreLabel));
        var duel = live.Table!.Rows[0];
        // set 1: 118 : 116 pins
        Assert.Equal(new LiveScoreCell(118, LaneOutcome.Won), duel.Host.Lanes[0]);
        Assert.Equal(new LiveScoreCell(116, LaneOutcome.Lost), duel.Guest.Lanes[0]);
        Assert.Equal(new LiveScoreCell(0, LaneOutcome.Lost), duel.Host.MatchPoints);
        Assert.Equal(new LiveScoreCell(1, LaneOutcome.Won), duel.Guest.MatchPoints);
        Assert.Equal(120, duel.Host.Throws);
        Assert.Equal(343, duel.Host.FullPins);
        Assert.Equal(145, duel.Host.ClearingPins);
        Assert.Equal(12, duel.Host.Misses);
        Assert.Equal(488, duel.Host.TotalPins);
        Assert.Equal("Difference −44 for SV Beispielhausen II", Text(live.DifferenceText));
        Assert.Equal("2 additional MP to SV Beispielhausen II", Text(live.AdditionalMatchPoints));
        Assert.Equal("all 32 sets played", Text(live.LanesPlayed));
        Assert.Equal(live.Host!.SetPoints + live.Guest!.SetPoints, 16m);
        // 2 : 4 without the 2 additional MP of the guest
        Assert.Equal(2m, live.Host.DuelMatchPoints);
        Assert.Equal(2m, live.Guest.DuelMatchPoints);
    }

    [Fact]
    public void Open_SetOfOpponentMissing_NeutralCell()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 2));
        var reportId = Store(report, data);

        var live = Open(reportId);

        var duel = live.Table!.Rows[0];
        Assert.Equal(new LiveScoreCell(130, LaneOutcome.OpponentMissing), duel.Host.Lanes[0]);
        Assert.Equal(LiveScoreCell.NotPlayed, duel.Guest.Lanes[0]);
        Assert.Equal(30, duel.Host.Throws);
        Assert.Null(duel.Host.SetPoints);
        Assert.Equal("–", Text(live.Difference));
        Assert.Equal("1 of 32 sets played", Text(live.LanesPlayed));
    }

    [Fact]
    public void Open_SubstituteAndEmptyPosition_NamesAndNotFilled()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReport();
        for (var number = 1; number <= 3; number++)
        {
            report.HostTeam.GetPosition(number).SetPlayer(data.HostPlayers[number - 1], data.AgeGroups);
        }
        for (var number = 1; number <= 4; number++)
        {
            report.GuestTeam.GetPosition(number).SetPlayer(data.GuestPlayers[number - 1], data.AgeGroups);
        }
        report.HostTeam.GetPosition(1).SetSubstitute(data.HostPlayers[4], data.AgeGroups);
        report.GuestTeam.GetPosition(4).SetLaneResult(1, new LaneResult(90, 130, 2));
        var reportId = Store(report, data);

        var live = Open(reportId);

        var duels = live.Table!.Rows;
        Assert.Equal("S. Heim / S. Heim", duels[0].Host.Name);
        Assert.True(duels[0].Host.HasSubstitute);
        Assert.True(duels[3].Host.IsEmpty);
        Assert.Null(duels[3].Host.Name);
        Assert.All(duels[3].Host.Lanes, lane => Assert.Equal(LiveScoreCell.NotPlayed, lane));
        // the empty position counts with 0 pins: the set of the opponent is won (Q57)
        Assert.Equal(new LiveScoreCell(130, LaneOutcome.Won), duels[3].Guest.Lanes[0]);
        Assert.Equal("1 of 28 sets played", Text(live.LanesPlayed));
    }

    [Fact]
    public void Open_SixPlayers_SixRows()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData(playersPerTeam: 6));

        var live = Open(reportId);

        Assert.True(live.HasSixPlayers);
        Assert.Equal(6, live.Table!.Rows.Count);
    }

    [Fact]
    public void Open_TotalPinsSystem_PinsAreTheScore()
    {
        var data = new MatchReportTestData(GameSystem.Throws100);
        var report = data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(150, 220, 3));
        report.GuestTeam.GetPosition(1).SetLaneResult(1, new LaneResult(140, 200, 4));
        report.HostTeam.GetPosition(2).SetLaneResult(1, new LaneResult(150, 230, 1));
        var reportId = Store(report, data);

        var live = Open(reportId);

        Assert.False(live.HasSetPoints);
        var table = Assert.IsType<LiveScoreTotalPinsTableViewModel>(live.Table);
        var host = table.Rows[0].Host;
        Assert.Equal([true, false], host.Lanes.Select(lane => lane.IsEntered));
        Assert.Equal(50, host.Throws);
        Assert.Equal(150, host.FullPins);
        Assert.Equal(70, host.ClearingPins);
        Assert.Equal(220, host.TotalPins);
        Assert.Null(host.SetPoints);
        Assert.Null(live.Host?.SetPoints);
        Assert.Null(live.Host?.DuelMatchPoints);
        Assert.Equal("450 : 200", Text(live.Score));
        Assert.Equal("PINS · INTERMEDIATE SCORE", Text(live.ScoreLabel));
        // only the first duel is comparable
        Assert.Equal("+20", Text(live.Difference));
        Assert.Equal($"for {Host} (comparable lanes)", Text(live.DifferenceText));
        Assert.Null(live.AdditionalMatchPoints);
        Assert.Equal("3 of 16 lanes played", Text(live.LanesPlayed));
    }

    [Fact]
    public void Open_Aborted_ScoreAtTheAbort()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReportWithLineUp();
        report.Abort();
        var reportId = Store(report, data);

        var live = Open(reportId);

        Assert.Equal(LiveScoreState.Aborted, live.State);
        Assert.Equal("MP · SCORE AT THE ABORT", Text(live.ScoreLabel));
    }

    [Fact]
    public void Open_InfoLine_GameDataAndTimeOfUpdate()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReport();
        report.StartTime = new TimeOnly(13, 30);
        report.MatchDay = 5;
        var reportId = Store(report, data);

        var live = Open(reportId);

        var info = Text(live.Info);
        Assert.Contains(new DateOnly(2026, 9, 26).ToString("d", CultureInfo.CurrentCulture), info, StringComparison.Ordinal);
        Assert.Contains($"Start {new TimeOnly(13, 30).ToString("t", CultureInfo.CurrentCulture)}", info, StringComparison.Ordinal);
        Assert.EndsWith(" · Kegelsportzentrum · Landesklasse Männer · Match day 5 · 120 throws", info, StringComparison.Ordinal);
        Assert.StartsWith($"As of {new TimeOnly(15, 12).ToString("t", CultureInfo.CurrentCulture)}", Text(live.UpdatedAt), StringComparison.Ordinal);
    }

    [Fact]
    public void Open_UnknownReport_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Open(Guid.NewGuid()));
    }

    [Fact]
    public void ReportPage_LaneEntered_LiveScoreUpdated()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var page = OpenPage(reportId);

        var lane = page.Results.Duels[0].Host.Lanes[0];
        lane.FullPins = "100";
        lane.TotalPins = "150";
        lane.Misses = "1";

        Assert.Equal(new LiveScoreCell(150, LaneOutcome.OpponentMissing), live.Table!.Rows[0].Host.Lanes[0]);
        Assert.Equal("1 of 32 sets played", Text(live.LanesPlayed));
    }

    [Fact]
    public void ReportPage_IncompleteInput_LiveScoreUnchanged()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var page = OpenPage(reportId);

        page.Results.Duels[0].Host.Lanes[0].FullPins = "100";

        Assert.Equal(LiveScoreCell.NotPlayed, live.Table!.Rows[0].Host.Lanes[0]);
    }

    [Fact]
    public void Changed_OtherReport_NotReloaded()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var table = live.Table;
        SetLane(reportId);

        _notifier.NotifyChanged(Guid.NewGuid());

        Assert.Same(table, live.Table);
    }

    [Fact]
    public void Changed_AfterClose_NotReloaded()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var table = live.Table;
        SetLane(reportId);

        live.Close();
        _notifier.NotifyChanged(reportId);

        Assert.Same(table, live.Table);
    }

    [Fact]
    public async Task ReportPage_ReportDeleted_CloseRequested()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var closeRequested = false;
        live.CloseRequested += (_, _) => closeRequested = true;
        var page = OpenPage(reportId);
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsDestructive);

        await page.Finish.DeleteCommand.ExecuteAsync(null);

        Assert.True(closeRequested);
    }

    [Fact]
    public async Task ReportList_ReportDeleted_CloseRequested()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var closeRequested = false;
        live.CloseRequested += (_, _) => closeRequested = true;
        var list = TestPages.CreateMatchReports(_navigation, Database, _dialogs, _time, _notifier);
        _navigation.Start(list);
        _dialogs.Answer = box => box.Buttons.Single(button => button.IsDestructive);

        await list.DeleteCommand.ExecuteAsync(list.ReportsInProgress[0]);

        Assert.True(closeRequested);
    }

    [Fact]
    public async Task ShowLiveScoreCommand_ReportPage_WindowOfThisReport()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var windows = new FakeLiveScoreWindows();
        _navigation.Start(TestPages.CreateStart(_navigation, Database, _dialogs, _time));
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time, _navigation, _notifier, windows);
        page.ReportId = reportId;
        await _navigation.NavigateToAsync(page);

        page.ShowLiveScoreCommand.Execute(null);

        Assert.Equal([reportId], windows.Shown);
    }

    [Fact]
    public void Deleted_OtherReport_StaysOpen()
    {
        var reportId = StoreWithLineUp(new MatchReportTestData());
        var live = Open(reportId);
        var closeRequested = false;
        live.CloseRequested += (_, _) => closeRequested = true;

        _notifier.NotifyDeleted(Guid.NewGuid());

        Assert.False(closeRequested);
    }

    [Fact]
    public void IsDarkLook_Default_LightLook()
    {
        var live = new LiveScoreViewModel(Database, _notifier, _time, _settings, NullLogger<LiveScoreViewModel>.Instance);

        Assert.False(live.IsDarkLook);
        Assert.True(live.IsLightLook);
    }

    [Fact]
    public void IsDarkLook_NewWindow_LookChosenLast()
    {
        var first = new LiveScoreViewModel(Database, _notifier, _time, _settings, NullLogger<LiveScoreViewModel>.Instance);
        first.IsDarkLook = true;

        var second = new LiveScoreViewModel(Database, _notifier, _time, _settings, NullLogger<LiveScoreViewModel>.Instance);

        Assert.True(second.IsDarkLook);
        second.IsLightLook = true;

        Assert.False(_settings.IsLiveScoreDark);
        // windows that are open already keep their look
        Assert.True(first.IsDarkLook);
    }

    [Fact]
    public void IsLightLook_UncheckedByDarkItem_StaysDark()
    {
        var live = new LiveScoreViewModel(Database, _notifier, _time, _settings, NullLogger<LiveScoreViewModel>.Instance) { IsDarkLook = true };

        live.IsLightLook = false;

        Assert.True(live.IsDarkLook);
        live.IsLightLook = true;
        Assert.False(live.IsDarkLook);
    }

    [Theory]
    [InlineData(1.0, 0.0, LaneOutcome.Won)]
    [InlineData(0.5, 0.5, LaneOutcome.Draw)]
    [InlineData(0.0, 1.0, LaneOutcome.Lost)]
    [InlineData(null, 1.0, LaneOutcome.NotPlayed)]
    [InlineData(1.0, null, LaneOutcome.NotPlayed)]
    public void Compare_Points_Outcome(double? own, double? opponent, LaneOutcome expected)
    {
        Assert.Equal(expected, LiveScoreCell.Compare((decimal?)own, (decimal?)opponent));
    }

    [Theory]
    [InlineData("Jana", "J.")]
    [InlineData("Hans-Peter", "H.-P.")]
    [InlineData("Anna Lena", "A. L.")]
    [InlineData(" Karl  Heinz ", "K. H.")]
    public void Initials_FirstName_InitialsWithDots(string firstName, string expected)
    {
        Assert.Equal(expected, LiveScoreViewModel.Initials(firstName));
    }

    [Fact]
    public void ShortName_StandIn_InitialsLastNameAndTag()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReport();
        var player = report.HostTeam.GetPosition(1).SetPlayer(data.HostPlayers[0], data.AgeGroups, StandInMarker.FromOtherTeam);

        Assert.Equal("S. Heim [E]", LiveScoreViewModel.ShortName(player));
    }

    [Fact]
    public void Open_HostClubWithLogo_HostLogoOnly()
    {
        var data = new MatchReportTestData();
        data.HostClub.Logo = new Image([1, 2, 3], ImageFormat.Png);
        var reportId = Store(data.CreateReportWithLineUp(), data);

        var live = Open(reportId);

        Assert.Equal([1, 2, 3], live.HostLogo);
        Assert.Null(live.GuestLogo);
    }

    [Fact]
    public void Changed_LogoUnchanged_SameLogoContent()
    {
        var data = new MatchReportTestData();
        data.HostClub.Logo = new Image([1, 2, 3], ImageFormat.Png);
        var reportId = Store(data.CreateReportWithLineUp(), data);
        var live = Open(reportId);
        var logo = live.HostLogo;

        SetLane(reportId);
        _notifier.NotifyChanged(reportId);

        Assert.Same(logo, live.HostLogo);
    }

    [Fact]
    public void Changed_LogoReplaced_NewLogoContent()
    {
        var data = new MatchReportTestData();
        data.HostClub.Logo = new Image([1, 2, 3], ImageFormat.Png);
        var reportId = Store(data.CreateReportWithLineUp(), data);
        var live = Open(reportId);

        InTransaction(session => session.Get<Club>(data.HostClub.Id).Logo = new Image([4, 5], ImageFormat.Png));
        _notifier.NotifyChanged(reportId);

        Assert.Equal([4, 5], live.HostLogo);
    }

    [Fact]
    public void ClubChanged_LogoReplaced_NewLogoContent()
    {
        var data = new MatchReportTestData();
        var reportId = Store(data.CreateReportWithLineUp(), data);
        var live = Open(reportId);

        InTransaction(session => session.Get<Club>(data.GuestClub.Id).Logo = new Image([4, 5], ImageFormat.Png));
        _notifier.NotifyClubChanged();

        Assert.Equal([4, 5], live.GuestLogo);
    }

    private LiveScoreViewModel Open(Guid reportId)
    {
        var live = new LiveScoreViewModel(Database, _notifier, _time, _settings, NullLogger<LiveScoreViewModel>.Instance);
        live.Open(reportId);
        return live;
    }

    private MatchReportViewModel OpenPage(Guid reportId)
    {
        _navigation.Start(TestPages.CreateStart(_navigation, Database, _dialogs, _time));
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time, _navigation, _notifier);
        page.ReportId = reportId;
        page.SelectedArea = MatchReportArea.Results;
        _navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }

    /// <summary>
    /// stores a lane result without notifying, as another page would
    /// </summary>
    private void SetLane(Guid reportId) =>
        InTransaction(session => session.Get<MatchReport>(reportId).HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 2)));

    private Guid StoreWithLineUp(MatchReportTestData data) => Store(data.CreateReportWithLineUp(), data);

    /// <summary>
    /// the sample report with 4 players, all results entered: 2 : 4
    /// </summary>
    private Guid StoreSample()
    {
        var data = new MatchReportTestData();
        return Store(MatchReportTestData.CreateSampleReport(data), data);
    }

    /// <summary>
    /// stores the report with the master data of <paramref name="data"/> it was created from
    /// </summary>
    private Guid Store(MatchReport report, MatchReportTestData data)
    {
        var entities = new List<object> { data.Association, data.HostClub, data.GuestClub, data.Season, data.League };
        entities.AddRange(data.HostPlayers);
        entities.AddRange(data.GuestPlayers);
        entities.AddRange([data.HostTeam, data.GuestTeam, report]);
        Save([.. entities]);
        return report.Id;
    }

    private string Text(ILocalizable? text) => text?.Get(_localizer) ?? "";
}
