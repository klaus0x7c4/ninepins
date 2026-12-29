using System.Globalization;
using Microsoft.Extensions.Logging;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using OfficeIMO;
using OfficeIMO.Excel;

namespace NinePins.Desktop.Documents;

/// <summary>
/// NinePins' own match report as PDF (ADR-0023, Q126): writes the values of a report into the cells of the xlsx
/// template of its game system and renders the sheet. The cell addresses follow the report of the TKV (sheet <c>DKB</c>),
/// except for the match number and match day.
/// </summary>
/// <remarks>
/// The report is a PDF only, so numbers with decimals, dates and times are written as formatted text: the PDF
/// renderer would print them with a decimal point.
/// </remarks>
public sealed class NinePinsReportDocument : MatchDocument
{
    // the rows of the templates: a block of 7 rows per position, from 10 on; like in the report of the TKV, the
    // blocks 5 and 6 are hidden for 4 players, so the rows below keep their addresses
    private const int TemplateBlocks = 6;
    private const int FirstBlockRow = 10;
    private const int RowsPerBlock = 7;
    private const double BlockHeight = 82.5;
    private const int FirstChecklistRow = 57;
    private const int ChecklistRows = 3;
    private const int RemarksRow = 62;

    // with Sudden Victory the space below the result has the winner; the remarks get lower for it if they have room
    private const int TablePointsRow = 55;
    private const int SuddenVictoryRow = TablePointsRow;
    private const int WinnerRow = 56;
    private const double WinnerRowHeight = 20;
    private const double WinnerRowExtraHeight = 15;
    private const int MaxChecklistLabelLength = 40;

    // the name cell has room for two lines: longer names are split after the last name
    private const int MaxNameLengthInOneLine = 17;

    // the remarks have the full width of the page, 8 pt: a cautious estimate that also fits capital letters, so no
    // line is cut off
    private const int RemarksCharactersPerLine = 90;
    private const double RemarksLineHeight = 11;
    private const double RemarksPadding = 4;
    private const double MaxRowHeight = 409; // limit of Excel
    private const double MinRemarksHeight = 36.5;

    public NinePinsReportDocument(
        ILogger<NinePinsReportDocument> log, ILogger<LocalizerBase> localizerLog, AppVersion version)
        : base(log, localizerLog, version)
    {
    }

    private protected override string DocumentName => "Spielbericht";

    internal override ExcelDocument Fill(MatchReport report)
    {
        // 100 and 200 throws share the template without set points and match points
        var document = LoadTemplate(HasPoints(report) ? "MatchReport.Throws120" : "MatchReport.TotalPins");
        var sheet = document.Sheets[0];
        var culture = CultureInfo.GetCultureInfo(report.CultureName);
        var score = report.Score();

        HideUnusedBlocks(sheet, report.PlayersPerTeam);
        if (report.IsAborted)
        {
            Put(sheet, "A1", "Spielbericht (abgebrochen)");
            sheet.Cell("A1").ShrinkToFit = true;
        }
        FillHeader(sheet, report, culture);
        FillTeam(sheet, report.HostTeam, score.Host, culture);
        FillTeam(sheet, report.GuestTeam, score.Guest, culture);
        FillResult(sheet, report, score, culture);
        FillChecklistAndRemarks(sheet, report);
        Put(sheet, "A65", $"Erstellt mit NinePins {Version.Version}");
        return document;
    }

    /// <summary>
    /// the game system has set points and match points
    /// </summary>
    private static bool HasPoints(MatchReport report) => report.GameSystem == GameSystem.Throws120;

    /// <summary>
    /// hides the blocks without a position
    /// </summary>
    private static void HideUnusedBlocks(ExcelSheet sheet, int players)
    {
        for (var row = FirstBlockRow + players * RowsPerBlock; row < FirstBlockRow + TemplateBlocks * RowsPerBlock; row++)
        {
            sheet.RowHidden(row, true);
        }
    }

    /// <summary>
    /// the remarks get the space of the hidden blocks, so the signatures stay at the bottom
    /// </summary>
    private static double RemarksHeight(MatchReport report)
    {
        var height = MinRemarksHeight + (TemplateBlocks - report.PlayersPerTeam) * BlockHeight;
        return report.SuddenVictory ? Math.Max(MinRemarksHeight, height - WinnerRowExtraHeight) : height;
    }

    private static double RemarksTextHeight(string text)
    {
        var lines = text.Split('\n').Sum(line => 1 + line.Length / RemarksCharactersPerLine);
        return lines * RemarksLineHeight + RemarksPadding;
    }

    private void FillHeader(ExcelSheet sheet, MatchReport report, CultureInfo culture)
    {
        var texts = CreateTexts(report);

        Put(sheet, "K1", report.AssociationName);
        Put(sheet, "A3", $"{report.PlayersPerTeam} x {report.Rules.ThrowsPerPlayer} Wurf");
        Put(sheet, "E3", texts.Get(report.MatchType));
        Put(sheet, "E4", texts.Get(report.LeagueCategory));
        Put(sheet, "P3", report.Town);
        Put(sheet, "V3", report.Date.ToString("dd.MM.yyyy", culture));
        Put(sheet, "P4", report.VenueName);
        Put(sheet, "P5", Time(report.StartTime));
        Put(sheet, "V5", Time(report.EndTime));
        Put(sheet, "P6", report.LeagueName);
        Put(sheet, "P7", report.MatchNumber);
        Put(sheet, "V7", report.MatchDay);
        Put(sheet, "D8", report.HostTeam.TeamName);
        Put(sheet, "R8", report.GuestTeam.TeamName);

        string? Time(TimeOnly? time) => time is { } value ? value.ToString("HH:mm", culture) + " Uhr" : null;
    }

    private static void FillTeam(ExcelSheet sheet, MatchTeam team, TeamScore score, CultureInfo culture)
    {
        // the guest team has the same columns as the host team, 14 columns to the right
        string Cell(char hostColumn, int row) => $"{(char)(hostColumn + (team.Side == MatchSide.Host ? 0 : 14))}{row}";

        // without the columns SP and MP the placement starts in the column of the MP
        var placementColumn = HasPoints(team.Report) ? 'L' : 'K';
        foreach (var (position, index) in team.Positions.Select((position, index) => (position, index)))
        {
            var row = FirstBlockRow + index * RowsPerBlock;
            var positionScore = score.Positions[index];
            // the lanes are printed in two pairs, beside the player and the substitute; 100 throws have only the first
            int[] laneRows = [row + 1, row + 2, row + 4, row + 5];

            PutPlayer(position.StartingPlayer, row + 1);
            PutPlayer(position.Substitute, row + 4);
            foreach (var lane in position.Lanes)
            {
                PutPins(laneRows[lane.Number - 1], lane.Misses, lane.Result.ClearingPins, lane.FullPins, lane.TotalPins);
            }
            for (var lane = 0; lane < laneRows.Length; lane++)
            {
                Put(sheet, Cell('J', laneRows[lane]), Points(positionScore.LaneSetPoints?[lane]));
            }
            PutTotals(row + 6, positionScore.Totals, positionScore.SetPoints);
            Put(sheet, Cell('K', row + 1), Points(positionScore.MatchPoints));
            Put(sheet, Cell(placementColumn, row + 1), positionScore.Placement);
        }

        PutTotals(53, score.Totals, score.SetPoints);
        Put(sheet, Cell('K', 53), Points(score.DuelMatchPoints));
        Put(sheet, Cell('D', 54), score.Totals.TotalPins);
        Put(sheet, Cell('J', 54), Points(score.AdditionalMatchPoints));

        void PutPlayer(MatchPlayer? player, int row)
        {
            if (player is null)
            {
                return;
            }
            Put(sheet, Cell('A', row), player.PassNumber);
            Put(sheet, Cell('A', row + 1), player.BirthDate.ToString("MM.yy", culture));
            var lastName = $"{player.LastName},";
            var firstName = PlayerInfoText.StandInTag(player.StandIn) is { } tag ? $"{player.FirstName} {tag}" : player.FirstName;
            var separator = lastName.Length + firstName.Length > MaxNameLengthInOneLine ? '\n' : ' ';
            var cell = sheet.Cell(Cell('B', row));
            cell.Value(WithoutControlCharacters($"{lastName}{separator}{firstName}"));
            // the font gets smaller for long names, but not in a cell with automatic line breaks
            cell.WrapText = false;
            cell.ShrinkToFit = true;
        }

        void PutTotals(int row, PinTotals totals, decimal? setPoints)
        {
            PutPins(row, totals.Misses, totals.ClearingPins, totals.FullPins, totals.TotalPins);
            Put(sheet, Cell('J', row), Points(setPoints));
        }

        void PutPins(int row, int misses, int clearing, int full, int total)
        {
            Put(sheet, Cell('E', row), misses);
            Put(sheet, Cell('F', row), clearing);
            Put(sheet, Cell('G', row), full);
            Put(sheet, Cell('H', row), total);
        }

        string? Points(decimal? points) => FormatPoints(points, culture);
    }

    private void FillResult(ExcelSheet sheet, MatchReport report, MatchScore score, CultureInfo culture)
    {
        if (report.IsAborted)
        {
            FillScoreAtAbort(sheet, report, score, culture);
            return;
        }

        if (HasPoints(report))
        {
            Put(sheet, "L54", FormatPoints(score.Host.MatchPoints, culture));
            Put(sheet, "N54", FormatPoints(score.Guest.MatchPoints, culture));
        }
        else
        {
            Put(sheet, "L54", FormatDifference(score.Host.Totals.TotalPins - score.Guest.Totals.TotalPins));
        }
        if (!report.SuddenVictory)
        {
            Put(sheet, "L55", score.Host.TablePoints);
            Put(sheet, "N55", score.Guest.TablePoints);
            return;
        }

        // a knock-out match has a winner and no table points (Q129)
        if (score.IsSuddenVictoryDraw)
        {
            PutSuddenVictory(sheet, report);
        }
        else
        {
            sheet.RowHidden(SuddenVictoryRow, true);
        }
        if (score.Winner is { } winner)
        {
            var text = new Localized($"WinCriterion.{winner.Criterion}", report.GetTeam(winner.Side).TeamName);
            Put(sheet, $"A{WinnerRow}", text.Get(CreateTexts(report)));
            sheet.SetExactRowHeight(WinnerRow, OfficeLength.Points(WinnerRowHeight));
        }
    }

    /// <summary>
    /// the score at the abort as in the app, without table points and winner: the league manager decides how the match
    /// is scored (Q94, Q133)
    /// </summary>
    private static void FillScoreAtAbort(ExcelSheet sheet, MatchReport report, MatchScore score, CultureInfo culture)
    {
        if (score.IsSuddenVictoryDraw && report.SuddenVictoryPins is not null)
        {
            PutSuddenVictory(sheet, report);
        }
        else
        {
            sheet.RowHidden(TablePointsRow, true);
        }
        if (HasPoints(report))
        {
            Put(sheet, "L53", "Stand");
            Put(sheet, "L54", FormatPoints(score.IsComplete ? score.Host.MatchPoints : score.Host.DuelMatchPoints, culture));
            Put(sheet, "N54", FormatPoints(score.IsComplete ? score.Guest.MatchPoints : score.Guest.DuelMatchPoints, culture));
        }
        else if (PinDifference.ForTeams(report.HostTeam.GetLaneResults(), report.GuestTeam.GetLaneResults()) is { } difference)
        {
            // only the lanes entered on both sides
            Put(sheet, "L54", FormatDifference(difference));
        }
    }

    private static void PutSuddenVictory(ExcelSheet sheet, MatchReport report)
    {
        Put(sheet, "H55", "Sudden Victory");
        Put(sheet, "L55", report.SuddenVictoryPins?.Host);
        Put(sheet, "N55", report.SuddenVictoryPins?.Guest);
    }

    private static void FillChecklistAndRemarks(ExcelSheet sheet, MatchReport report)
    {
        var remarks = new List<string>();
        var box = 0;
        foreach (var item in report.ChecklistItems)
        {
            var text = $"{item.Number}) {item.Text}";
            if (box >= 2 * ChecklistRows || text.Length > MaxChecklistLabelLength)
            {
                // an association can have more items than the template has boxes, and longer ones than fit there
                remarks.Add($"{text}: {item.Answer switch { true => "ja", false => "nein", null => "–" }}");
                continue;
            }
            var row = FirstChecklistRow + box % ChecklistRows;
            var isLeft = box < ChecklistRows;
            box++;
            Put(sheet, $"{(isLeft ? 'A' : 'Q')}{row}", text);
            PutAnswer(isLeft, row, item.Answer);
        }
        PutAnswer(true, FirstChecklistRow + ChecklistRows, report.HostTeam.RefereeOk);
        PutAnswer(false, FirstChecklistRow + ChecklistRows, report.GuestTeam.RefereeOk);
        Put(sheet, "N58", report.PinMaterial);

        if (!string.IsNullOrWhiteSpace(report.Remarks))
        {
            // a manual line break of Word is a vertical tab
            remarks.Insert(0, report.Remarks.Trim().Replace('\v', '\n').ReplaceLineEndings("\n"));
        }
        var height = RemarksHeight(report);
        if (remarks.Count > 0)
        {
            var text = string.Join('\n', remarks);
            if (RemarksTextHeight(text) > MaxRowHeight)
            {
                // too many short lines: continuous text needs less space, so nothing is lost
                text = string.Join(" / ", text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            }
            Put(sheet, $"A{RemarksRow}", text);
            // long remarks get a higher row; the page is scaled to fit on one sheet
            height = Math.Min(MaxRowHeight, Math.Max(height, RemarksTextHeight(text)));
        }
        sheet.SetExactRowHeight(RemarksRow, OfficeLength.Points(height));

        PutSignature("A64", "Heimmannschaft", report.HostTeam.CaptainName);
        PutSignature("I64", "Schiedsrichter", report.RefereeName);
        PutSignature("R64", "Gastmannschaft", report.GuestTeam.CaptainName);

        void PutAnswer(bool isLeft, int row, bool? answer)
        {
            if (answer is { } yes)
            {
                Put(sheet, $"{(isLeft, yes) switch { (true, true) => 'I', (true, false) => 'K', (false, true) => 'V', _ => 'Y' }}{row}", "X");
            }
        }

        void PutSignature(string address, string label, string? name)
        {
            Put(sheet, address, string.IsNullOrWhiteSpace(name) ? label : $"{label}: {name}");
        }
    }

    /// <summary>
    /// "1" or "0,5"
    /// </summary>
    private static string? FormatPoints(decimal? points, CultureInfo culture) => points?.ToString("0.#", culture);

    /// <summary>
    /// the pin difference with the plus on the side of the leading team, as in the app: "+ 12 −", "− 12 +" or "± 0"
    /// </summary>
    private static string FormatDifference(int difference) => difference switch
    {
        0 => "± 0",
        > 0 => string.Create(CultureInfo.InvariantCulture, $"+ {difference} −"),
        _ => string.Create(CultureInfo.InvariantCulture, $"− {-difference} +"),
    };
}
