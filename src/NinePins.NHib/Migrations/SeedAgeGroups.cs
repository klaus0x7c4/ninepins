using FluentMigrator;

namespace NinePins.NHib.Migrations;

/// <summary>
/// default age groups of the TKV for the season 2026/2027 (docs/requirements/domain-model.md); the
/// users can change them afterwards
/// </summary>
/// <remarks>
/// without validity period, so they also apply to earlier seasons until the users restrict them (Q48).
/// Fixed ids, so the rows can be identified in later migrations.
/// </remarks>
[Migration(Version, "Seed default TKV age groups")]
public sealed class SeedAgeGroups : Migration
{
    /// <summary>creation time yyyyMMddHHmm (ADR-0014)</summary>
    public const long Version = 202610121710;

    // values of Contracts.Gender at the time of this migration
    private const int Female = 1;
    private const int Male = 2;

    private static readonly IReadOnlyList<AgeGroupRow> AgeGroups =
    [
        new("01a130f7-770b-759a-80a4-63c87199483a", "Jugend U10", Male, null, 9),
        new("01a130f7-7720-7a92-b219-fbdaf0721429", "Jugend U14", Male, 10, 14),
        new("01a130f7-7723-7883-b876-be3797adc31e", "Jugend U19", Male, 15, 19),
        new("01a130f7-7732-7c44-8c1c-97a563ae7b7c", "U23 (Junioren)", Male, 20, 23),
        new("01a130f7-7742-769c-8d86-24b3f427ea9f", "Männer (allgemein)", Male, 24, 49),
        new("01a130f7-7751-7259-b6d0-e0b9ec11f013", "Senioren A", Male, 50, 59),
        new("01a130f7-7765-7b0e-84a6-bb9bd058d1c7", "Senioren B", Male, 60, 69),
        new("01a130f7-7774-7360-912b-c4b1ac296c95", "Senioren C", Male, 70, null),
        new("01a130f7-7783-75af-a265-f379aacad3ba", "Jugend U10", Female, null, 9),
        new("01a130f7-7786-70f2-89d6-2f8dfe849971", "Jugend U14", Female, 10, 14),
        new("01a130f7-7789-730c-aaaf-b9fcb01d020a", "Jugend U19", Female, 15, 19),
        new("01a130f7-7797-775b-b840-d647e93a7cf1", "U23 (Juniorinnen)", Female, 20, 23),
        new("01a130f7-77a7-7c58-9923-7e843fc925b3", "Frauen (allgemein)", Female, 24, 49),
        new("01a130f7-77b6-7578-bda2-72a8f2063859", "Seniorinnen A", Female, 50, 59),
        new("01a130f7-77c7-7c82-900a-0d6b1f79bdba", "Seniorinnen B", Female, 60, 69),
        new("01a130f7-77d8-74b2-aa1c-8b54d0321487", "Seniorinnen C", Female, 70, null),
    ];

    public override void Up()
    {
        foreach (var ageGroup in AgeGroups)
        {
            Insert.IntoTable("AgeGroup").Row(new Dictionary<string, object?>
            {
                ["Id"] = ageGroup.Id,
                // saved entity (ADR-0012: 0 means new)
                ["Version"] = 1,
                ["Name"] = ageGroup.Name,
                ["Gender"] = ageGroup.Gender,
                ["MinimumAge"] = ageGroup.MinimumAge,
                ["MaximumAge"] = ageGroup.MaximumAge,
                ["ValidFrom"] = null,
                ["ValidUntil"] = null,
            });
        }
    }

    public override void Down()
    {
        foreach (var ageGroup in AgeGroups)
        {
            Delete.FromTable("AgeGroup").Row(new { ageGroup.Id });
        }
    }

    private sealed record AgeGroupRow(Guid Id, string Name, int Gender, int? MinimumAge, int? MaximumAge)
    {
        public AgeGroupRow(string id, string name, int gender, int? minimumAge, int? maximumAge)
            : this(Guid.Parse(id), name, gender, minimumAge, maximumAge)
        {
        }
    }
}
