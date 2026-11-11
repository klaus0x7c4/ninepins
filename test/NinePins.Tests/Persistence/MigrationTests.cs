using System.Globalization;
using System.Reflection;
using FluentMigrator;
using NHibernate;
using NHibernate.Linq;
using NHibernate.Tool.hbm2ddl;
using NinePins.Contracts;
using NinePins.NHib;
using NinePins.NHib.Migrations;
using NinePins.Tests.Model;

namespace NinePins.Tests.Persistence;

public sealed class MigrationTests : DatabaseTestBase
{
    [Fact]
    public void Migrate_EmptyDatabase_SchemaMatchesMapping()
    {
        var validator = new SchemaValidator(Database.GetConfiguration());

        // lists missing tables, missing columns and wrong column types
        var exception = Record.Exception(validator.Validate) as SchemaValidationException;

        var errors = exception?.ValidationErrors ?? [];
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
    }

    [Fact]
    public void Migrations_Versions_AreUniqueCreationTimestamps()
    {
        var versions = typeof(CreateMasterData).Assembly.GetTypes()
            .Select(t => t.GetCustomAttribute<MigrationAttribute>()?.Version)
            .OfType<long>()
            .ToList();

        Assert.NotEmpty(versions);
        Assert.Equal(versions.Count, versions.Distinct().Count());
        Assert.All(versions, v => Assert.True(
            DateTime.TryParseExact(v.ToString(CultureInfo.InvariantCulture), "yyyyMMddHHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out _),
            $"{v} is no creation time yyyyMMddHHmm"));
    }

    [Fact]
    public void Migrate_MissingMigrationOlderThanApplied_AppliesIt()
    {
        // a migration merged from another branch can be older than the latest applied one
        Assert.True(DeleteReplacedImages.Version > SeedAgeGroups.Version);
        InTransaction(s =>
        {
            s.CreateSQLQuery("delete from AgeGroup").ExecuteUpdate();
            s.CreateSQLQuery("delete from VersionInfo where Version = :version").SetParameter("version", SeedAgeGroups.Version).ExecuteUpdate();
        });

        Database.Migrate();

        Assert.Equal(16, CountRows("AgeGroup"));
    }

    [Fact]
    public void Migrate_AppliedMigrationUnknownToApp_ThrowsUnknownSchemaVersion()
    {
        // e.g. the database was upgraded by a newer version of the app, then the older one was reinstalled
        const long NewerVersion = 209912312359;
        InTransaction(s => s.CreateSQLQuery("insert into VersionInfo (Version, AppliedOn, Description) values (:version, CURRENT_TIMESTAMP, 'newer app')")
            .SetParameter("version", NewerVersion).ExecuteUpdate());

        var exception = Assert.Throws<UnknownSchemaVersionException>(Database.Migrate);

        Assert.Equal([NewerVersion], exception.UnknownVersions);
    }

    [Fact]
    public void Migrate_VenueWithRemovedLaneSurfaceOther_NotSpecified()
    {
        // a venue stored before the migration with the former value "other" (4)
        Save(new Venue("Kegelbahn am Markt", "Eichberg") { LaneSurface = LaneSurface.Segment });
        InTransaction(s =>
        {
            s.CreateSQLQuery("update Venue set LaneSurface = 4").ExecuteUpdate();
            s.CreateSQLQuery("delete from VersionInfo where Version = :version").SetParameter("version", RemoveLaneSurfaceOther.Version).ExecuteUpdate();
        });

        Database.Migrate();

        using var session = Database.OpenSession();
        Assert.Null(session.Query<Venue>().Single().LaneSurface);
    }

    [Fact]
    public void Migrate_AlreadyMigrated_KeepsData()
    {
        Save(TestData.Association());

        Database.Migrate();

        Assert.Equal(1, CountRows("Association"));
        Assert.Equal(16, CountRows("AgeGroup"));
    }

    [Fact]
    public void Migrate_EmptyDatabase_SeedsTkvAgeGroups()
    {
        using var session = Database.OpenSession();

        var ageGroups = session.Query<AgeGroup>().ToList();

        Assert.Equal(16, ageGroups.Count);
        Assert.Equal(8, ageGroups.Count(g => g.Gender == Gender.Female));
        Assert.All(ageGroups, g => Assert.Equal(1, g.Version));
        Assert.All(ageGroups, g => Assert.Null(g.ValidFrom));
        Assert.All(ageGroups, g => Assert.Null(g.ValidUntil));
        // the seeded age groups must pass the check done before saving an age group
        Assert.All(ageGroups, g => g.CheckNoOverlap(ageGroups));
    }

    [Fact]
    public void Migrate_GuidAndDateColumns_DescriptiveTypeNamesWithTextValues()
    {
        var player = TestData.Player();
        Save(player.Club, player);

        using var session = Database.OpenSession();
        var declaredTypes = session.CreateSQLQuery("select type from pragma_table_info('Player') where name in ('Id', 'BirthDate') order by name")
            .List<string>();
        var storedTypes = session.CreateSQLQuery("select typeof(Id) || ',' || typeof(BirthDate) from Player").UniqueResult<string>();
        var storedValues = session.CreateSQLQuery("select Id || ',' || BirthDate from Player").UniqueResult<string>();

        Assert.Equal(["DATE", "UNIQUEIDENTIFIER"], declaredTypes);
        Assert.Equal("text,text", storedTypes);
        Assert.Equal($"{player.Id},1990-05-17 00:00:00", storedValues);
    }

    [Fact]
    public void Migrate_SeededAgeGroup_LoadableById()
    {
        // the GUID literals of the migration must match the GUID format of NHibernate's parameters
        using var session = Database.OpenSession();

        var ageGroup = session.Get<AgeGroup>(Guid.Parse("01a130f7-7723-7883-b876-be3797adc31e"));

        Assert.Equal(("Jugend U19", Gender.Male), (ageGroup?.Name, ageGroup?.Gender));
    }

    [Theory]
    [InlineData(2017, 7, 1, Gender.Male, "Jugend U10")]
    [InlineData(2017, 6, 30, Gender.Female, "Jugend U14")]
    [InlineData(2008, 3, 15, Gender.Male, "Jugend U19")]
    [InlineData(2007, 6, 30, Gender.Female, "U23 (Juniorinnen)")]
    [InlineData(2003, 6, 30, Gender.Male, "Männer (allgemein)")]
    [InlineData(1977, 6, 30, Gender.Female, "Seniorinnen A")]
    [InlineData(1967, 6, 30, Gender.Male, "Senioren B")]
    [InlineData(1957, 6, 30, Gender.Female, "Seniorinnen C")]
    public void Migrate_SeededAgeGroups_MatchTkvTableForSeason2026(int year, int month, int day, Gender gender, string expected)
    {
        using var session = Database.OpenSession();
        var ageGroups = session.Query<AgeGroup>().ToList();

        var ageGroup = AgeGroupCalculator.FindAgeGroup(ageGroups, gender, new DateOnly(year, month, day), TestData.Season(2026));

        Assert.Equal(expected, ageGroup?.Name);
    }

    [Fact]
    public void Migrate_EmptyDatabase_EnumsStoredAsIntegers()
    {
        Save(new AgeGroup("Test", Gender.Female, 1, 2));

        using var session = Database.OpenSession();
        var gender = session.CreateSQLQuery("select Gender from AgeGroup where Name = 'Test'").UniqueResult<long>();

        Assert.Equal((long)Gender.Female, gender);
    }
}
