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
/// the tally sheet: the cells of the filled template and the pages of the PDF
/// </summary>
public sealed class TallySheetDocumentTests
{
    private readonly TallySheetDocument _document = new(
        NullLogger<TallySheetDocument>.Instance, NullLogger<LocalizerBase>.Instance, TestPages.Version);

    /// <summary>
    /// an error would only be logged, as the user does not wait for it
    /// </summary>
    [Fact]
    public void RenderEmptyTemplate_NoReport_PdfCreated()
    {
        Assert.NotEmpty(MatchDocument.RenderEmptyTemplate());
    }

    [Fact]
    public void Fill_CompleteReport_NamesWithoutResults()
    {
        using var document = _document.Fill(MatchReportTestData.CreateSampleReport());

        var sheet = document.Sheets[0];
        Assert.Equal("KSV Musterstadt I", Text(sheet, "A2"));
        Assert.Equal("SV Beispielhausen II", Text(sheet, "B3"));
        Assert.Equal("26.09.2026", Text(sheet, "F3"));
        Assert.Equal("Heim, Spieler1", Text(sheet, "C7"));
        Assert.Equal("Satz", Text(sheet, "A9"));
        // the slip of the guest player has the same header
        Assert.Equal("KSV Musterstadt I", Text(sheet, "H2"));
        Assert.Equal("SV Beispielhausen II", Text(sheet, "I3"));
        Assert.Equal("26.09.2026", Text(sheet, "M3"));
        Assert.Equal("Gast, Spieler4", Text(sheet, "J58"));
        Assert.All(["B10", "C10", "D10", "E10", "F10", "B15", "F15", "I10", "M15"],
            address => Assert.Equal(string.Empty, Text(sheet, address)));
    }

    [Fact]
    public void Fill_PositionWithoutPlayer_NoName()
    {
        using var document = _document.Fill(new MatchReportTestData(playersPerTeam: 6).CreateReport());

        Assert.Equal("KSV Musterstadt I", Text(document.Sheets[0], "A2"));
        Assert.Equal(string.Empty, Text(document.Sheets[0], "C7"));
    }

    [Theory]
    [InlineData(GameSystem.Throws120, 4, 2, "Satz")]
    [InlineData(GameSystem.Throws120, 6, 2, "Satz")]
    [InlineData(GameSystem.Throws100, 4, 1, "Bahn")]
    [InlineData(GameSystem.Throws100, 6, 2, "Bahn")]
    [InlineData(GameSystem.Throws200, 6, 2, "Bahn")]
    public void Render_GameSystem_PagesAndSlips(GameSystem gameSystem, int players, int pages, string laneHeader)
    {
        var report = new MatchReportTestData(gameSystem, players).CreateReportWithLineUp();

        var pdf = Render(report);

        var text = pdf.ExtractText(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(pages, pdf.Pages.Count);
        Assert.Equal(2 * players, text.Split("Name:").Length - 1);
        Assert.Equal(2 * players, text.Split(laneHeader).Length - 1);
    }

    [Fact]
    public void Render_LongNames_TextsDoNotOverlap()
    {
        var data = new MatchReportTestData(playersPerTeam: 4);
        data.HostTeam.Name = new string('W', 40);
        data.GuestTeam.Name = new string('W', 26);
        data.HostPlayers[0].LastName = new string('W', 20);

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
        return sheet.Cell(address).GetFormattedText(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
