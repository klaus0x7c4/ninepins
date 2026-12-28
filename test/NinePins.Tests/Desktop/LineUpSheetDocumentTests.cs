using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.Documents;
using NinePins.Desktop.I18n;
using NinePins.Tests.MatchReports;
using OfficeIMO.Excel;
using OfficeIMO.Pdf;

namespace NinePins.Tests.Desktop;

/// <summary>
/// the line-up sheet: the cells of the filled template and the page of the PDF
/// </summary>
public sealed class LineUpSheetDocumentTests
{
    private readonly LineUpSheetDocument _document = new(
        NullLogger<LineUpSheetDocument>.Instance, NullLogger<LocalizerBase>.Instance, TestPages.Version);

    [Fact]
    public void Fill_CompleteReport_HeaderAndPlayers()
    {
        var report = MatchReportTestData.CreateSampleReport();

        using var document = _document.Fill(report);

        var sheet = document.Sheets[0];
        Assert.Equal(report.AssociationName, Text(sheet, "A1"));
        Assert.Equal("Mannschaftsaufstellung 120 Wurf", Text(sheet, "A2"));
        Assert.Equal(report.LeagueName, Text(sheet, "B4"));
        Assert.Equal("KSV Musterstadt I", Text(sheet, "B5"));
        Assert.Equal("SV Beispielhausen II", Text(sheet, "B6"));
        Assert.Equal("12:45 Uhr", Text(sheet, "B7"));
        Assert.Equal("26.09.2026", Text(sheet, "F7"));
        Assert.Equal("Heim, Spieler1", Text(sheet, "B10"));
        Assert.Equal("Gast, Spieler4", Text(sheet, "F13"));
    }

    [Fact]
    public void Fill_NoPlayersAndNoStartTime_CellsStayEmpty()
    {
        using var document = _document.Fill(new MatchReportTestData(playersPerTeam: 6).CreateReport());

        Assert.All(["B7", "B10", "F10", "B15", "F15"], address => Assert.Equal(string.Empty, Text(document.Sheets[0], address)));
    }

    [Fact]
    public void Fill_StandInAndSubstitute_MarkerAndNoSubstitute()
    {
        var data = new MatchReportTestData();
        var report = data.CreateReport();
        var position = report.HostTeam.GetPosition(1);
        position.SetPlayer(data.HostPlayers[0], data.AgeGroups, StandInMarker.FromOtherTeam);
        position.SetSubstitute(data.HostPlayers[1], data.AgeGroups);

        using var document = _document.Fill(report);

        var sheet = document.Sheets[0];
        Assert.Equal("Heim, Spieler1 [E]", Text(sheet, "B10"));
        // the reserves are filled in by hand (Q120)
        Assert.All(["B11", "B16", "B17", "B18", "B19"], address => Assert.Equal(string.Empty, Text(sheet, address)));
    }

    [Theory]
    [InlineData(GameSystem.Throws120, 4)]
    [InlineData(GameSystem.Throws120, 6)]
    [InlineData(GameSystem.Throws100, 4)]
    [InlineData(GameSystem.Throws200, 6)]
    public void Render_GameSystem_OnePageWithPositionsAndReserves(GameSystem gameSystem, int players)
    {
        var pdf = Render(new MatchReportTestData(gameSystem, players).CreateReportWithLineUp());

        var lines = pdf.ExtractText(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(pdf.Pages);
        Assert.Equal(players, lines.Split("Heim, Spieler").Length - 1);
        Assert.Equal(players, lines.Split("Gast, Spieler").Length - 1);
        Assert.Contains("Schiedsrichter", lines, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_LongNames_TextsDoNotOverlap()
    {
        var data = new MatchReportTestData(playersPerTeam: 6);
        data.HostTeam.Name = new string('W', 40);
        data.GuestTeam.Name = new string('W', 40);
        data.HostPlayers[0].LastName = new string('W', 25);
        data.GuestPlayers[0].LastName = new string('W', 25);

        PdfAssert.TextsDoNotOverlap(Render(data.CreateReportWithLineUp()));
    }

    private PdfDocument Render(MatchReport report)
    {
        using var document = _document.Fill(report);
        var pdf = _document.Render(document, _document.CreatePdfOptions(report));
        return PdfDocument.Load(pdf, cancellationToken: TestContext.Current.CancellationToken);
    }

    private static string Text(ExcelSheet sheet, string address)
    {
        return sheet.Cell(address).GetFormattedText(CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
