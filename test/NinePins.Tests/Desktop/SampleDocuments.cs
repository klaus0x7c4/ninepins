using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Tests.GameSystems;
using NinePins.Tests.MatchReports;

namespace NinePins.Tests.Desktop;

/// <summary>
/// writes every document with invented data to build/samples/, to look at them; not part of a normal test run, started
/// by .claude/skills/check-documents/check.ps1
/// </summary>
public sealed class SampleDocuments
{
    // the tests run in build/test/<configuration>/
    private static readonly string Folder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "samples"));

    [Theory(Explicit = true)]
    [InlineData(GameSystem.Throws120, 4)]
    [InlineData(GameSystem.Throws120, 6)]
    [InlineData(GameSystem.Throws100, 4)]
    [InlineData(GameSystem.Throws100, 6)]
    [InlineData(GameSystem.Throws200, 6)]
    public void Write_GameSystem_AllDocuments(GameSystem gameSystem, int players)
    {
        var report = CreateReport(gameSystem, players);

        foreach (var document in CreateDocuments())
        {
            Write(document, report, $"{gameSystem}-{players}");
        }
    }

    [Fact(Explicit = true)]
    public void Write_SuddenVictory_MatchReport()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw();
        report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(25, 22);

        Write(CreateDocuments().OfType<NinePinsReportDocument>().Single(), report, "SuddenVictory");
    }

    private static MatchDocument[] CreateDocuments()
    {
        var localizerLog = NullLogger<LocalizerBase>.Instance;
        return
        [
            new NinePinsReportDocument(NullLogger<NinePinsReportDocument>.Instance, localizerLog, TestPages.Version),
            new TallySheetDocument(NullLogger<TallySheetDocument>.Instance, localizerLog, TestPages.Version),
            new LineUpSheetDocument(NullLogger<LineUpSheetDocument>.Instance, localizerLog, TestPages.Version),
        ];
    }

    private static MatchReport CreateReport(GameSystem gameSystem, int players)
    {
        var report = new MatchReportTestData(gameSystem, players).CreateReportWithLineUp();
        var lanes = report.Rules.LaneCount;
        var (host, guest) = (gameSystem, players) switch
        {
            (GameSystem.Throws120, 4) => (ScoringTestData.Sample4PlayersHost, ScoringTestData.Sample4PlayersGuest),
            (GameSystem.Throws120, 6) => (ScoringTestData.Sample6PlayersHost, ScoringTestData.Sample6PlayersGuest),
            _ => (ScoringTestData.Team(players, lanes, ScoringTestData.Lane(3, 62, 148)),
                ScoringTestData.Team(players, lanes, ScoringTestData.Lane(5, 57, 151))),
        };
        MatchReportTestData.EnterResults(report.HostTeam, host);
        MatchReportTestData.EnterResults(report.GuestTeam, guest);
        report.StartTime = new TimeOnly(12, 45);
        report.EndTime = new TimeOnly(16, 10);
        report.HostTeam.CaptainName = "Mustermann";
        report.GuestTeam.CaptainName = "Beispiel";
        return report;
    }

    private static void Write(MatchDocument document, MatchReport report, string name)
    {
        var pdf = document.CreatePdf(report);

        Assert.NotEmpty(pdf);
        Directory.CreateDirectory(Folder);
        File.WriteAllBytes(Path.Combine(Folder, $"{document.GetType().Name}-{name}.pdf"), pdf);
    }
}
