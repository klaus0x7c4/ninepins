using System.Data;
using FluentMigrator;
using static NinePins.NHib.Migrations.TableRebuild;

namespace NinePins.NHib.Migrations;

/// <summary>
/// the association belongs to the league instead of the club, every match report has a league, a league can
/// make every club player eligible (Q82): League gets AssociationId and AllClubPlayersEligible, Club loses
/// AssociationId, MatchReport.LeagueId becomes NOT NULL
/// </summary>
/// <remarks>
/// SQLite cannot change these columns with ALTER TABLE, so the tables are rebuilt (<see cref="TableRebuild"/>)
/// without FluentMigrator's transaction. A stored league gets the association of the club of a registered
/// team, otherwise the first association by name; a league without any association can only exist without
/// clubs, i.e. without registrations and reports, and is deleted.
/// </remarks>
[Migration(Version, TransactionBehavior.None, "Move the association from the club to the league")]
public sealed class MoveAssociationToLeague : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611082200;

    private const string LeagueAssociation = """
        COALESCE(
            (SELECT c.AssociationId FROM TeamRegistration r
                JOIN Team t ON t.Id = r.TeamId
                JOIN Club c ON c.Id = t.ClubId
                WHERE r.LeagueId = "League"."Id"
                ORDER BY r.Id LIMIT 1),
            (SELECT a.Id FROM Association a ORDER BY a.Name LIMIT 1))
        """;

    public override void Up()
    {
        Execute.WithConnection((connection, _) => WithoutForeignKeys(connection, transaction => Rebuild(connection, transaction)));
    }

    public override void Down()
    {
        // not reversible: the association of a club is not known any more; the database is backed up before
        // the upgrade
    }

    private static void Rebuild(IDbConnection connection, IDbTransaction transaction)
    {
        var reportsWithoutLeague = Query(connection, transaction,
            "SELECT COUNT(*) FROM MatchReport WHERE LeagueId IS NULL", reader => reader.GetInt64(0)).Single();
        if (reportsWithoutLeague > 0)
        {
            // cannot happen: no version of the app creates match reports before this migration
            throw new InvalidOperationException($"{reportsWithoutLeague} match report(s) without league cannot be migrated");
        }

        TableRebuild.Execute(connection, transaction, "DELETE FROM League WHERE NOT EXISTS (SELECT 1 FROM Association)");
        TableRebuild.Rebuild(connection, transaction, "League",
            definition => ReplaceOnce(
                ReplaceOnce(definition,
                    ", CONSTRAINT \"PK_League\"",
                    ", \"AssociationId\" UNIQUEIDENTIFIER NOT NULL, \"AllClubPlayersEligible\" INTEGER NOT NULL, CONSTRAINT \"PK_League\""),
                "REFERENCES \"Season\" (\"Id\"))",
                "REFERENCES \"Season\" (\"Id\"), CONSTRAINT \"FK_League_Association\" FOREIGN KEY (\"AssociationId\") REFERENCES \"Association\" (\"Id\"))"),
            columnValues: new Dictionary<string, string>
            {
                ["AssociationId"] = LeagueAssociation,
                ["AllClubPlayersEligible"] = "0",
            });
        TableRebuild.Execute(connection, transaction, "CREATE INDEX \"IX_League_AssociationId\" ON \"League\" (\"AssociationId\" ASC)");

        TableRebuild.Rebuild(connection, transaction, "Club",
            definition => ReplaceOnce(
                ReplaceOnce(definition, ", \"AssociationId\" UNIQUEIDENTIFIER NOT NULL", ""),
                ", CONSTRAINT \"FK_Club_Association\" FOREIGN KEY (\"AssociationId\") REFERENCES \"Association\" (\"Id\")", ""),
            droppedObjects: ["IX_Club_AssociationId"]);

        TableRebuild.Rebuild(connection, transaction, "MatchReport",
            definition => ReplaceOnce(definition, "\"LeagueId\" UNIQUEIDENTIFIER,", "\"LeagueId\" UNIQUEIDENTIFIER NOT NULL,"));
    }
}
