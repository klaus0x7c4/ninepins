using System.Globalization;
using Microsoft.Extensions.Logging;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using OfficeIMO.Excel;

namespace NinePins.Desktop.Documents;

/// <summary>
/// the tally sheet (<em>Abrechnungsblatt</em>) as PDF: a slip per player to transcribe the print-out of the lane machine,
/// to be cut out; the results are always empty (Q131)
/// </summary>
public sealed class TallySheetDocument : MatchDocument
{
    // the rows of the template: a block of 17 rows per position, from 2 on, with a page break after the third one
    private const int TemplateBlocks = 6;
    private const int FirstBlockRow = 2;
    private const int RowsPerBlock = 17;
    private const int BlocksPerPage = 3;
    private const int NameRow = 5;
    private const int LaneHeaderRow = 7;
    private const int TemplateLanes = 4;
    private const int SpaceRows = 3;

    // four slips with two lanes fit on one page with this scale
    private const uint OnePageScale = 80;

    public TallySheetDocument(ILogger<TallySheetDocument> log, ILogger<LocalizerBase> localizerLog, AppVersion version)
        : base(log, localizerLog, version)
    {
    }

    private protected override string DocumentName => "Abrechnungsblatt";

    private protected override string FileNameSuffix => " Abrechnungsblatt";

    internal override ExcelDocument Fill(MatchReport report)
    {
        var document = LoadTemplate("TallySheet");
        var sheet = document.Sheets[0];
        var laneHeader = CreateTexts(report).Get(new Localized($"ResultsView.LaneHeader.{report.GameSystem}"));
        var date = report.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        var lanes = report.Rules.LaneCount;

        for (var block = 0; block < TemplateBlocks; block++)
        {
            var row = FirstBlockRow + block * RowsPerBlock;
            if (block >= report.PlayersPerTeam)
            {
                Hide(row, RowsPerBlock);
                continue;
            }
            Hide(row + LaneHeaderRow + 1 + lanes, TemplateLanes - lanes);
            FillSlip(report.HostTeam, 0);
            FillSlip(report.GuestTeam, 7);

            void FillSlip(MatchTeam team, int columnOffset)
            {
                string Cell(char column, int rowOffset) => $"{(char)(column + columnOffset)}{row + rowOffset}";

                PutFitting(Cell('A', 0), report.HostTeam.TeamName);
                PutFitting(Cell('B', 1), report.GuestTeam.TeamName);
                Put(sheet, Cell('F', 1), date);
                // a substitute is not known yet when the sheet is printed (Q131)
                PutFitting(Cell('C', NameRow), team.Positions[block].StartingPlayer?.FullNameLastFirst);
                Put(sheet, Cell('A', LaneHeaderRow), laneHeader);
            }
        }

        // the space below the last slip could need a page of its own
        Hide(FirstBlockRow + report.PlayersPerTeam * RowsPerBlock - SpaceRows, SpaceRows);
        if (lanes < TemplateLanes && report.PlayersPerTeam == BlocksPerPage + 1)
        {
            sheet.ClearManualRowPageBreaks();
            sheet.PageSetup.Scale = OnePageScale;
        }
        return document;

        void Hide(int firstRow, int count)
        {
            for (var row = firstRow; row < firstRow + count; row++)
            {
                sheet.RowHidden(row, true);
            }
        }

        // the font gets smaller for long texts
        void PutFitting(string address, string? text)
        {
            Put(sheet, address, text);
            sheet.Cell(address).ShrinkToFit = true;
        }
    }
}
