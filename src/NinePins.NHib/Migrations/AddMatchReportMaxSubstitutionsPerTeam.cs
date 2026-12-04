using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// a match report copies the allowed substitutions per team (MatchReport.MaxSubstitutionsPerTeam, Q108), so a later
/// change of the league does not change finished reports; stored reports get their league's setting if they have
/// the league's players per team, otherwise the default: 4 players → 1, 6 players → 2
/// </summary>
/// <remarks>
/// SQLite adds a NOT NULL column with ALTER TABLE only with a default value; it stays in the schema, NHibernate
/// always writes the column
/// </remarks>
[Migration(Version, "Add the allowed substitutions per team of the match report")]
public sealed class AddMatchReportMaxSubstitutionsPerTeam : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202612042111;

    public override void Up()
    {
        Alter.Table("MatchReport").AddColumn("MaxSubstitutionsPerTeam").AsInt32().NotNullable().WithDefaultValue(2);
        Execute.Sql("""
            UPDATE MatchReport SET MaxSubstitutionsPerTeam = COALESCE(
                (SELECT l.MaxSubstitutionsPerTeam FROM League l
                 WHERE l.Id = MatchReport.LeagueId AND l.PlayersPerTeam = MatchReport.PlayersPerTeam),
                CASE WHEN PlayersPerTeam > 4 THEN 2 ELSE 1 END)
            """);
    }

    public override void Down()
    {
        Delete.Column("MaxSubstitutionsPerTeam").FromTable("MatchReport");
    }
}
