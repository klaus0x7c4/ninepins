using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// Sudden Victory of cup matches (M5d, Q114–Q118): the setting of the league (League.SuddenVictory) and of the
/// report (MatchReport.SuddenVictory), off for stored leagues and reports; the stored winner of the report
/// (MatchReport.SuddenVictoryWinner) and the played rounds of the Sudden Victory (SuddenVictoryRound)
/// </summary>
/// <remarks>
/// SQLite adds a NOT NULL column with ALTER TABLE only with a default value; it stays in the schema, NHibernate
/// always writes the column
/// </remarks>
[Migration(Version, "Add the Sudden Victory of cup matches")]
public sealed class AddSuddenVictory : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202612061741;

    public override void Up()
    {
        Alter.Table("League").AddColumn("SuddenVictory").AsBoolean().NotNullable().WithDefaultValue(false);
        Alter.Table("MatchReport").AddColumn("SuddenVictory").AsBoolean().NotNullable().WithDefaultValue(false);
        Alter.Table("MatchReport").AddColumn("SuddenVictoryWinner").AsInt32().Nullable();

        Create.Table("SuddenVictoryRound").WithEntityColumns()
            .WithColumn("ReportId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_SuddenVictoryRound_Report", "MatchReport", "Id")
            .WithColumn("Number").AsInt32().NotNullable()
            .WithColumn("HostPins").AsInt32().NotNullable()
            .WithColumn("GuestPins").AsInt32().NotNullable();
        Create.Index("IX_SuddenVictoryRound_ReportId").OnTable("SuddenVictoryRound").OnColumn("ReportId").Ascending();
    }

    public override void Down()
    {
        Delete.Table("SuddenVictoryRound");
        Delete.Column("SuddenVictoryWinner").FromTable("MatchReport");
        Delete.Column("SuddenVictory").FromTable("MatchReport");
        Delete.Column("SuddenVictory").FromTable("League");
    }
}
