using Microsoft.Extensions.Logging.Abstractions;
using NinePins.NHib;

namespace NinePins.Tests.Persistence;

public sealed class DatabaseTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "NinePins.Tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void OpenSession_InMemory_ExecutesQuery()
    {
        using var database = Database.CreateInMemory(NullLogger<Database>.Instance);
        using var session = database.OpenSession();

        var result = session.CreateSQLQuery("select 1").UniqueResult<long>();

        Assert.Equal(1, result);
    }

    [Fact]
    public void OpenSession_InMemory_SessionsShareTheDatabase()
    {
        using var database = Database.CreateInMemory(NullLogger<Database>.Instance);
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
        using var database = Database.CreateInMemory(NullLogger<Database>.Instance);
        using var session = database.OpenSession();

        var foreignKeys = session.CreateSQLQuery("pragma foreign_keys").UniqueResult<long>();

        Assert.Equal(1, foreignKeys);
    }

    [Fact]
    public void OpenSession_FileDatabase_CreatesFile()
    {
        Directory.CreateDirectory(_directory);
        var file = Path.Combine(_directory, "test.db");

        using (var database = new Database(file, NullLogger<Database>.Instance))
        using (var session = database.OpenSession())
        {
            session.CreateSQLQuery("create table Probe (Id integer primary key)").ExecuteUpdate();
        }

        Assert.True(File.Exists(file));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Constructor_EmptyDataSource_Throws(string dataSource)
    {
        Assert.Throws<ArgumentException>(() => new Database(dataSource, NullLogger<Database>.Instance));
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
