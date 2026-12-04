using System.Data.SQLite;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.NHib;
using NinePins.NHib.Migrations;

namespace NinePins.Tests.Persistence;

/// <summary>
/// leagues stored with the schema before <see cref="AddLeagueMaxSubstitutionsPerTeam"/>
/// </summary>
public sealed class AddLeagueMaxSubstitutionsPerTeamTests : IDisposable
{
    private static readonly Guid Association = Guid.CreateVersion7();
    private static readonly Guid Season = Guid.CreateVersion7();
    private static readonly Guid FourPlayers = Guid.CreateVersion7();
    private static readonly Guid SixPlayers = Guid.CreateVersion7();

    private readonly Database _database = Database.CreateInMemory(NullLoggerFactory.Instance);
    private readonly SQLiteConnection _connection;

    public AddLeagueMaxSubstitutionsPerTeamTests()
    {
        _database.Migrate(AddAssociationMarkStandIns.Version);
        _connection = new SQLiteConnection(_database.ConnectionString);
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
        _database.Dispose();
    }

    [Fact]
    public void Migrate_StoredLeagues_DefaultFromPlayersPerTeam()
    {
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Association}', 1, 'Thüringer Testverband', 'TTV')");
        Execute($"INSERT INTO Season (Id, Version, Name, StartDate, EndDate) VALUES ('{Season}', 1, '2026/2027', '2026-07-01', '2027-06-30')");
        InsertLeague(FourPlayers, 4);
        InsertLeague(SixPlayers, 6);

        _database.Migrate();

        using var session = _database.OpenSession();
        Assert.Equal(1, session.Get<League>(FourPlayers).MaxSubstitutionsPerTeam);
        Assert.Equal(2, session.Get<League>(SixPlayers).MaxSubstitutionsPerTeam);
    }

    private void InsertLeague(Guid id, int playersPerTeam)
    {
        Execute($"""
            INSERT INTO League (Id, Version, Name, SeasonId, Category, GameSystem, PlayersPerTeam, AssociationId, AllClubPlayersEligible, MatchType)
            VALUES ('{id}', 1, 'Liga {playersPerTeam}', '{Season}', 4, 1, {playersPerTeam}, '{Association}', 0, 1)
            """);
    }

    private void Execute(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        command.ExecuteNonQuery();
    }
}
