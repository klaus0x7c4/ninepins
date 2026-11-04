using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// tables of the match reports and the checklist template of the associations, number of lanes of the
/// venue (M3)
/// </summary>
/// <remarks>
/// the values (lengths, enum values) are fixed here instead of referring to the entities (see
/// <see cref="CreateMasterData"/>)
/// </remarks>
[Migration(Version, "Create match report tables")]
public sealed class CreateMatchReports : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611041400;

    public override void Up()
    {
        Alter.Table("Venue")
            .AddColumn("LaneCount").AsInt32().Nullable();

        Create.Table("ChecklistTemplateItem").WithEntityColumns()
            .WithColumn("AssociationId").AsUniqueIdentifier().NotNullable()
                .ForeignKey("FK_ChecklistTemplateItem_Association", "Association", "Id")
            .WithColumn("Number").AsInt32().NotNullable()
            .WithColumn("Text").AsString(120).NotNullable();
        CreateForeignKeyIndex("ChecklistTemplateItem", "AssociationId");

        Create.Table("MatchReport").WithEntityColumns()
            .WithColumn("State").AsInt32().NotNullable()
            .WithColumn("ReopenCount").AsInt32().NotNullable()
            .WithColumn("GameSystem").AsInt32().NotNullable()
            .WithColumn("PlayersPerTeam").AsInt32().NotNullable()
            .WithColumn("CultureName").AsString(20).NotNullable()
            .WithColumn("AssociationName").AsString(80).Nullable()
            .WithColumn("LeagueId").AsUniqueIdentifier().Nullable().ForeignKey("FK_MatchReport_League", "League", "Id")
            .WithColumn("LeagueName").AsString(120).Nullable()
            .WithColumn("LeagueCategory").AsInt32().Nullable()
            .WithColumn("MatchNumber").AsString(20).Nullable()
            .WithColumn("MatchDay").AsInt32().Nullable()
            .WithColumn("MatchType").AsInt32().NotNullable()
            .WithColumn("Date").AsDateOnly().NotNullable()
            // NHibernate stores TimeOnly as ISO 8601 text with a dummy date in SQLite ("2000-01-01 09:05:00")
            .WithColumn("StartTime").AsCustom("TEXT").Nullable()
            .WithColumn("EndTime").AsCustom("TEXT").Nullable()
            .WithColumn("VenueName").AsString(80).Nullable()
            .WithColumn("Town").AsString(80).Nullable()
            .WithColumn("LaneCertificationValidUntil").AsDateOnly().Nullable()
            .WithColumn("LaneClassification").AsInt32().Nullable()
            .WithColumn("LaneSurface").AsInt32().Nullable()
            .WithColumn("PinMaterial").AsString(80).Nullable()
            .WithColumn("LaneCount").AsInt32().Nullable()
            .WithColumn("RefereeName").AsString(80).Nullable()
            .WithColumn("Remarks").AsString(2000).Nullable()
            // stored result (Q52), set when the report is finished; NHibernate maps decimal to REAL in SQLite,
            // which represents the match points and set points (multiples of 0.5) exactly
            .WithColumn("HostTotalPins").AsInt32().Nullable()
            .WithColumn("GuestTotalPins").AsInt32().Nullable()
            .WithColumn("HostSetPoints").AsCustom("REAL").Nullable()
            .WithColumn("GuestSetPoints").AsCustom("REAL").Nullable()
            .WithColumn("HostMatchPoints").AsCustom("REAL").Nullable()
            .WithColumn("GuestMatchPoints").AsCustom("REAL").Nullable()
            .WithColumn("HostTablePoints").AsInt32().Nullable()
            .WithColumn("GuestTablePoints").AsInt32().Nullable();
        CreateForeignKeyIndex("MatchReport", "LeagueId");
        Create.Index("IX_MatchReport_Date").OnTable("MatchReport").OnColumn("Date").Ascending();

        Create.Table("MatchChecklistItem").WithEntityColumns()
            .WithColumn("ReportId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchChecklistItem_Report", "MatchReport", "Id")
            .WithColumn("Number").AsInt32().NotNullable()
            .WithColumn("Text").AsString(120).NotNullable()
            .WithColumn("Answer").AsBoolean().Nullable();
        CreateForeignKeyIndex("MatchChecklistItem", "ReportId");

        Create.Table("MatchTeam").WithEntityColumns()
            .WithColumn("ReportId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchTeam_Report", "MatchReport", "Id")
            .WithColumn("Side").AsInt32().NotNullable()
            .WithColumn("TeamId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchTeam_Team", "Team", "Id")
            .WithColumn("TeamName").AsString(80).NotNullable()
            .WithColumn("CaptainName").AsString(80).Nullable()
            .WithColumn("RefereeOk").AsBoolean().Nullable();
        CreateForeignKeyIndex("MatchTeam", "ReportId");
        CreateForeignKeyIndex("MatchTeam", "TeamId");
        // one host and one guest team per report; not for players, lanes and checklist items, which are
        // replaced: NHibernate inserts before it deletes in a flush, so a replacement would violate the index
        Create.Index("UX_MatchTeam_ReportId_Side").OnTable("MatchTeam")
            .OnColumn("ReportId").Ascending().OnColumn("Side").Ascending().WithOptions().Unique();

        Create.Table("MatchPosition").WithEntityColumns()
            .WithColumn("MatchTeamId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchPosition_MatchTeam", "MatchTeam", "Id")
            .WithColumn("Number").AsInt32().NotNullable();
        CreateForeignKeyIndex("MatchPosition", "MatchTeamId");
        Create.Index("UX_MatchPosition_MatchTeamId_Number").OnTable("MatchPosition")
            .OnColumn("MatchTeamId").Ascending().OnColumn("Number").Ascending().WithOptions().Unique();

        Create.Table("MatchPlayer").WithEntityColumns()
            .WithColumn("PositionId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchPlayer_Position", "MatchPosition", "Id")
            .WithColumn("Role").AsInt32().NotNullable()
            .WithColumn("PlayerId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchPlayer_Player", "Player", "Id")
            .WithColumn("StandIn").AsInt32().Nullable()
            .WithColumn("FirstName").AsString(80).NotNullable()
            .WithColumn("LastName").AsString(80).NotNullable()
            .WithColumn("PassNumber").AsString(20).Nullable()
            .WithColumn("BirthDate").AsDateOnly().NotNullable()
            .WithColumn("AgeGroupName").AsString(80).Nullable();
        CreateForeignKeyIndex("MatchPlayer", "PositionId");
        CreateForeignKeyIndex("MatchPlayer", "PlayerId");

        Create.Table("MatchLane").WithEntityColumns()
            .WithColumn("PositionId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_MatchLane_Position", "MatchPosition", "Id")
            .WithColumn("Number").AsInt32().NotNullable()
            .WithColumn("FullPins").AsInt32().NotNullable()
            .WithColumn("TotalPins").AsInt32().NotNullable()
            .WithColumn("Misses").AsInt32().NotNullable();
        CreateForeignKeyIndex("MatchLane", "PositionId");
    }

    public override void Down()
    {
        Delete.Table("MatchLane");
        Delete.Table("MatchPlayer");
        Delete.Table("MatchPosition");
        Delete.Table("MatchTeam");
        Delete.Table("MatchChecklistItem");
        Delete.Table("MatchReport");
        Delete.Table("ChecklistTemplateItem");
        Delete.Column("LaneCount").FromTable("Venue");
    }

    /// <inheritdoc cref="CreateMasterData"/>
    private void CreateForeignKeyIndex(string table, string column)
    {
        Create.Index($"IX_{table}_{column}").OnTable(table).OnColumn(column).Ascending();
    }
}
