using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// the allowed substitutions per team become a setting of the league (League.MaxSubstitutionsPerTeam, Q108);
/// stored leagues get the default of their players per team: 4 players → 1, 6 players → 2
/// </summary>
/// <remarks>
/// SQLite adds a NOT NULL column with ALTER TABLE only with a default value; it stays in the schema, NHibernate
/// always writes the column
/// </remarks>
[Migration(Version, "Add the allowed substitutions per team of the league")]
public sealed class AddLeagueMaxSubstitutionsPerTeam : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202612042041;

    public override void Up()
    {
        Alter.Table("League").AddColumn("MaxSubstitutionsPerTeam").AsInt32().NotNullable().WithDefaultValue(2);
        Execute.Sql("UPDATE League SET MaxSubstitutionsPerTeam = CASE WHEN PlayersPerTeam > 4 THEN 2 ELSE 1 END");
    }

    public override void Down()
    {
        Delete.Column("MaxSubstitutionsPerTeam").FromTable("League");
    }
}
