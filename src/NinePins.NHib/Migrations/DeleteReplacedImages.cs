using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// deletes a club logo or player photo when it is replaced or removed (ADR-0014)
/// </summary>
/// <remarks>
/// <see cref="Contracts.Image"/> is immutable and owned by the club or player. NHibernate deletes the
/// image with its owner (cascade), but it cannot delete an image that is no longer referenced by a
/// many-to-one reference; without these triggers every replaced image would stay in the database.
/// </remarks>
[Migration(Version, "Delete replaced club logos and player photos")]
public sealed class DeleteReplacedImages : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202611031200;

    public override void Up()
    {
        CreateTrigger("Club", "LogoId");
        CreateTrigger("Player", "PhotoId");
    }

    public override void Down()
    {
        Execute.Sql($"DROP TRIGGER {TriggerName("Player", "PhotoId")}");
        Execute.Sql($"DROP TRIGGER {TriggerName("Club", "LogoId")}");
    }

    private static string TriggerName(string table, string column) => $"TR_{table}_{column}_DeleteReplacedImage";

    /// <summary>
    /// NHibernate writes all columns on every update, so the trigger compares the old and new value
    /// </summary>
    private void CreateTrigger(string table, string column)
    {
        Execute.Sql($"""
            CREATE TRIGGER {TriggerName(table, column)}
            AFTER UPDATE OF {column} ON {table}
            WHEN OLD.{column} IS NOT NULL AND OLD.{column} IS NOT NEW.{column}
            BEGIN
                DELETE FROM Image WHERE Id = OLD.{column};
            END
            """);
    }
}
