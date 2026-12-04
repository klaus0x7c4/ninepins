using System.Data.SQLite;
using Microsoft.Extensions.Logging.Abstractions;
using NinePins.NHib;
using NinePins.NHib.Migrations;

namespace NinePins.Tests.Persistence;

/// <summary>
/// match reports stored with the schema before <see cref="AddMatchReportMaxSubstitutionsPerTeam"/>
/// </summary>
public sealed class AddMatchReportMaxSubstitutionsPerTeamTests : IDisposable
{
    private static readonly Guid Association = Guid.CreateVersion7();
    private static readonly Guid Season = Guid.CreateVersion7();
    private static readonly Guid League = Guid.CreateVersion7();
    private static readonly Guid SixPlayers = Guid.CreateVersion7();
    private static readonly Guid FourPlayers = Guid.CreateVersion7();

    private readonly Database _database = Database.CreateInMemory(NullLoggerFactory.Instance);
    private readonly SQLiteConnection _connection;

    public AddMatchReportMaxSubstitutionsPerTeamTests()
    {
        _database.Migrate(AddLeagueMaxSubstitutionsPerTeam.Version);
        _connection = new SQLiteConnection(_database.ConnectionString);
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
        _database.Dispose();
    }

    [Fact]
    public void Migrate_StoredReports_LeagueSettingOnlyForTheLeaguePlayers()
    {
        // the league is played with 6 players and allows 3 substitutions; a report with 4 players gets the default
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Association}', 1, 'Thüringer Testverband', 'TTV')");
        Execute($"INSERT INTO Season (Id, Version, Name, StartDate, EndDate) VALUES ('{Season}', 1, '2026/2027', '2026-07-01', '2027-06-30')");
        Execute($"""
            INSERT INTO League (Id, Version, Name, SeasonId, Category, GameSystem, PlayersPerTeam, AssociationId, AllClubPlayersEligible, MatchType, MaxSubstitutionsPerTeam)
            VALUES ('{League}', 1, 'Kreisliga', '{Season}', 4, 1, 6, '{Association}', 0, 1, 3)
            """);
        InsertReport(SixPlayers, 6);
        InsertReport(FourPlayers, 4);

        _database.Migrate();

        Assert.Equal(3L, MaxSubstitutions(SixPlayers));
        Assert.Equal(1L, MaxSubstitutions(FourPlayers));
    }

    private void InsertReport(Guid id, int playersPerTeam)
    {
        Execute($"""
            INSERT INTO MatchReport (Id, Version, State, ReopenCount, GameSystem, PlayersPerTeam, CultureName, AssociationName,
                AssociationId, LeagueId, LeagueName, MatchType, Date)
            VALUES ('{id}', 1, 1, 0, 1, {playersPerTeam}, 'de-DE', 'TTV', '{Association}', '{League}', 'Kreisliga', 1, '2026-09-26')
            """);
    }

    private long MaxSubstitutions(Guid report)
    {
        using var command = new SQLiteCommand($"SELECT MaxSubstitutionsPerTeam FROM MatchReport WHERE Id = '{report}'", _connection);
        return (long)command.ExecuteScalar();
    }

    private void Execute(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        command.ExecuteNonQuery();
    }
}
