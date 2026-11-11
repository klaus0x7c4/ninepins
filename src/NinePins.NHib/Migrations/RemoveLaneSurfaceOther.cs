using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// the lane surface "other" (value 4) is removed, it means the same as "not specified"; stored values
/// become null
/// </summary>
[Migration(Version, "Remove the lane surface other")]
public sealed class RemoveLaneSurfaceOther : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611081930;

    private const int Other = 4;

    public override void Up()
    {
        Execute.Sql($"UPDATE Venue SET LaneSurface = NULL WHERE LaneSurface = {Other}");
        Execute.Sql($"UPDATE MatchReport SET LaneSurface = NULL WHERE LaneSurface = {Other}");
    }

    public override void Down()
    {
        // the removed value cannot be restored
    }
}
