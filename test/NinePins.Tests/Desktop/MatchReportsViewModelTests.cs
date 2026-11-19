using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the page "Match reports" and the reports on the start page, with the reports of <see cref="MatchReportTestData"/>
/// (season 2026/2027, 4 players per team)
/// </summary>
public class MatchReportsViewModelTests : DatabaseTestBase
{
    private readonly MatchReportTestData _data = new();
    private readonly NavigationService _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly ArgumentsLocalizer _localizer = new();
    // in the sports year 2026/2027
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 15, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly League _previousLeague;

    public MatchReportsViewModelTests()
    {
        _previousLeague = new League("Landesklasse Männer", Season.CreateSportsYear(2025), _data.Association, LeagueCategory.Men,
            GameSystem.Throws120, 4);
        _data.HostTeam.Register(_previousLeague);
        var entities = new List<object> { _data.Association, _data.HostClub, _data.GuestClub, _data.Season, _data.League };
        entities.AddRange([_previousLeague.Season, _previousLeague]);
        entities.AddRange(_data.HostPlayers);
        entities.AddRange(_data.GuestPlayers);
        entities.AddRange([_data.HostTeam, _data.GuestTeam]);
        Save([.. entities]);
    }

    [Fact]
    public void Open_Reports_InProgressAndFinishedNewestFirst()
    {
        var empty = SaveReport(new DateOnly(2026, 10, 3));
        var lineUp = SaveReport(new DateOnly(2026, 10, 10), withLineUp: true);
        var finished = SaveFinishedReport(new DateOnly(2026, 9, 26));

        var page = Open();

        Assert.Equal([lineUp, empty], page.ReportsInProgress.Select(report => report.Id));
        Assert.Equal("Landesklasse Männer · MatchReportsView.ResultsProgress.Throws120(0,32)", page.ReportsInProgress[0].Details.Get(_localizer));
        Assert.Equal("Landesklasse Männer · MatchReportsView.LineUpProgress(0,8)", page.ReportsInProgress[1].Details.Get(_localizer));
        var done = Assert.Single(page.FinishedReports);
        Assert.Equal(finished, done.Id);
        Assert.Equal("KSV Musterstadt I – SV Beispielhausen II", done.Teams);
        Assert.Equal("MatchReportsView.MatchPointsResult(2,4)", done.Result?.Get(_localizer));
        Assert.Null(done.Progress);
        Assert.False(page.HasNoReportInProgress);
    }

    [Fact]
    public void Open_PositionEmptyWithoutResults_LineUpProgressOpensInLineUp()
    {
        var id = SaveReport(new DateOnly(2026, 10, 3), withLineUp: true);
        InTransaction(session => session.Get<MatchReport>(id).GuestTeam.GetPosition(4).RemovePlayer());

        var item = Assert.Single(Open().ReportsInProgress);

        Assert.Equal("Landesklasse Männer · MatchReportsView.LineUpProgress(7,8)", item.Details.Get(_localizer));
        Assert.Equal(MatchReportArea.LineUp, item.StartArea);
    }

    [Fact]
    public void Open_TeamPlayingShortWithResults_ResultsProgressOpensInResults()
    {
        var id = SaveReport(new DateOnly(2026, 10, 3), withLineUp: true);
        InTransaction(session =>
        {
            var report = session.Get<MatchReport>(id);
            report.GuestTeam.GetPosition(4).RemovePlayer();
            report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 150, 1));
        });

        var item = Assert.Single(Open().ReportsInProgress);

        Assert.Equal("Landesklasse Männer · MatchReportsView.ResultsProgress.Throws120(1,28)", item.Details.Get(_localizer));
        Assert.Equal(MatchReportArea.Results, item.StartArea);
    }

    [Fact]
    public void Open_FinishedReportOfPreviousSeason_ShownWithAllSeasons()
    {
        var previous = SaveFinishedReport(new DateOnly(2026, 3, 14), _previousLeague);
        var current = SaveFinishedReport(new DateOnly(2026, 9, 26));
        var page = Open();

        Assert.Equal(_data.Season.Id, page.SelectedSeason?.SeasonId);
        Assert.Equal(["MatchReportsView.Season(2026/2027)", "MatchReportsView.Season(2025/2026)", "MatchReportsView.AllSeasons"],
            page.Seasons.Select(season => season.Text.Get(_localizer)));
        Assert.Equal([current], page.FinishedReports.Select(report => report.Id));

        page.SelectedSeason = SeasonFilter.AllSeasons;

        Assert.Equal([current, previous], page.FinishedReports.Select(report => report.Id));
    }

    [Theory]
    [InlineData("beispielhausen", true)]
    [InlineData("LANDESKLASSE", true)]
    [InlineData("LK-7", true)]
    [InlineData("Kreisliga", false)]
    public void SearchText_TeamLeagueOrMatchNumber_FiltersFinishedReports(string search, bool found)
    {
        SaveFinishedReport(new DateOnly(2026, 9, 26), matchNumber: "LK-7");
        var page = Open();

        page.SearchText = search;

        Assert.Equal(found, page.FinishedReports.Count == 1);
        Assert.Equal(!found, page.HasNoFinishedReport);
    }

    [Fact]
    public void SearchText_DateInRegionalFormat_FindsReport()
    {
        SaveFinishedReport(new DateOnly(2026, 9, 26));
        var page = Open();

        page.SearchText = new DateOnly(2026, 9, 26).ToString("d", CultureInfo.CurrentCulture);

        Assert.Single(page.FinishedReports);
    }

    [Fact]
    public async Task DeleteCommand_Confirmed_ReportWithLineUpDeleted()
    {
        var id = SaveReport(new DateOnly(2026, 10, 3), withLineUp: true);
        var page = Open();
        _dialogs.Answer = messageBox => messageBox.Buttons.Single(button => button.IsDestructive);

        await page.DeleteCommand.ExecuteAsync(page.ReportsInProgress[0]);

        var question = Assert.Single(_dialogs.Shown);
        Assert.True(question.Buttons.Single(button => button.IsDefault).IsCancel);
        Assert.Equal("MatchReportsView.DeleteQuestion", question.Message.Get(new NoopLocalizer()));
        Assert.Empty(page.ReportsInProgress);
        using var session = Database.OpenSession();
        Assert.Null(session.Get<MatchReport>(id));
        Assert.Empty(session.Query<MatchPlayer>().ToList());
        Assert.Equal(_data.HostPlayers.Count + _data.GuestPlayers.Count, session.Query<Player>().Count());
    }

    [Fact]
    public async Task DeleteCommand_Cancelled_ReportKept()
    {
        var id = SaveReport(new DateOnly(2026, 10, 3));
        var page = Open();
        _dialogs.Answer = messageBox => messageBox.Buttons.Single(button => button.IsCancel);

        await page.DeleteCommand.ExecuteAsync(page.ReportsInProgress[0]);

        Assert.Single(page.ReportsInProgress);
        using var session = Database.OpenSession();
        Assert.NotNull(session.Get<MatchReport>(id));
    }

    [Theory]
    [InlineData(false, MatchReportArea.LineUp)]
    [InlineData(true, MatchReportArea.Results)]
    public async Task OpenCommand_ReportInProgress_OpensReportInArea(bool withLineUp, MatchReportArea area)
    {
        var id = SaveReport(new DateOnly(2026, 10, 3), withLineUp);
        var page = Open();

        await page.OpenCommand.ExecuteAsync(page.ReportsInProgress[0]);

        var report = Assert.IsType<MatchReportViewModel>(_navigation.CurrentPage);
        Assert.Equal(id, report.ReportId);
        Assert.Equal(area, report.SelectedArea);
        await _navigation.GoBackAsync();
        Assert.Same(page, _navigation.CurrentPage);
    }

    [Fact]
    public void StartPage_Reports_RecentReportsInProgressFirstAndCount()
    {
        var finished = SaveFinishedReport(new DateOnly(2026, 11, 7));
        var inProgress = Enumerable.Range(1, 5).Select(day => SaveReport(new DateOnly(2026, 10, day))).ToList();
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);

        _navigation.Start(start);

        Assert.Equal(Enumerable.Reverse(inProgress), start.RecentReports.Select(report => report.Id));
        Assert.DoesNotContain(finished, start.RecentReports.Select(report => report.Id));
        Assert.Equal("StartView.ContinueMatchReport.Description.Other(5,)", start.ContinueDescription?.Get(_localizer));
    }

    [Fact]
    public void StartPage_FewReportsInProgress_FilledWithNewestFinished()
    {
        var oldest = SaveFinishedReport(new DateOnly(2026, 9, 5));
        var second = SaveFinishedReport(new DateOnly(2026, 9, 12));
        var third = SaveFinishedReport(new DateOnly(2026, 9, 19));
        var sameDate = SaveFinishedReport(new DateOnly(2026, 9, 26));
        var sameDateCreatedLast = SaveFinishedReport(new DateOnly(2026, 9, 26));
        var inProgress = SaveReport(new DateOnly(2026, 9, 1));
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);

        _navigation.Start(start);

        Assert.Equal([inProgress, sameDateCreatedLast, sameDate, third, second], start.RecentReports.Select(report => report.Id));
        Assert.DoesNotContain(oldest, start.RecentReports.Select(report => report.Id));
        Assert.Equal("StartView.ContinueMatchReport.Description.One(1,)", start.ContinueDescription?.Get(_localizer));
    }

    [Fact]
    public async Task StartPage_ContinueMatchReportCommand_OpensListAlsoWithOneReport()
    {
        SaveReport(new DateOnly(2026, 10, 3));
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);
        _navigation.Start(start);

        await start.ContinueMatchReportCommand.ExecuteAsync(null);

        var list = Assert.IsType<MatchReportsViewModel>(_navigation.CurrentPage);
        Assert.Single(list.ReportsInProgress);
        Assert.Equal("StartView.ContinueMatchReport.Description.One(1,)", start.ContinueDescription?.Get(_localizer));
    }

    [Fact]
    public async Task StartPage_OpenReportCommand_OpensReport()
    {
        var id = SaveFinishedReport(new DateOnly(2026, 9, 26));
        var start = TestPages.CreateStart(_navigation, Database, _dialogs, _time);
        _navigation.Start(start);

        await start.OpenReportCommand.ExecuteAsync(start.RecentReports[0]);

        Assert.Equal(id, Assert.IsType<MatchReportViewModel>(_navigation.CurrentPage).ReportId);
    }

    private MatchReportsViewModel Open()
    {
        var page = TestPages.CreateMatchReports(_navigation, Database, _dialogs, _time);
        _navigation.Start(page);
        return page;
    }

    private Guid SaveReport(DateOnly date, bool withLineUp = false)
    {
        var id = Guid.Empty;
        InTransaction(session =>
        {
            var report = new MatchReport(session.Get<League>(_data.League.Id), GameSystem.Throws120, 4,
                session.Get<Team>(_data.HostTeam.Id), session.Get<Team>(_data.GuestTeam.Id), date);
            if (withLineUp)
            {
                for (var number = 1; number <= 4; number++)
                {
                    report.HostTeam.GetPosition(number).SetPlayer(session.Get<Player>(_data.HostPlayers[number - 1].Id), []);
                    report.GuestTeam.GetPosition(number).SetPlayer(session.Get<Player>(_data.GuestPlayers[number - 1].Id), []);
                }
            }
            session.Save(report);
            id = report.Id;
        });
        return id;
    }

    /// <summary>
    /// the sample report (2 : 4 match points), finished
    /// </summary>
    private Guid SaveFinishedReport(DateOnly date, League? league = null, string? matchNumber = null)
    {
        var id = Guid.Empty;
        InTransaction(session =>
        {
            var data = new MatchReportTestData();
            var sample = MatchReportTestData.CreateSampleReport(data);
            var report = new MatchReport(session.Get<League>((league ?? _data.League).Id), GameSystem.Throws120, 4,
                session.Get<Team>(_data.HostTeam.Id), session.Get<Team>(_data.GuestTeam.Id), date)
            {
                MatchNumber = matchNumber,
                StartTime = sample.StartTime,
                EndTime = sample.EndTime,
            };
            report.HostTeam.CaptainName = "Mustermann";
            report.GuestTeam.CaptainName = "Beispiel";
            foreach (var side in new[] { MatchSide.Host, MatchSide.Guest })
            {
                var players = side == MatchSide.Host ? _data.HostPlayers : _data.GuestPlayers;
                for (var number = 1; number <= 4; number++)
                {
                    var position = report.GetTeam(side).GetPosition(number);
                    position.SetPlayer(session.Get<Player>(players[number - 1].Id), []);
                    foreach (var lane in sample.GetTeam(side).GetPosition(number).Lanes)
                    {
                        position.SetLaneResult(lane.Number, lane.Result);
                    }
                }
            }
            report.Finish();
            session.Save(report);
            id = report.Id;
        });
        return id;
    }

    /// <summary>
    /// shows keys with their arguments, e.g. "MatchReportsView.LineUpProgress(0,8)"
    /// </summary>
    private sealed class ArgumentsLocalizer : LocalizerBase
    {
        public ArgumentsLocalizer() : base(NullLogger<LocalizerBase>.Instance) { }

        public override string? this[string? key] => key switch
        {
            null or "" => null,
            "MatchReportsView.Season" => key + "({0})",
            "MatchReportsView.MatchPointsResult" => key + "({0:0.#},{1:0.#})",
            "MatchReportsView.LineUpProgress" or "StartView.ContinueMatchReport.Description.One"
                or "StartView.ContinueMatchReport.Description.Other" => key + "({0},{1})",
            _ when key.StartsWith("MatchReportsView.ResultsProgress.", StringComparison.Ordinal) => key + "({0},{1})",
            _ => key,
        };

        public override string Format(string format, params object?[] args)
        {
            return string.Format(CultureInfo.InvariantCulture, format, [.. args, null]);
        }
    }
}
