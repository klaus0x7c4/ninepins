using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// tables of the master data (M1)
/// </summary>
/// <remarks>
/// a migration is never changed once released; the values (lengths, enum values) are fixed here instead
/// of referring to the entities, whose constants may change later together with a new migration.
/// SQLite does not enforce string lengths, they document the limits of the entities.
/// </remarks>
[Migration(Version, "Create master data tables")]
public sealed class CreateMasterData : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202610121700;

    public override void Up()
    {
        Create.Table("Association").WithEntityColumns()
            .WithColumn("Name").AsString(80).NotNullable()
            .WithColumn("Abbreviation").AsString(10).Nullable();

        Create.Table("Image").WithEntityColumns()
            .WithColumn("Content").AsBinary(int.MaxValue).NotNullable()
            .WithColumn("Format").AsInt32().NotNullable();

        Create.Table("Club").WithEntityColumns()
            .WithColumn("Name").AsString(80).NotNullable()
            .WithColumn("AssociationId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_Club_Association", "Association", "Id")
            .WithColumn("LogoId").AsUniqueIdentifier().Nullable().ForeignKey("FK_Club_Logo", "Image", "Id");
        CreateForeignKeyIndex("Club", "AssociationId");
        CreateForeignKeyIndex("Club", "LogoId");

        Create.Table("Player").WithEntityColumns()
            .WithColumn("FirstName").AsString(80).NotNullable()
            .WithColumn("LastName").AsString(80).NotNullable()
            .WithColumn("BirthDate").AsDateOnly().NotNullable()
            .WithColumn("Gender").AsInt32().NotNullable()
            // optional, but unique if given (Q50); SQLite allows several NULLs in a unique column
            .WithColumn("PassNumber").AsString(20).Nullable().Unique("UX_Player_PassNumber")
            .WithColumn("ClubId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_Player_Club", "Club", "Id")
            .WithColumn("PhotoId").AsUniqueIdentifier().Nullable().ForeignKey("FK_Player_Photo", "Image", "Id");
        CreateForeignKeyIndex("Player", "ClubId");
        CreateForeignKeyIndex("Player", "PhotoId");

        Create.Table("Season").WithEntityColumns()
            .WithColumn("Name").AsString(80).NotNullable()
            .WithColumn("StartDate").AsDateOnly().NotNullable()
            .WithColumn("EndDate").AsDateOnly().NotNullable();

        Create.Table("League").WithEntityColumns()
            .WithColumn("Name").AsString(120).NotNullable()
            .WithColumn("SeasonId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_League_Season", "Season", "Id")
            .WithColumn("Category").AsInt32().NotNullable()
            .WithColumn("GameSystem").AsInt32().NotNullable()
            .WithColumn("PlayersPerTeam").AsInt32().NotNullable();
        CreateForeignKeyIndex("League", "SeasonId");

        Create.Table("AgeGroup").WithEntityColumns()
            .WithColumn("Name").AsString(80).NotNullable()
            .WithColumn("Gender").AsInt32().NotNullable()
            .WithColumn("MinimumAge").AsInt32().Nullable()
            .WithColumn("MaximumAge").AsInt32().Nullable()
            .WithColumn("ValidFrom").AsDateOnly().Nullable()
            .WithColumn("ValidUntil").AsDateOnly().Nullable();

        Create.Table("Team").WithEntityColumns()
            .WithColumn("Name").AsString(80).NotNullable()
            .WithColumn("ClubId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_Team_Club", "Club", "Id");
        CreateForeignKeyIndex("Team", "ClubId");

        Create.Table("TeamRegistration").WithEntityColumns()
            .WithColumn("TeamId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_TeamRegistration_Team", "Team", "Id")
            .WithColumn("LeagueId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_TeamRegistration_League", "League", "Id");
        CreateForeignKeyIndex("TeamRegistration", "TeamId");
        CreateForeignKeyIndex("TeamRegistration", "LeagueId");

        Create.Table("PlayingRight").WithEntityColumns()
            .WithColumn("RegistrationId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_PlayingRight_Registration", "TeamRegistration", "Id")
            .WithColumn("PlayerId").AsUniqueIdentifier().NotNullable().ForeignKey("FK_PlayingRight_Player", "Player", "Id")
            .WithColumn("IsGuestPlayer").AsBoolean().NotNullable();
        CreateForeignKeyIndex("PlayingRight", "RegistrationId");
        CreateForeignKeyIndex("PlayingRight", "PlayerId");

        Create.Table("Venue").WithEntityColumns()
            .WithColumn("Name").AsString(80).NotNullable()
            .WithColumn("Town").AsString(80).NotNullable()
            .WithColumn("LaneCertificationValidUntil").AsDateOnly().Nullable()
            .WithColumn("LaneClassification").AsInt32().Nullable()
            .WithColumn("LaneSurface").AsInt32().Nullable()
            .WithColumn("PinMaterial").AsString(80).Nullable()
            // not mapped: every row gets the same value, so the unique constraint allows exactly one
            // venue per installation (Q13)
            .WithColumn("SingleRow").AsInt32().NotNullable().WithDefaultValue(1).Unique("UX_Venue_SingleRow");
    }

    public override void Down()
    {
        Delete.Table("Venue");
        Delete.Table("PlayingRight");
        Delete.Table("TeamRegistration");
        Delete.Table("Team");
        Delete.Table("AgeGroup");
        Delete.Table("League");
        Delete.Table("Season");
        Delete.Table("Player");
        Delete.Table("Club");
        Delete.Table("Image");
        Delete.Table("Association");
    }

    /// <summary>
    /// SQLite does not index foreign keys automatically; the index speeds up joins and the foreign key
    /// check when the referenced row is deleted
    /// </summary>
    private void CreateForeignKeyIndex(string table, string column)
    {
        Create.Index($"IX_{table}_{column}").OnTable(table).OnColumn(column).Ascending();
    }
}
