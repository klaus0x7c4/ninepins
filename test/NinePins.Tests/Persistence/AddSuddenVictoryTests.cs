using System.Data.SQLite;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.NHib;
using NinePins.NHib.Migrations;

namespace NinePins.Tests.Persistence;

/// <summary>
/// leagues and match reports stored with the schema before <see cref="AddSuddenVictory"/>
/// </summary>
public sealed class AddSuddenVictoryTests : IDisposable
{
    private static readonly Guid Association = Guid.CreateVersion7();
    private static readonly Guid Season = Guid.CreateVersion7();
    private static readonly Guid League = Guid.CreateVersion7();
    private static readonly Guid Report = Guid.CreateVersion7();

    private readonly Database _database = Database.CreateInMemory(NullLoggerFactory.Instance);
    private readonly SQLiteConnection _connection;

    public AddSuddenVictoryTests()
    {
        _database.Migrate(AddMatchReportMaxSubstitutionsPerTeam.Version);
        _connection = new SQLiteConnection(_database.ConnectionString);
        _connection.Open();
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Association}', 1, 'Thüringer Testverband', 'TTV')");
        Execute($"INSERT INTO Season (Id, Version, Name, StartDate, EndDate) VALUES ('{Season}', 1, '2026/2027', '2026-07-01', '2027-06-30')");
        Execute($"""
            INSERT INTO League (Id, Version, Name, SeasonId, Category, GameSystem, PlayersPerTeam, AssociationId, AllClubPlayersEligible, MatchType, MaxSubstitutionsPerTeam)
            VALUES ('{League}', 1, 'Kreispokal', '{Season}', 4, 1, 6, '{Association}', 0, 1, 3)
            """);
        Execute($"""
            INSERT INTO MatchReport (Id, Version, State, ReopenCount, GameSystem, PlayersPerTeam, CultureName, AssociationName,
                AssociationId, LeagueId, LeagueName, MatchType, Date, MaxSubstitutionsPerTeam)
            VALUES ('{Report}', 1, 1, 0, 1, 6, 'de-DE', 'TTV', '{Association}', '{League}', 'Kreispokal', 1, '2026-09-26', 3)
            """);
    }

    public void Dispose()
    {
        _connection.Dispose();
        _database.Dispose();
    }

    [Fact]
    public void Migrate_StoredLeague_SuddenVictoryOff()
    {
        _database.Migrate();

        using var session = _database.OpenSession();
        Assert.False(session.Get<League>(League).SuddenVictory);
    }

    [Fact]
    public void Migrate_StoredReport_SuddenVictoryOffWithoutWinner()
    {
        _database.Migrate();

        Assert.Equal(0L, Query("SELECT SuddenVictory FROM MatchReport"));
        Assert.Equal(DBNull.Value, Query("SELECT SuddenVictoryWinner FROM MatchReport"));
    }

    [Fact]
    public void Migrate_StoredReport_RoundCanBeStored()
    {
        _database.Migrate();

        Execute($"""
            INSERT INTO SuddenVictoryRound (Id, Version, ReportId, Number, HostPins, GuestPins)
            VALUES ('{Guid.CreateVersion7()}', 1, '{Report}', 1, 20, 22)
            """);

        Assert.Equal(1L, Query($"SELECT COUNT(*) FROM SuddenVictoryRound WHERE ReportId = '{Report}'"));
    }

    private object Query(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        return command.ExecuteScalar();
    }

    private void Execute(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        command.ExecuteNonQuery();
    }
}
