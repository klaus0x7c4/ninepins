using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// a league has a default match type, copied into a new report (League.MatchType, Q86): stored leagues become
/// league matches, except the league "Freundschaftsspiel" of the first-time setup, which becomes a club match
/// like a newly created one
/// </summary>
/// <remarks>
/// SQLite adds a NOT NULL column with ALTER TABLE only with a default value; it stays in the schema, NHibernate
/// always writes the column
/// </remarks>
[Migration(Version, "Add the default match type of the league")]
public sealed class AddLeagueMatchType : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611161000;

    // values of this migration, independent of later changes of MatchKind and DefaultLeague
    private const int LeagueMatch = 1;
    private const int ClubMatch = 4;
    private const string FriendlyMatchName = "Freundschaftsspiel";

    public override void Up()
    {
        Alter.Table("League").AddColumn("MatchType").AsInt32().NotNullable().WithDefaultValue(LeagueMatch);
        Update.Table("League").Set(new { MatchType = ClubMatch }).Where(new { Name = FriendlyMatchName });
    }

    public override void Down()
    {
        Delete.Column("MatchType").FromTable("League");
    }
}
