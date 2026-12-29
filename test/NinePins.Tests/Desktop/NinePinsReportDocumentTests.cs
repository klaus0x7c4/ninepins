using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Tests.GameSystems;
using NinePins.Tests.MatchReports;
using OfficeIMO.Excel;
using OfficeIMO.Pdf;

namespace NinePins.Tests.Desktop;

/// <summary>
/// NinePins' own match report: the cells of the filled template and the PDF
/// </summary>
public sealed class NinePinsReportDocumentTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "NinePins.Tests", $"Documents-{Guid.NewGuid():N}");
    private readonly MatchReportTestData _data = new(playersPerTeam: 6);
    private readonly NinePinsReportDocument _document = new(
        NullLogger<NinePinsReportDocument>.Instance, NullLogger<LocalizerBase>.Instance, new AppVersion("0.4.0-dev+7f561d0c"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, true);
        }
    }

    [Fact]
    public void Fill_Header_MatchData()
    {
        var report = CreateReport();
        report.MatchNumber = "102";
        report.MatchDay = 3;

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["K1"] = "TKX",
            ["A3"] = "6 x 120 Wurf",
            ["E3"] = "Punktspiel",
            ["E4"] = "Männer",
            ["P3"] = "Musterstadt",
            ["V3"] = "26.09.2026",
            ["P4"] = "Kegelsportzentrum",
            ["P5"] = "12:45 Uhr",
            ["V5"] = "16:10 Uhr",
            ["P6"] = "Landesklasse Männer",
            ["P7"] = "102",
            ["V7"] = "3",
            ["D8"] = "KSV Musterstadt I",
            ["R8"] = "SV Beispielhausen II",
            ["N58"] = "Testkegel",
            ["A65"] = "Erstellt mit NinePins 0.4.0-dev",
        });
    }

    [Fact]
    public void Fill_Positions_PlayersLanesAndPoints()
    {
        using var document = _document.Fill(CreateReport());

        AssertCells(document, new()
        {
            // host 1: (2, 43, 97), (4, 35, 78), (2, 35, 67), (0, 43, 76) against 159, 139, 112, 134
            ["A11"] = "Heim-1",
            ["A12"] = "03.81",
            ["B11"] = "Heim, Spieler1",
            ["B14"] = "",
            ["E11"] = "2",
            ["F11"] = "43",
            ["G11"] = "97",
            ["H11"] = "140",
            ["J11"] = "0",
            ["H12"] = "113",
            ["H14"] = "102",
            ["H15"] = "119",
            ["E16"] = "8",
            ["F16"] = "156",
            ["G16"] = "318",
            ["H16"] = "474",
            ["J16"] = "0",
            ["K11"] = "0",
            ["L11"] = "6",
            // guest 1 in the same rows, guest 6 in the last block
            ["O11"] = "Gast-1",
            ["P11"] = "Gast, Spieler1",
            ["V11"] = "159",
            ["X16"] = "4",
            ["Y11"] = "1",
            ["P46"] = "Gast, Spieler6",
            ["V46"] = "152",
        });
    }

    [Fact]
    public void Fill_Result_SameAsScore()
    {
        var report = CreateReport();
        var score = report.Score();

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["H53"] = "3112",
            ["V53"] = "3130",
            ["D54"] = "3112",
            ["R54"] = "3130",
            ["J53"] = German(score.Host.SetPoints),
            ["X53"] = German(score.Guest.SetPoints),
            ["K53"] = "2",
            ["Y53"] = "4",
            ["J54"] = "0",
            ["X54"] = "2",
            ["L54"] = "2",
            ["N54"] = "6",
            ["L55"] = "0",
            ["N55"] = "2",
            ["H55"] = "Tabellenpunkte",
            ["A56"] = "",
        });
    }

    [Fact]
    public void Fill_TiedLane_HalfPointWithComma()
    {
        var report = CreateReport();
        report.GuestTeam.GetPosition(1).SetLaneResult(1, ScoringTestData.Sample6PlayersHost[0][0]);

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["J11"] = "0,5", ["X11"] = "0,5" });
    }

    [Fact]
    public void Fill_SubstituteAndStandIn_BesideTheirRows()
    {
        var report = _data.CreateReport();
        report.HostTeam.GetPosition(1).SetPlayer(_data.HostPlayers[0], _data.AgeGroups, StandInMarker.FromOtherTeam);
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[6], _data.AgeGroups);

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["B11"] = "Heim, Spieler1 [E]",
            ["A14"] = "Heim-7",
            ["A15"] = "03.87",
            ["B14"] = "Heim, Spieler7",
        });
    }

    [Fact]
    public void Fill_LongName_SplitAfterTheLastName()
    {
        _data.HostPlayers[0].LastName = "Mustermann-Beispielhuber";
        _data.HostPlayers[0].FirstName = "Maximilian Alexander";

        using var document = _document.Fill(CreateReport());

        AssertCells(document, new() { ["B11"] = "Mustermann-Beispielhuber,\nMaximilian Alexander" });
    }

    [Fact]
    public void Render_LongName_TextsDoNotOverlap()
    {
        _data.HostPlayers[0].FirstName = "MAGDALENA MARIA";
        _data.HostPlayers[0].LastName = "WAGENKNECHT-HOHMANN";
        var report = CreateReport();

        using var document = _document.Fill(report);

        var pdf = _document.Render(document, _document.CreatePdfOptions(report));
        PdfAssert.TextsDoNotOverlap(PdfDocument.Load(pdf, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Fill_ChecklistAndSignatures_CrossesAndNames()
    {
        var report = CreateReport();
        report.ChecklistItems[0].Answer = true;
        report.ChecklistItems[1].Answer = false;
        report.HostTeam.RefereeOk = true;
        report.GuestTeam.RefereeOk = false;
        report.RefereeName = "Probe";

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["A57"] = "1) Bahn/Kugelmaterial in Ordnung",
            ["I57"] = "X",
            ["K57"] = "",
            ["A58"] = "2) Protest",
            ["I58"] = "",
            ["K58"] = "X",
            ["I60"] = "X",
            ["Y60"] = "X",
            ["A64"] = "Heimmannschaft: Mustermann",
            ["I64"] = "Schiedsrichter: Probe",
            ["R64"] = "Gastmannschaft: Beispiel",
        });
    }

    [Fact]
    public void Fill_MoreChecklistItemsThanBoxes_AppendedToRemarks()
    {
        foreach (var number in Enumerable.Range(3, 6))
        {
            _data.Association.AddChecklistItem($"Punkt {number}");
        }
        var report = CreateReport();
        report.ChecklistItems[6].Answer = true;
        report.Remarks = "Erste Zeile";

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["Q59"] = "6) Punkt 6",
            ["A62"] = "Erste Zeile\n7) Punkt 7: ja\n8) Punkt 8: –",
        });
    }

    [Fact]
    public void Fill_ChecklistItemTooLongForItsBox_InRemarksAndNextItemInTheBox()
    {
        var text = new string('x', 60);
        _data.Association.AddChecklistItem(text);
        _data.Association.AddChecklistItem("Sonstiges");
        var report = CreateReport();
        report.ChecklistItems[2].Answer = false;

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["A59"] = "4) Sonstiges", ["A62"] = $"3) {text}: nein" });
    }

    [Theory]
    [InlineData(6)]
    [InlineData(20)]
    [InlineData(36)]
    public void Fill_LongRemarks_RowHighEnoughForAllLines(int lines)
    {
        var report = CreateReport();
        report.Remarks = string.Join('\n', Enumerable.Range(1, lines));

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["A62"] = report.Remarks });
        // the PDF renderer needs almost 11 pt per line; a cut off line is still found by a text extraction
        Assert.InRange(RowHeight(document, 62), 11 * lines, 409);
    }

    [Fact]
    public void Fill_RemarksWithTooManyLines_ContinuousText()
    {
        var report = CreateReport();
        report.Remarks = string.Join('\n', Enumerable.Range(1, 41));

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["A62"] = string.Join(" / ", Enumerable.Range(1, 41)) });
    }

    [Fact]
    public void SavePdf_RemarksAndChecklistHigherThanTheMaximum_PdfCreated()
    {
        for (var number = 0; number < 40; number++)
        {
            _data.Association.AddChecklistItem(new string('x', ChecklistTemplateItem.MaxTextLength));
        }
        var report = CreateReport();
        report.Remarks = string.Join('\n', Enumerable.Repeat("x", MatchReport.MaxRemarksLength / 2));

        Assert.True(File.Exists(_document.SavePdf(report, _directory)));
    }

    [Fact]
    public void Fill_TextLikeAFormula_StaysText()
    {
        var report = CreateReport();
        report.Remarks = "=1+1";

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["A62"] = "=1+1" });
    }

    [Fact]
    public void Fill_ControlCharacters_LineBreaksKeptAndOthersRemoved()
    {
        var report = CreateReport();
        report.Remarks = "Zeile 1\vZeile 2\r\nZeile\t3\u0001";
        report.RefereeName = "Pro\u0002be";

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["A62"] = "Zeile 1\nZeile 2\nZeile\t3", ["I64"] = "Schiedsrichter: Probe" });
    }

    [Theory]
    [InlineData("Zeile 1\vZeile 2\u0001")]
    [InlineData("Zeile 1\tnach Tabulator")]
    public void SavePdf_ControlCharacters_IsPdfA(string remarks)
    {
        _data.HostTeam.Name = "SpG\vMuster\u0001";
        _data.League.Name = "Landes\vliga";
        var report = CreateReport();
        report.Remarks = remarks;

        var file = _document.SavePdf(report, _directory);

        // PDF/A, not the plain PDF of the fallback
        Assert.Contains("pdfaid", Encoding.UTF8.GetString(File.ReadAllBytes(file)), StringComparison.Ordinal);
        var text = PdfDocument.Load(file, cancellationToken: TestContext.Current.CancellationToken)
            .ExtractText(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Contains("Zeile 1", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Fill_DecidedBySuddenVictory_PinsAndWinnerInsteadOfTablePoints()
    {
        _data.League.SuddenVictory = true;
        var report = CreateReport();
        MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample6PlayersHost);
        report.AddSuddenVictoryRound(45, 42);

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["L54"] = "4",
            ["N54"] = "4",
            ["H55"] = "Sudden Victory",
            ["L55"] = "45",
            ["N55"] = "42",
            ["A56"] = "Sieger nach Sudden Victory ist KSV Musterstadt I",
        });
    }

    [Fact]
    public void Fill_SuddenVictoryNotNeeded_OnlyWinner()
    {
        _data.League.SuddenVictory = true;

        using var document = _document.Fill(CreateReport());

        AssertCells(document, new()
        {
            ["L54"] = "2",
            ["N54"] = "6",
            ["L55"] = "",
            ["N55"] = "",
            ["A56"] = "Sieger nach Mannschaftspunkten ist SV Beispielhausen II",
        });
    }

    [Fact]
    public void Fill_WonBySetPoints_WinnerBySetPoints()
    {
        using var document = _document.Fill(MatchReportTestData.CreateSetPointsWin());

        AssertCells(document, new() { ["L54"] = "3", ["N54"] = "3", ["A56"] = "Sieger nach Satzpunkten ist KSV Musterstadt I" });
    }

    [Fact]
    public void Fill_AbortedInTheFirstLanes_ScoreAtTheAbort()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 150, 1));
        report.GuestTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 140, 1));
        report.Abort();

        using var document = _document.Fill(report);

        AssertCells(document, new()
        {
            ["A1"] = "Spielbericht (abgebrochen)",
            ["H11"] = "150",
            ["H12"] = "",
            ["J11"] = "1",
            ["L11"] = "",
            ["L53"] = "Stand",
            ["L54"] = "0",
            ["N54"] = "0",
            ["L55"] = "",
            ["N55"] = "",
            ["A56"] = "",
        });
        // the title is longer than its cell
        Assert.True(document.Sheets[0].Cell("A1").ShrinkToFit);
    }

    [Fact]
    public void Fill_AbortedWithPositionsEmptyOnBothSides_NoPointsForThem()
    {
        var report = _data.CreateReport();
        report.HostTeam.GetPosition(1).SetPlayer(_data.HostPlayers[0], _data.AgeGroups);
        report.GuestTeam.GetPosition(1).SetPlayer(_data.GuestPlayers[0], _data.AgeGroups);
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(100, 150, 1));
        report.GuestTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 140, 1));
        report.Abort();

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["J11"] = "1", ["J18"] = "", ["K18"] = "", ["L54"] = "0", ["N54"] = "0" });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SavePdf_AbortedWithAllResults_NoWinnerAndNoTablePoints(bool suddenVictory)
    {
        _data.League.SuddenVictory = suddenVictory;
        var report = CreateReport();
        report.Abort();

        var file = _document.SavePdf(report, _directory);

        var cancellationToken = TestContext.Current.CancellationToken;
        var text = PdfDocument.Load(file, cancellationToken: cancellationToken).ExtractText(cancellationToken: cancellationToken);
        Assert.Contains("Spielbericht (abgebrochen)", text, StringComparison.Ordinal);
        Assert.DoesNotMatch("Tabellenpunkte|Endstand|Sieger", text);
    }

    [Fact]
    public void SavePdf_AbortedDuringSuddenVictory_PinsOfTheRoundsWithoutWinner()
    {
        _data.League.SuddenVictory = true;
        var report = CreateReport();
        MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample6PlayersHost);
        report.AddSuddenVictoryRound(22, 22);
        report.Abort();

        using var document = _document.Fill(report);
        var file = _document.SavePdf(report, _directory);

        AssertCells(document, new()
        {
            ["L53"] = "Stand",
            ["L54"] = "4",
            ["N54"] = "4",
            ["H55"] = "Sudden Victory",
            ["L55"] = "22",
            ["N55"] = "22",
            ["A56"] = "",
        });
        // the row is not hidden
        var cancellationToken = TestContext.Current.CancellationToken;
        var text = PdfDocument.Load(file, cancellationToken: cancellationToken).ExtractText(cancellationToken: cancellationToken);
        Assert.Contains("Sudden Victory", text, StringComparison.Ordinal);
        Assert.DoesNotMatch("Tabellenpunkte|Endstand|Sieger", text);
    }

    [Fact]
    public void Fill_100ThrowsAborted_DifferenceOfTheLanesEnteredOnBothSides()
    {
        var report = new MatchReportTestData(GameSystem.Throws100, 4).CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(150, 210, 3));
        report.HostTeam.GetPosition(1).SetLaneResult(2, new LaneResult(150, 220, 3));
        report.GuestTeam.GetPosition(1).SetLaneResult(1, new LaneResult(150, 215, 3));
        report.Abort();

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["D54"] = "430", ["R54"] = "215", ["L53"] = "", ["L54"] = "− 5 +", ["L55"] = "" });
    }

    [Fact]
    public void SavePdf_SuddenVictoryNotNeeded_WinnerWithoutTablePoints()
    {
        _data.League.SuddenVictory = true;

        var file = _document.SavePdf(CreateReport(), _directory);

        var cancellationToken = TestContext.Current.CancellationToken;
        var text = PdfDocument.Load(file, cancellationToken: cancellationToken).ExtractText(cancellationToken: cancellationToken);
        Assert.Contains("Sieger nach Mannschaftspunkten ist SV Beispielhausen II", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Tabellenpunkte", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Fill_FourPlayers_ResultBelowTheHiddenBlocks()
    {
        using var document = _document.Fill(MatchReportTestData.CreateSampleReport());

        AssertCells(document, new()
        {
            ["A3"] = "4 x 120 Wurf",
            ["B32"] = "Heim, Spieler4",
            ["P32"] = "Gast, Spieler4",
            ["A39"] = "",
            ["H53"] = "1991",
            ["V53"] = "2035",
            ["L54"] = "2",
            ["N54"] = "4",
            ["L55"] = "0",
            ["N55"] = "2",
            ["A64"] = "Heimmannschaft: Mustermann",
        });
    }

    [Fact]
    public void Fill_100Throws_TwoLanesPlacementAndTablePoints()
    {
        using var document = _document.Fill(CreateTotalPinsReport(GameSystem.Throws100, 4));

        AssertCells(document, new()
        {
            ["A3"] = "4 x 100 Wurf",
            ["E11"] = "3",
            ["F11"] = "61",
            ["G11"] = "150",
            ["H11"] = "211",
            ["H12"] = "212",
            ["H14"] = "",
            ["H15"] = "",
            ["H16"] = "423",
            ["J10"] = "",
            ["K10"] = "Pz",
            ["K11"] = "4",
            ["Y11"] = "4",
            ["K32"] = "1",
            ["H53"] = "1716",
            ["D54"] = "1716",
            ["R54"] = "1708",
            ["L53"] = "",
            ["E54"] = "",
            ["L54"] = "+ 8 −",
            ["G55"] = "Tabellenpunkte",
            ["L55"] = "2",
            ["N55"] = "0",
        });
    }

    [Theory]
    [InlineData(200, "− 11 +")]
    [InlineData(211, "± 0")]
    public void Fill_100Throws_PinDifference(int hostPins, string expected)
    {
        var report = CreateTotalPinsReport(GameSystem.Throws100, 4);
        MatchReportTestData.EnterResults(report.GuestTeam, report.HostTeam.GetLaneResults()!);
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(150, hostPins, 3));

        using var document = _document.Fill(report);

        AssertCells(document, new() { ["L54"] = expected });
    }

    [Fact]
    public void Fill_200Throws_FourLanes()
    {
        using var document = _document.Fill(CreateTotalPinsReport(GameSystem.Throws200, 6));

        AssertCells(document, new()
        {
            ["A3"] = "6 x 200 Wurf",
            ["H11"] = "211",
            ["H12"] = "212",
            ["H14"] = "213",
            ["H15"] = "214",
            ["H16"] = "850",
            ["B46"] = "Heim, Spieler6",
            ["K46"] = "1",
            ["D54"] = "5220",
        });
    }

    [Theory]
    [InlineData(GameSystem.Throws100, 4)]
    [InlineData(GameSystem.Throws100, 6)]
    [InlineData(GameSystem.Throws200, 6)]
    public void SavePdf_TotalPinsGameSystem_NoSetPointsAndMatchPoints(GameSystem gameSystem, int players)
    {
        var file = _document.SavePdf(CreateTotalPinsReport(gameSystem, players), _directory);

        var cancellationToken = TestContext.Current.CancellationToken;
        var text = PdfDocument.Load(file, cancellationToken: cancellationToken).ExtractText(cancellationToken: cancellationToken);
        Assert.Contains("Tabellenpunkte", text, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\b(SP|MP|Kegelpunkte|Endstand)\b", text);
    }

    [Fact]
    public void SavePdf_CompleteReport_PdfNamedAfterTheMatch()
    {
        var report = CreateReport();

        var file = _document.SavePdf(report, _directory);

        Assert.Equal($"2026-09-26 KSV Musterstadt I - SV Beispielhausen II ({report.Id.ToString()[^6..]}).pdf", Path.GetFileName(file));
        Assert.Equal("%PDF", Encoding.ASCII.GetString(File.ReadAllBytes(file), 0, 4));
    }

    [Fact]
    public void SavePdf_TwoMatchesWithSameTeamNamesAndDate_OnePdfPerMatch()
    {
        var report = CreateReport();
        var otherReport = CreateReport();

        var file = _document.SavePdf(report, _directory);
        var otherFile = _document.SavePdf(otherReport, _directory);
        var fileAgain = _document.SavePdf(report, _directory);

        Assert.NotEqual(file, otherFile);
        Assert.Equal(file, fileAgain);
        Assert.Equal(2, Directory.GetFiles(_directory, "*.pdf").Length);
    }

    [Fact]
    public void SavePdf_CompleteReport_DocumentProperties()
    {
        _data.HostTeam.Name = "SV Grün-Weiß Möhren";

        var pdf = PdfDocument.Load(_document.SavePdf(CreateReport(), _directory), cancellationToken: TestContext.Current.CancellationToken);

        var properties = pdf.Properties;
        Assert.Equal("Spielbericht SV Grün-Weiß Möhren - SV Beispielhausen II, 26.09.2026", properties.Title);
        Assert.Equal("SV Grün-Weiß Möhren", properties.Author);
        Assert.Equal("Punktspiel, Landesklasse Männer", properties.Subject);
        Assert.Equal("NinePins 0.4.0-dev (7f561d0)", properties.Keywords);
    }

    [Fact]
    public void SavePdf_CompleteReport_IsPdfA2U()
    {
        var pdf = Encoding.UTF8.GetString(File.ReadAllBytes(_document.SavePdf(CreateReport(), _directory)));

        Assert.Matches("pdfaid:part(>|=\")2", pdf);
        Assert.Matches("pdfaid:conformance(>|=\")U", pdf);
    }

    [Fact]
    public void Render_ShippedFonts_NoSystemFontsUsed()
    {
        var report = CreateReport();
        var portable = _document.CreatePdfOptions(report);
        portable.ResourcePolicy = PdfResourcePolicy.CreatePortableDeterministic();
        using var document = _document.Fill(report);
        using var portableDocument = _document.Fill(report);

        var pdf = _document.Render(document, _document.CreatePdfOptions(report));

        Assert.Equal(_document.Render(portableDocument, portable), pdf);
    }

    [Fact]
    public void Render_FontsNotEmbedded_PlainPdf()
    {
        using var document = _document.Fill(CreateReport());

        var pdf = Encoding.UTF8.GetString(_document.Render(document, new PdfCreateOptions { EmbedDefaultFonts = false }));

        Assert.StartsWith("%PDF", pdf, StringComparison.Ordinal);
        Assert.DoesNotContain("pdfaid", pdf, StringComparison.Ordinal);
    }

    [Fact]
    public void SavePdf_FourPlayers_OnlyFourBlocksPrinted()
    {
        var file = _document.SavePdf(MatchReportTestData.CreateSampleReport(), _directory);

        var cancellationToken = TestContext.Current.CancellationToken;
        var text = PdfDocument.Load(file, cancellationToken: cancellationToken).ExtractText(cancellationToken: cancellationToken);
        Assert.Equal(2 * 4, text.Split("Auswechselspieler").Length - 1);
    }

    [Fact]
    public void SavePdf_TeamNameWithSlash_ValidFileName()
    {
        _data.HostTeam.Name = "SpG Muster/Probe";

        var report = CreateReport();

        var file = _document.SavePdf(report, _directory);

        Assert.Equal($"2026-09-26 SpG Muster_Probe - SV Beispielhausen II ({report.Id.ToString()[^6..]}).pdf", Path.GetFileName(file));
        Assert.True(File.Exists(file));
    }

    /// <summary>
    /// every lane one pin more than the one before, every position two more per lane; the guest has two pins less on lane 1
    /// </summary>
    private static MatchReport CreateTotalPinsReport(GameSystem gameSystem, int players)
    {
        var report = new MatchReportTestData(gameSystem, players).CreateReportWithLineUp();
        foreach (var team in new[] { report.HostTeam, report.GuestTeam })
        {
            foreach (var position in team.Positions)
            {
                for (var lane = 1; lane <= report.Rules.LaneCount; lane++)
                {
                    var guestPins = team.Side == MatchSide.Guest && lane == 1 ? 2 : 0;
                    position.SetLaneResult(lane, new LaneResult(150, 208 + lane + 2 * position.Number - guestPins, 3));
                }
            }
        }
        return report;
    }

    private MatchReport CreateReport()
    {
        var report = _data.CreateReportWithLineUp();
        MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Sample6PlayersHost);
        MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample6PlayersGuest);
        report.StartTime = new TimeOnly(12, 45);
        report.EndTime = new TimeOnly(16, 10);
        report.HostTeam.CaptainName = "Mustermann";
        report.GuestTeam.CaptainName = "Beispiel";
        return report;
    }

    private static string? German(decimal? points) => points?.ToString("0.#", CultureInfo.GetCultureInfo("de-DE"));

    private static double RowHeight(ExcelDocument document, int row)
    {
        using var stream = new MemoryStream();
        document.Save(stream, cancellationToken: TestContext.Current.CancellationToken);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        using var sheet = archive.Entries.Single(e => e.FullName.StartsWith("xl/worksheets/sheet", StringComparison.Ordinal)).Open();
        return (double)XDocument.Load(sheet).Descendants()
            .Single(e => e.Name.LocalName == "row" && (int?)e.Attribute("r") == row).Attribute("ht")!;
    }

    private static void AssertCells(ExcelDocument document, Dictionary<string, string?> expected)
    {
        var sheet = document.Sheets[0];
        Assert.Equal(expected, expected.Keys.ToDictionary(
            address => address,
            address => (string?)(sheet.Cell(address).GetFormattedText(CultureInfo.InvariantCulture) ?? string.Empty)));
    }
}
