using System.Data.SQLite;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.NHib;
using NinePins.NHib.Migrations;

namespace NinePins.Tests.Persistence;

/// <summary>
/// leagues stored with the schema before <see cref="AddLeagueMatchType"/> (no default match type)
/// </summary>
public sealed class AddLeagueMatchTypeTests : IDisposable
{
    private static readonly Guid Association = Guid.CreateVersion7();
    private static readonly Guid Season = Guid.CreateVersion7();
    private static readonly Guid Landesklasse = Guid.CreateVersion7();
    private static readonly Guid Friendly = Guid.CreateVersion7();

    private readonly Database _database = Database.CreateInMemory(NullLoggerFactory.Instance);
    private readonly SQLiteConnection _connection;

    public AddLeagueMatchTypeTests()
    {
        _database.Migrate(AddMatchReportAssociation.Version);
        _connection = new SQLiteConnection(_database.ConnectionString);
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
        _database.Dispose();
    }

    [Fact]
    public void Migrate_StoredLeagues_LeagueMatchAndClubMatchForFriendlyMatch()
    {
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Association}', 1, 'Thüringer Testverband', 'TTV')");
        Execute($"INSERT INTO Season (Id, Version, Name, StartDate, EndDate) VALUES ('{Season}', 1, '2026/2027', '2026-07-01', '2027-06-30')");
        InsertLeague(Landesklasse, "Landesklasse");
        InsertLeague(Friendly, "Freundschaftsspiel");

        _database.Migrate();

        using var session = _database.OpenSession();
        Assert.Equal(MatchKind.LeagueMatch, session.Get<League>(Landesklasse).MatchType);
        Assert.Equal(MatchKind.ClubMatch, session.Get<League>(Friendly).MatchType);
    }

    private void InsertLeague(Guid id, string name)
    {
        Execute($"""
            INSERT INTO League (Id, Version, Name, SeasonId, Category, GameSystem, PlayersPerTeam, AssociationId, AllClubPlayersEligible)
            VALUES ('{id}', 1, '{name}', '{Season}', 4, 1, 6, '{Association}', 0)
            """);
    }

    private void Execute(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        command.ExecuteNonQuery();
    }
}
