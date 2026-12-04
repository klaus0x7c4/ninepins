using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// an association decides whether stand-ins are marked [E] / [OE] on its reports (Association.MarkStandIns,
/// Q112); off for stored associations, as the TKV no longer requires the marker
/// </summary>
/// <remarks>
/// SQLite adds a NOT NULL column with ALTER TABLE only with a default value; it stays in the schema, NHibernate
/// always writes the column
/// </remarks>
[Migration(Version, "Add the stand-in marker setting of the association")]
public sealed class AddAssociationMarkStandIns : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202612041200;

    public override void Up()
    {
        Alter.Table("Association").AddColumn("MarkStandIns").AsBoolean().NotNullable().WithDefaultValue(false);
    }

    public override void Down()
    {
        Delete.Column("MarkStandIns").FromTable("Association");
    }
}
