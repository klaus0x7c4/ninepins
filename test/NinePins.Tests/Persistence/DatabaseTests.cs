using Microsoft.Extensions.Logging.Abstractions;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.NHib;
using NinePins.NHib.Migrations;

namespace NinePins.Tests.Persistence;

public sealed class DatabaseTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "NinePins.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void OpenSession_InMemory_ExecutesQuery()
    {
        using var database = Database.CreateInMemory(NullLoggerFactory.Instance);
        using var session = database.OpenSession();

        var result = session.CreateSQLQuery("select 1").UniqueResult<long>();

        Assert.Equal(1, result);
    }

    [Fact]
    public void OpenSession_InMemory_SessionsShareTheDatabase()
    {
        using var database = Database.CreateInMemory(NullLoggerFactory.Instance);
        using (var session = database.OpenSession())
        {
            session.CreateSQLQuery("create table Probe (Id integer primary key)").ExecuteUpdate();
        }

        using var secondSession = database.OpenSession();
        var count = secondSession.CreateSQLQuery("select count(*) from Probe").UniqueResult<long>();

        Assert.Equal(0, count);
    }

    [Fact]
    public void OpenSession_AnyDatabase_ForeignKeysAreEnforced()
    {
        using var database = Database.CreateInMemory(NullLoggerFactory.Instance);
        using var session = database.OpenSession();

        var foreignKeys = session.CreateSQLQuery("pragma foreign_keys").UniqueResult<long>();

        Assert.Equal(1, foreignKeys);
    }

    [Fact]
    public void OpenSession_FileDatabase_CreatesFile()
    {
        Directory.CreateDirectory(_directory);
        var file = Path.Combine(_directory, "test.db");

        using (var database = new Database(file, NullLoggerFactory.Instance))
        using (var session = database.OpenSession())
        {
            session.CreateSQLQuery("create table Probe (Id integer primary key)").ExecuteUpdate();
        }

        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Migrate_FileInMissingDirectory_CreatesDirectoryAndSchema()
    {
        var file = Path.Combine(_directory, "sub", "test.db");

        using (var database = new Database(file, NullLoggerFactory.Instance))
        {
            database.Migrate();
            using var session = database.OpenSession();

            Assert.Equal(0, session.Query<Club>().Count());
        }

        Assert.True(File.Exists(file));
    }

    [Fact]
    public void Migrate_OlderSchema_BacksUpDatabaseBeforeUpgrade()
    {
        var file = Path.Combine(_directory, "test.db");
        using var database = new Database(file, NullLoggerFactory.Instance);
        database.Migrate(targetVersion: CreateMasterData.Version);
        using (var session = database.OpenSession())
        {
            session.CreateSQLQuery("insert into Association (Id, Version, Name) values ('a', 1, 'Testkegelverband')").ExecuteUpdate();
        }

        database.Migrate();

        var backupFile = database.GetBackupFile(CreateMasterData.Version);
        Assert.Equal(Path.Combine(_directory, "backups", "test-schema202610121700.db"), backupFile);
        using var backup = new Database(backupFile, NullLoggerFactory.Instance);
        using var backupSession = backup.OpenSession();
        // data of the old version, but not the age groups seeded by the next migration
        Assert.Equal(1, backupSession.CreateSQLQuery("select count(*) from Association").UniqueResult<long>());
        Assert.Equal(0, backupSession.CreateSQLQuery("select count(*) from AgeGroup").UniqueResult<long>());
        Assert.Equal(CreateMasterData.Version, backupSession.CreateSQLQuery("select max(Version) from VersionInfo").UniqueResult<long>());
    }

    [Fact]
    public void Migrate_BackupOfSameVersionExists_ReplacesIt()
    {
        var file = Path.Combine(_directory, "test.db");
        using var database = new Database(file, NullLoggerFactory.Instance);
        database.Migrate(targetVersion: CreateMasterData.Version);
        var backupFile = database.GetBackupFile(CreateMasterData.Version);
        Directory.CreateDirectory(Path.GetDirectoryName(backupFile)!);
        File.WriteAllText(backupFile, "backup of a failed upgrade");

        database.Migrate();

        Assert.Equal(CreateMasterData.Version, ReadSchemaVersion(backupFile));
        Assert.False(File.Exists(backupFile + ".tmp"));
    }

    [Fact]
    public void Migrate_BackupCannotBeReplaced_KeepsNewBackupUnderNumberedName()
    {
        var file = Path.Combine(_directory, "test.db");
        using var database = new Database(file, NullLoggerFactory.Instance);
        database.Migrate(targetVersion: CreateMasterData.Version);
        // a directory cannot be replaced by a file on any platform, like a backup opened in another tool
        var backupFile = database.GetBackupFile(CreateMasterData.Version);
        Directory.CreateDirectory(backupFile);

        database.Migrate();

        Assert.True(Directory.Exists(backupFile));
        Assert.Equal(CreateMasterData.Version, ReadSchemaVersion(Path.Combine(_directory, "backups", "test-schema202610121700-2.db")));
        Assert.Equal(16, ReadCount(file, "AgeGroup"));
    }

    [Fact]
    public void Migrate_TwoInstancesAtTheSameTime_BothSucceed()
    {
        var file = Path.Combine(_directory, "test.db");
        using var first = new Database(file, NullLoggerFactory.Instance);
        using var second = new Database(file, NullLoggerFactory.Instance);

        Parallel.Invoke(first.Migrate, second.Migrate);

        Assert.Equal(16, ReadCount(file, "AgeGroup"));
    }

    [Fact]
    public void Migrate_NewOrCurrentDatabase_NoBackup()
    {
        var file = Path.Combine(_directory, "test.db");
        using var database = new Database(file, NullLoggerFactory.Instance);

        database.Migrate();
        database.Migrate();

        Assert.False(Directory.Exists(Path.Combine(_directory, "backups")));
    }

    [Fact]
    public void CreateInMemory_TwoInstances_SeparateDatabases()
    {
        using var first = Database.CreateInMemory(NullLoggerFactory.Instance);
        using var second = Database.CreateInMemory(NullLoggerFactory.Instance);
        using (var session = first.OpenSession())
        {
            session.CreateSQLQuery("create table Probe (Id integer primary key)").ExecuteUpdate();
        }

        using var secondSession = second.OpenSession();
        var tables = secondSession.CreateSQLQuery("select count(*) from sqlite_master where name = 'Probe'").UniqueResult<long>();

        Assert.Equal(0, tables);
    }

    [Fact]
    public void LatestSchemaVersion_MigratedDatabase_VersionOfTheNewestAppliedMigration()
    {
        using var database = Database.CreateInMemory(NullLoggerFactory.Instance);
        database.Migrate();
        using var session = database.OpenSession();

        var applied = session.CreateSQLQuery("select max(Version) from VersionInfo").UniqueResult<long>();

        Assert.Equal(applied, Database.LatestSchemaVersion);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyDataSource_Throws(string dataSource)
    {
        Assert.Throws<ArgumentException>(() => new Database(dataSource, NullLoggerFactory.Instance));
    }

    private static long ReadSchemaVersion(string file)
    {
        using var database = new Database(file, NullLoggerFactory.Instance);
        using var session = database.OpenSession();
        return session.CreateSQLQuery("select max(Version) from VersionInfo").UniqueResult<long>();
    }

    private static long ReadCount(string file, string table)
    {
        using var database = new Database(file, NullLoggerFactory.Instance);
        using var session = database.OpenSession();
        return session.CreateSQLQuery($"select count(*) from {table}").UniqueResult<long>();
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            // System.Data.SQLite releases the file handle with the garbage collection of the connection
            GC.Collect();
            GC.WaitForPendingFinalizers();
            Directory.Delete(_directory, true);
        }
    }
}
