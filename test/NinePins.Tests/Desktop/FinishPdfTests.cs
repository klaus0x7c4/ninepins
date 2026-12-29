using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.GameSystems;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Persistence;

namespace NinePins.Tests.Desktop;

/// <summary>
/// opening the PDF of the report in the area "Finish", the tally sheet in the area "Results" and the line-up sheet in the
/// area "Line-up"
/// </summary>
public sealed class FinishPdfTests : DatabaseTestBase
{
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "NinePins.Tests", $"FinishPdf-{Guid.NewGuid():N}"));
    private readonly FakeDialogs _dialogs = new();
    private readonly FakeLauncher _launcher = new();
    private readonly NoopLocalizer _localizer = new();

    [Fact]
    public async Task OpenPdfCommand_FinishedReport_PdfOpened()
    {
        var finish = OpenFinishedReport();
        try
        {
            await finish.OpenPdfCommand.ExecuteAsync(null);

            var file = Assert.Single(_launcher.OpenedFiles);
            Assert.Equal(_paths.DocumentDirectory, Path.GetDirectoryName(file));
            Assert.True(File.Exists(file));
            Assert.Empty(_dialogs.Shown);
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public async Task OpenPdfCommand_FinishedReport_ProgressShown()
    {
        var finish = OpenFinishedReport();
        var statuses = new List<string?>();
        finish.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(finish.PdfStatus))
            {
                statuses.Add(finish.PdfStatus?.Get(_localizer));
            }
        };
        try
        {
            await finish.OpenPdfCommand.ExecuteAsync(null);

            Assert.Equal(["Common.PdfCreating", "Common.PdfOpening", null], statuses);
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public async Task FinishCommand_Confirmed_PdfOpened()
    {
        var finish = OpenPage(report => report.Reopen()).Finish;
        try
        {
            await finish.FinishCommand.ExecuteAsync(null);

            Assert.True(finish.IsFinished);
            Assert.True(File.Exists(Assert.Single(_launcher.OpenedFiles)));
            Assert.Equal("FinishView.FinishTitle", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public async Task FinishCommand_FinishedMeanwhile_MessageAndNothingOpened()
    {
        var page = OpenPage(report => report.Reopen());
        _dialogs.Answer = box =>
        {
            if (box.Title.Get(_localizer) == "FinishView.FinishTitle")
            {
                // e.g. finished on another page while the question was open
                InTransaction(session => session.Get<MatchReport>(page.ReportId).Finish());
            }
            return box.Buttons.Single(button => button.IsDefault);
        };

        await page.Finish.FinishCommand.ExecuteAsync(null);

        Assert.Equal("FinishView.CannotFinishTitle", _dialogs.Shown[^1].Title.Get(_localizer));
        Assert.Empty(_launcher.OpenedFiles);
    }

    [Fact]
    public async Task OpenPdfCommand_AbortedReport_PdfOpened()
    {
        var finish = OpenPage(report =>
        {
            report.Reopen();
            report.Abort();
        }).Finish;
        try
        {
            await finish.OpenPdfCommand.ExecuteAsync(null);

            Assert.True(finish.IsAborted);
            Assert.True(File.Exists(Assert.Single(_launcher.OpenedFiles)));
            Assert.Empty(_dialogs.Shown);
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public async Task OpenPdfCommand_NoPdfProgram_MessageWithFile()
    {
        _launcher.Succeeds = false;
        var finish = OpenFinishedReport();
        try
        {
            await finish.OpenPdfCommand.ExecuteAsync(null);

            Assert.Equal("Common.PdfNotOpened", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public async Task OpenPdfCommand_FileCannotBeWritten_MessageAndNothingOpened()
    {
        var finish = OpenFinishedReport();
        // a file in place of the data folder: the folder for the PDF cannot be created
        Directory.CreateDirectory(Path.GetDirectoryName(_paths.DataDirectory)!);
        await File.WriteAllTextAsync(_paths.DataDirectory, string.Empty, TestContext.Current.CancellationToken);
        try
        {
            await finish.OpenPdfCommand.ExecuteAsync(null);

            Assert.Equal("Common.PdfNotWritten", Assert.Single(_dialogs.Shown).Message.Get(_localizer));
            Assert.Null(finish.PdfStatus);
            Assert.Empty(_launcher.OpenedFiles);
        }
        finally
        {
            File.Delete(_paths.DataDirectory);
        }
    }

    [Fact]
    public async Task OpenTallySheetCommand_Results_PdfOpened()
    {
        var results = OpenPage().Results;
        try
        {
            await results.OpenTallySheetCommand.ExecuteAsync(null);

            var file = Assert.Single(_launcher.OpenedFiles);
            Assert.Contains(" Abrechnungsblatt (", Path.GetFileName(file), StringComparison.Ordinal);
            Assert.True(File.Exists(file));
            Assert.Empty(_dialogs.Shown);
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Fact]
    public async Task OpenLineUpSheetCommand_LineUp_PdfOpened()
    {
        var lineUp = OpenPage().LineUp;
        try
        {
            await lineUp.OpenLineUpSheetCommand.ExecuteAsync(null);

            var file = Assert.Single(_launcher.OpenedFiles);
            Assert.Contains(" Mannschaftsaufstellung (", Path.GetFileName(file), StringComparison.Ordinal);
            Assert.True(File.Exists(file));
            Assert.Empty(_dialogs.Shown);
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    private FinishViewModel OpenFinishedReport() => OpenPage().Finish;

    /// <param name="change">changes the finished report before it is stored</param>
    private MatchReportViewModel OpenPage(Action<MatchReport>? change = null)
    {
        var data = new MatchReportTestData(playersPerTeam: 6);
        var report = data.CreateReportWithLineUp();
        MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Team(6, 4));
        MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Team(6, 4));
        report.StartTime = new TimeOnly(12, 45);
        report.EndTime = new TimeOnly(16, 10);
        report.HostTeam.CaptainName = "Mustermann";
        report.GuestTeam.CaptainName = "Beispiel";
        report.Finish();
        change?.Invoke(report);
        Save([data.Association, data.HostClub, data.GuestClub, data.Season, data.League, .. data.HostPlayers, .. data.GuestPlayers,
            data.HostTeam, data.GuestTeam, report]);

        var navigation = new NavigationService();
        navigation.Start(TestPages.CreateStart(navigation, Database, _dialogs));
        var page = TestPages.CreateMatchReport(Database, _dialogs, navigation: navigation, launcher: _launcher, paths: _paths);
        page.ReportId = report.Id;
        page.SelectedArea = MatchReportArea.Finish;
        navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }
}
