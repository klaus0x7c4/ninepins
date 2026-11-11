using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// players, teams and clubs can be archived instead of deleted (ADR-0015): the time of archiving (UTC), null
/// for an active entry; stored as ISO 8601 text, the column type NHibernate expects for a DateTime
/// </summary>
[Migration(Version, "Archive players, teams and clubs")]
public sealed class AddArchivedAt : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611092100;

    private static readonly string[] Tables = ["Player", "Team", "Club"];

    public override void Up()
    {
        foreach (var table in Tables)
        {
            Alter.Table(table).AddColumn("ArchivedAt").AsCustom("TEXT").Nullable();
        }
    }

    public override void Down()
    {
        foreach (var table in Tables)
        {
            Delete.Column("ArchivedAt").FromTable(table);
        }
    }
}
