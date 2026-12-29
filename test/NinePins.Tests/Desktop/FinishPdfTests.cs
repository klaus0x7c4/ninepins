using Moq;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using NinePins.Tests.GameSystems;
using NinePins.Tests.MatchReports;
using NinePins.Tests.Persistence;
using OfficeIMO.Printing;

namespace NinePins.Tests.Desktop;

/// <summary>
/// printing and opening the PDF of the report in the area "Finish", the tally sheet in the area "Results" and the line-up
/// sheet in the area "Line-up"
/// </summary>
public sealed class FinishPdfTests : DatabaseTestBase
{
    private readonly AppPaths _paths = new(Path.Combine(Path.GetTempPath(), "NinePins.Tests", $"FinishPdf-{Guid.NewGuid():N}"));
    private readonly FakeDialogs _dialogs = new();
    private readonly FakeLauncher _launcher = new();
    private readonly Mock<IPrintService> _printers = new();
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
    public async Task FinishCommand_Confirmed_PrintDialogShown()
    {
        ChooseInPrintDialog(null);
        var finish = OpenPage(report => report.Reopen()).Finish;

        await finish.FinishCommand.ExecuteAsync(null);

        Assert.True(finish.IsFinished);
        Assert.True(Assert.IsType<PrintViewModel>(Assert.Single(_dialogs.ShownDialogs)).AsksCopies);
        Assert.Equal("FinishView.FinishTitle", Assert.Single(_dialogs.Shown).Title.Get(_localizer));
        Assert.Empty(_launcher.OpenedFiles);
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
        Assert.Empty(_dialogs.ShownDialogs);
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
    public async Task PrintTallySheetCommand_OpenAsPdf_PdfOpened()
    {
        ChooseInPrintDialog(new PrintChoice(null, 1));
        var results = OpenPage().Results;
        try
        {
            await results.PrintTallySheetCommand.ExecuteAsync(null);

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
    public async Task PrintLineUpSheetCommand_OpenAsPdf_PdfOpened()
    {
        ChooseInPrintDialog(new PrintChoice(null, 1));
        var lineUp = OpenPage().LineUp;
        try
        {
            await lineUp.PrintLineUpSheetCommand.ExecuteAsync(null);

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

    [Fact]
    public async Task PrintCommand_PrinterAndCopiesChosen_SentToThePrinter()
    {
        SetUpPrinters(new PrinterInfo("Office", false, false), new PrinterInfo("Alley", true, false), new PrinterInfo("PDF file", false, true));
        PrintDeliveryOptions? sent = null;
        _printers.Setup(p => p.SubmitAsync(It.IsAny<PrintJob>(), It.IsAny<PrintDeliveryOptions>(), It.IsAny<CancellationToken>()))
            .Callback((PrintJob _, PrintDeliveryOptions delivery, CancellationToken _) => sent = delivery)
            .ReturnsAsync(new PrintSubmission("Office", "1", 1, 3, null));
        ChooseInPrintDialog(new PrintChoice("Office", 3));

        await OpenFinishedReport().PrintCommand.ExecuteAsync(null);

        var dialog = Assert.IsType<PrintViewModel>(Assert.Single(_dialogs.ShownDialogs));
        Assert.Equal(["Office", "Alley"], dialog.Printers);
        Assert.Equal("Alley", dialog.SelectedPrinter);
        Assert.True(dialog.AsksCopies);
        Assert.NotNull(sent);
        Assert.Equal("Office", sent.PrinterName);
        Assert.Equal(3, sent.Copies);
        Assert.Equal(PrintDuplex.SingleSided, sent.Duplex);
        Assert.Empty(_dialogs.Shown);
        Assert.Empty(_launcher.OpenedFiles);
    }

    [Theory]
    [InlineData(PrinterFailureReason.Unreachable, "Common.PrintFailed")]
    [InlineData(PrinterFailureReason.DeliveryUncertain, "Common.PrintUncertain")]
    public async Task PrintCommand_PrinterFails_Message(PrinterFailureReason reason, string message)
    {
        SetUpPrinters(new PrinterInfo("Alley", true, false));
        _printers.Setup(p => p.SubmitAsync(It.IsAny<PrintJob>(), It.IsAny<PrintDeliveryOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new PrinterException(reason, "printer error", null));
        ChooseInPrintDialog(new PrintChoice("Alley", 1));
        var finish = OpenFinishedReport();

        await finish.PrintCommand.ExecuteAsync(null);

        Assert.Equal(message, Assert.Single(_dialogs.Shown).Message.Get(_localizer));
        Assert.Null(finish.PrintStatus);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CanCloseAsync_WhilePrinting_WaitsAndClosesOnlyIfPrinted(bool succeeds)
    {
        var opener = TestPages.CreateOpener(Database, _dialogs, printers: _printers.Object, time: TimeProvider.System);
        var submission = await StartPrintingAsync(opener);

        var canClose = TestPages.CreateMain(new NavigationService(), Database, opener: opener).CanCloseAsync();

        Assert.False(canClose.IsCompleted);
        if (succeeds)
        {
            submission.SetResult(new PrintSubmission("Alley", "1", 1, 1, null));
        }
        else
        {
            submission.SetException(new PrinterException(PrinterFailureReason.Unreachable, "printer error", null));
        }
        Assert.Equal(succeeds, await canClose);
    }

    [Fact]
    public async Task CanCloseAsync_PrinterDoesNotAnswer_ClosesAfterTheTimeLimit()
    {
        var opener = TestPages.CreateOpener(Database, _dialogs, printers: _printers.Object);
        await StartPrintingAsync(opener);

        Assert.True(await TestPages.CreateMain(new NavigationService(), Database, opener: opener).CanCloseAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PrintAndOpenPdfCommand_OneIsRunning_OtherDisabled(bool prints)
    {
        ChooseInPrintDialog(new PrintChoice(null, 1));
        var finish = OpenFinishedReport();
        var (running, other) = prints
            ? (finish.PrintCommand, finish.OpenPdfCommand)
            : (finish.OpenPdfCommand, finish.PrintCommand);
        var canExecute = new List<bool>();
        other.CanExecuteChanged += (_, _) => canExecute.Add(other.CanExecute(null));
        try
        {
            var execution = running.ExecuteAsync(null);

            Assert.False(canExecute[^1]);
            await execution;
            Assert.True(other.CanExecute(null));
        }
        finally
        {
            Directory.Delete(_paths.DataDirectory, true);
        }
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(20, true)]
    [InlineData(21, false)]
    public void PrintDialog_Copies_PrintOnlyIfValid(int? copies, bool canPrint)
    {
        var dialog = new PrintViewModel(new NotLocalized("Print"), [new PrinterInfo("Alley", true, false)], true) { Copies = copies };

        Assert.Equal(canPrint, dialog.PrintCommand.CanExecute(null));
    }

    [Theory]
    [InlineData("Alley", "Fax", "Alley", "Alley")]
    [InlineData(null, "Fax", "Alley", null)]
    [InlineData(null, "Alley", null, "Alley")]
    public void PrintDialog_Printers_OnlyDefaultOrSinglePrinterPreselected(string? defaultPrinter, string first, string? second, string? expected)
    {
        var printers = new[] { first, second }.OfType<string>().Select(name => new PrinterInfo(name, name == defaultPrinter, false));

        var dialog = new PrintViewModel(new NotLocalized("Print"), [.. printers], false);

        Assert.Equal(expected, dialog.SelectedPrinter);
        Assert.Equal(expected is not null, dialog.PrintCommand.CanExecute(null));
    }

    /// <returns>ends the printing, which has reached the printer</returns>
    private async Task<TaskCompletionSource<PrintSubmission>> StartPrintingAsync(MatchDocumentOpener opener)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var submission = new TaskCompletionSource<PrintSubmission>(TaskCreationOptions.RunContinuationsAsynchronously);
        SetUpPrinters(new PrinterInfo("Alley", true, false));
        _printers.Setup(p => p.SubmitAsync(It.IsAny<PrintJob>(), It.IsAny<PrintDeliveryOptions>(), It.IsAny<CancellationToken>()))
            .Callback(started.SetResult)
            .Returns(submission.Task);
        ChooseInPrintDialog(new PrintChoice("Alley", 1));

        OpenPage(opener: opener).Finish.PrintCommand.Execute(null);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
        return submission;
    }

    private void SetUpPrinters(params PrinterInfo[] printers) =>
        _printers.Setup(p => p.GetPrintersAsync(It.IsAny<CancellationToken>())).ReturnsAsync(printers);

    private void ChooseInPrintDialog(PrintChoice? choice)
    {
        if (_printers.Setups.Count == 0)
        {
            SetUpPrinters();
        }
        _dialogs.DialogAnswer = _ => choice;
    }

    private FinishViewModel OpenFinishedReport() => OpenPage().Finish;

    /// <param name="change">changes the finished report before it is stored</param>
    private MatchReportViewModel OpenPage(Action<MatchReport>? change = null, MatchDocumentOpener? opener = null)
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
        var page = TestPages.CreateMatchReport(Database, _dialogs, navigation: navigation, launcher: _launcher, paths: _paths,
            printers: _printers.Object, documentOpener: opener);
        page.ReportId = report.Id;
        page.SelectedArea = MatchReportArea.Finish;
        navigation.NavigateToAsync(page).GetAwaiter().GetResult();
        return page;
    }
}
