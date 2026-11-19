using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.Model;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the area "Finish" of the report page (so far checklist, team captains, remarks) with a stored report:
/// KSV Musterstadt I (host) against SG Eichberg I, association with two checklist items
/// </summary>
public class FinishViewModelTests : DatabaseTestBase
{
    private readonly FakeDialogs _dialogs = new();
    private readonly NoopLocalizer _localizer = new();
    private readonly NavigationService _navigation = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 11, 15, 10, 0, 0, TimeSpan.FromHours(1)));
    private readonly Player _max;
    private readonly Player _erika;
    private readonly Player _karl;
    private readonly Guid _reportId;

    public FinishViewModelTests()
    {
        var season = TestData.Season(2026);
        var association = TestData.Association();
        association.AddChecklistItem("Pässe in Ordnung");
        association.AddChecklistItem("Protest");
        var club = TestData.Club();
        var otherClub = TestData.Club("SG Eichberg");
        var league = new League("Landesklasse", season, association, LeagueCategory.Men, GameSystem.Throws120, 4);
        var host = new Team("KSV Musterstadt I", club);
        var guest = new Team("SG Eichberg I", otherClub);
        _max = new Player("Max", "Mustermann", new DateOnly(1990, 5, 17), Gender.Male, club);
        _erika = new Player("Erika", "Beispiel", new DateOnly(1985, 2, 3), Gender.Female, club);
        _karl = new Player("Karl", "Ersatz", new DateOnly(1992, 8, 1), Gender.Male, club);
        var registration = host.Register(league);
        registration.GrantPlayingRight(_max);
        registration.GrantPlayingRight(_erika);
        guest.Register(league);
        var report = new MatchReport(league, GameSystem.Throws120, 4, host, guest, new DateOnly(2026, 11, 14));
        report.HostTeam.GetPosition(1).SetPlayer(_karl, []);
        Save(club, otherClub, association, season, league, _max, _erika, _karl, host, guest, report);
        _reportId = report.Id;
    }

    [Fact]
    public void Open_NewReport_ChecklistOfAssociationAndRefereePerTeam()
    {
        var finish = Open().Finish;

        Assert.True(finish.IsEditable);
        Assert.Equal("FinishView.Checklist", finish.ChecklistHeading?.Get(_localizer));
        Assert.Equal(
            ["Pässe in Ordnung", "Protest", "FinishView.RefereeOk", "FinishView.RefereeOk"],
            finish.Checklist.Select(row => row.Text.Get(_localizer)));
        Assert.All(finish.Checklist, row => Assert.Null(row.Answer));
        Assert.Equal([MatchSide.Host, MatchSide.Guest], finish.Checklist.Skip(2).Select(row => row.Side));
    }

    [Fact]
    public void AnswerYesCommand_ItemNotAnswered_StoredAsYes()
    {
        var finish = Open().Finish;

        finish.AnswerYesCommand.Execute(finish.Checklist[0]);

        Assert.Equal([true, null], LoadReport().ChecklistItems.Select(item => item.Answer));
        Assert.True(finish.Checklist[0].IsYes);
        Assert.False(finish.Checklist[0].IsNo);
    }

    [Fact]
    public void AnswerYesCommand_AnsweredYes_AnswerRemoved()
    {
        var finish = Open().Finish;
        finish.AnswerYesCommand.Execute(finish.Checklist[1]);

        finish.AnswerYesCommand.Execute(finish.Checklist[1]);

        Assert.Null(LoadReport().ChecklistItems[1].Answer);
        Assert.Null(finish.Checklist[1].Answer);
    }

    [Fact]
    public void AnswerNoCommand_RefereeOfGuest_StoredAtTeam()
    {
        var finish = Open().Finish;

        finish.AnswerNoCommand.Execute(finish.Checklist.Single(row => row.Side == MatchSide.Guest));

        var report = LoadReport();
        Assert.False(report.GuestTeam.RefereeOk);
        Assert.Null(report.HostTeam.RefereeOk);
        Assert.True(finish.Checklist.Single(row => row.Side == MatchSide.Guest).IsNo);
    }

    [Fact]
    public void Open_NewReport_CaptainSuggestionsFromLineUpAndRegistration()
    {
        var finish = Open().Finish;

        Assert.Equal("FinishView.Captain", finish.HostCaptainLabel?.Get(_localizer));
        Assert.Equal(["Erika Beispiel", "Karl Ersatz", "Max Mustermann"], finish.HostCaptainSuggestions);
        Assert.Empty(finish.GuestCaptainSuggestions);
    }

    [Fact]
    public void HostCaptain_Typing_NotStoredYet()
    {
        var finish = Open().Finish;

        finish.HostCaptain = "Ma";

        Assert.Null(LoadReport().HostTeam.CaptainName);
        Assert.Equal("Ma", finish.HostCaptain);
    }

    [Fact]
    public void StoreCaptainCommand_HostTyped_StoredTrimmed()
    {
        var finish = Open().Finish;
        finish.HostCaptain = "  Max Mustermann ";

        finish.StoreCaptainCommand.Execute(MatchSide.Host);

        Assert.Equal("Max Mustermann", LoadReport().HostTeam.CaptainName);
        Assert.Equal("Max Mustermann", finish.HostCaptain);
    }

    [Fact]
    public void StoreCaptainCommand_GuestTooLong_ErrorAtFieldAndNotStored()
    {
        var finish = Open().Finish;
        var name = new string('x', MatchTeam.MaxCaptainNameLength + 1);

        finish.GuestCaptain = name;
        finish.StoreCaptainCommand.Execute(MatchSide.Guest);

        Assert.Null(LoadReport().GuestTeam.CaptainName);
        Assert.Equal("ValidationError.CaptainNameTooLong", finish.GuestCaptainError?.Get(_localizer));
        Assert.Equal(name, finish.GuestCaptain);
        Assert.True(finish.HasPendingInput);
    }

    [Fact]
    public void Remarks_Typed_Stored()
    {
        var finish = Open().Finish;

        finish.Remarks = "Bahn 3 ab 14:10 gesperrt.";

        Assert.Equal("Bahn 3 ab 14:10 gesperrt.", LoadReport().Remarks);
    }

    [Fact]
    public async Task LineUp_SubstituteWithRemark_RemarksShown()
    {
        var page = Open();
        _dialogs.DialogAnswer = _ => new PlayerSelection(_erika.Id, null, 61, true);

        await page.LineUp.ChooseSubstituteCommand.ExecuteAsync(page.LineUp.Teams[0].Positions[0]);

        Assert.Equal("Erika Beispiel für Karl Ersatz ab Wurf 61.", page.Finish.Remarks);
    }

    private MatchReportViewModel Open()
    {
        _navigation.Start(TestPages.CreateStart(_navigation, Database, _dialogs, _time));
        var page = TestPages.CreateMatchReport(Database, _dialogs, _time);
        page.ReportId = _reportId;
        page.SelectedArea = MatchReportArea.Finish;
        _navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }

    private MatchReport LoadReport()
    {
        using var session = Database.OpenSession();
        var report = session.Get<MatchReport>(_reportId);
        _ = report.ChecklistItems.ToList();
        _ = report.Teams.ToList();
        return report;
    }
}
