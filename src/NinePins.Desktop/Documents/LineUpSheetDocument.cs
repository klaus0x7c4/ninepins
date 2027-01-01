using System.Globalization;
using Microsoft.Extensions.Logging;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.Desktop.ViewModels;
using OfficeIMO.Excel;

namespace NinePins.Desktop.Documents;

/// <summary>
/// the line-up sheet (<em>Mannschaftsaufstellung</em>) as PDF, signed on paper before the match: the players entered so
/// far; reserves, coaches and signatures are filled in by hand (Q120-Q124, Q132)
/// </summary>
public sealed class LineUpSheetDocument : MatchDocument
{
    // the rows of the template: one per position from 10 on, the reserves follow
    private const int TemplatePositions = 6;
    private const int FirstPositionRow = 10;

    public LineUpSheetDocument(ILogger<LineUpSheetDocument> log, ILogger<LocalizerBase> localizerLog, AppVersion version)
        : base(log, localizerLog, version)
    {
    }

    private protected override string DocumentName => "Mannschaftsaufstellung";

    private protected override string FileNameSuffix => " Mannschaftsaufstellung";

    internal override ExcelDocument Fill(MatchReport report)
    {
        var document = LoadTemplate("LineUpSheet");
        var sheet = document.Sheets[0];

        Put(sheet, "A1", report.Association.Name);
        Put(sheet, "A2", $"{DocumentName} {report.Rules.ThrowsPerPlayer} Wurf");
        Put(sheet, "B4", report.LeagueName);
        Put(sheet, "B5", report.HostTeam.TeamName);
        Put(sheet, "B6", report.GuestTeam.TeamName);
        Put(sheet, "B7", report.StartTime is { } start ? start.ToString("HH:mm", CultureInfo.InvariantCulture) + " Uhr" : null);
        Put(sheet, "F7", report.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));

        PutPlayers(report.HostTeam, 'B');
        PutPlayers(report.GuestTeam, 'F');
        for (var position = report.PlayersPerTeam; position < TemplatePositions; position++)
        {
            sheet.RowHidden(FirstPositionRow + position, true);
        }
        return document;

        void PutPlayers(MatchTeam team, char column)
        {
            foreach (var position in team.Positions)
            {
                // without the substitute: the sheet shows the line-up before the match
                if (position.StartingPlayer is { } player)
                {
                    var tag = PlayerInfoText.StandInTag(player.StandIn);
                    Put(sheet, $"{column}{FirstPositionRow + position.Number - 1}", $"{player.FullNameLastFirst} {tag}".TrimEnd());
                }
            }
        }
    }
}
