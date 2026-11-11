using System.Data;
using FluentMigrator;
using static NinePins.NHib.Migrations.TableRebuild;

namespace NinePins.NHib.Migrations;

/// <summary>
/// a match report references the association whose name and checklist it copied (MatchReport.Association), so
/// refreshing the master data notices when the league was moved to another association: MatchReport gets the
/// NOT NULL column AssociationId, filled with the association of the report's league
/// </summary>
/// <remarks>
/// SQLite cannot add a NOT NULL foreign key column with ALTER TABLE, so the table is rebuilt
/// (<see cref="TableRebuild"/>) without FluentMigrator's transaction
/// </remarks>
[Migration(Version, TransactionBehavior.None, "Reference the association of the copied checklist in the match report")]
public sealed class AddMatchReportAssociation : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611111000;

    public override void Up()
    {
        Execute.WithConnection((connection, _) => WithoutForeignKeys(connection, transaction => Rebuild(connection, transaction)));
    }

    public override void Down()
    {
        Execute.WithConnection((connection, _) => WithoutForeignKeys(connection, transaction =>
            TableRebuild.Rebuild(connection, transaction, "MatchReport",
                definition => ReplaceOnce(
                    ReplaceOnce(definition, " \"AssociationId\" UNIQUEIDENTIFIER NOT NULL,", ""),
                    ", CONSTRAINT \"FK_MatchReport_Association\" FOREIGN KEY (\"AssociationId\") REFERENCES \"Association\" (\"Id\")", ""),
                droppedObjects: ["IX_MatchReport_AssociationId"])));
    }

    private static void Rebuild(IDbConnection connection, IDbTransaction transaction)
    {
        TableRebuild.Rebuild(connection, transaction, "MatchReport",
            definition => ReplaceOnce(
                ReplaceOnce(definition,
                    "\"LeagueId\" UNIQUEIDENTIFIER NOT NULL,",
                    "\"LeagueId\" UNIQUEIDENTIFIER NOT NULL, \"AssociationId\" UNIQUEIDENTIFIER NOT NULL,"),
                "REFERENCES \"League\" (\"Id\"))",
                "REFERENCES \"League\" (\"Id\"), CONSTRAINT \"FK_MatchReport_Association\" FOREIGN KEY (\"AssociationId\") REFERENCES \"Association\" (\"Id\"))"),
            columnValues: new Dictionary<string, string>
            {
                ["AssociationId"] = "(SELECT l.AssociationId FROM League l WHERE l.Id = \"MatchReport\".\"LeagueId\")",
            });
        TableRebuild.Execute(connection, transaction, "CREATE INDEX \"IX_MatchReport_AssociationId\" ON \"MatchReport\" (\"AssociationId\" ASC)");
    }
}
