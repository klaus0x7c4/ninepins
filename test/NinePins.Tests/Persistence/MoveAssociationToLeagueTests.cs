using System.Data.SQLite;
using Microsoft.Extensions.Logging.Abstractions;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.NHib;
using NinePins.NHib.Migrations;

namespace NinePins.Tests.Persistence;

/// <summary>
/// data stored with the schema before <see cref="MoveAssociationToLeague"/> (association at the club)
/// </summary>
public sealed class MoveAssociationToLeagueTests : IDisposable
{
    private static readonly Guid Tkv = Guid.CreateVersion7();
    private static readonly Guid Dkbc = Guid.CreateVersion7();
    private static readonly Guid Club = Guid.CreateVersion7();
    private static readonly Guid Logo = Guid.CreateVersion7();
    private static readonly Guid Season = Guid.CreateVersion7();
    private static readonly Guid League = Guid.CreateVersion7();
    private static readonly Guid Team = Guid.CreateVersion7();
    private static readonly Guid Report = Guid.CreateVersion7();

    private readonly Database _database = Database.CreateInMemory(NullLoggerFactory.Instance);
    private readonly SQLiteConnection _connection;

    public MoveAssociationToLeagueTests()
    {
        _database.Migrate(RemoveLaneSurfaceOther.Version);
        _connection = new SQLiteConnection(_database.ConnectionString);
        _connection.Open();
    }

    public void Dispose()
    {
        _connection.Dispose();
        _database.Dispose();
    }

    [Fact]
    public void Migrate_LeagueWithRegisteredTeam_AssociationOfTheTeamsClub()
    {
        // "Bayern…" comes first by name, the club belongs to "Thüringen…"
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Dkbc}', 1, 'Bayerischer Testverband', 'BTV')");
        InsertClubWithTeamInLeague();
        Execute($"INSERT INTO TeamRegistration (Id, Version, TeamId, LeagueId) VALUES ('{Guid.CreateVersion7()}', 1, '{Team}', '{League}')");

        _database.Migrate();

        using var session = _database.OpenSession();
        var league = session.Get<League>(League);
        Assert.Equal("TTV", league.Association.Abbreviation);
        Assert.False(league.AllClubPlayersEligible);
    }

    [Fact]
    public void Migrate_LeagueWithoutRegistrations_FirstAssociationByName()
    {
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Dkbc}', 1, 'Bayerischer Testverband', 'BTV')");
        InsertClubWithTeamInLeague();

        _database.Migrate();

        using var session = _database.OpenSession();
        Assert.Equal("BTV", session.Get<League>(League).Association.Abbreviation);
    }

    [Fact]
    public void Migrate_ClubTeamAndReport_KeptWithReferencesTriggerAndIndexes()
    {
        InsertClubWithTeamInLeague();
        Execute($"INSERT INTO Image (Id, Version, Content, Format) VALUES ('{Logo}', 1, X'0102', 1)");
        Execute($"UPDATE Club SET LogoId = '{Logo}'");
        Execute($"""
            INSERT INTO MatchReport (Id, Version, State, ReopenCount, GameSystem, PlayersPerTeam, CultureName, AssociationName,
                LeagueId, LeagueName, MatchType, Date)
            VALUES ('{Report}', 1, 1, 0, 1, 4, 'de-DE', 'TTV', '{League}', 'Kreisliga', 1, '2026-09-26')
            """);

        _database.Migrate();

        using (var session = _database.OpenSession())
        {
            var team = session.Get<Team>(Team);
            Assert.Equal("KSV Musterstadt", team.Club.Name);
            Assert.NotNull(team.Club.Logo);
            var report = session.Query<MatchReport>().Single();
            Assert.Equal(League, report.League.Id);
            Assert.Equal("TTV", report.AssociationName);
            // AddMatchReportAssociation: the association of the report's league
            Assert.Equal(Tkv, report.Association.Id);
        }
        Assert.Equal(1L, Scalar("SELECT COUNT(*) FROM sqlite_master WHERE type = 'trigger' AND name = 'TR_Club_LogoId_DeleteReplacedImage'"));
        Assert.Equal(
            "IX_Club_LogoId,IX_League_AssociationId,IX_League_SeasonId,IX_MatchReport_AssociationId,IX_MatchReport_Date,IX_MatchReport_LeagueId",
            Scalar("""
                SELECT group_concat(name, ',') FROM (SELECT name FROM sqlite_master
                WHERE type = 'index' AND tbl_name IN ('Club', 'League', 'MatchReport') AND sql IS NOT NULL ORDER BY name)
                """));
        Assert.Equal(0L, Scalar("SELECT COUNT(*) FROM pragma_table_info('Club') WHERE name = 'AssociationId'"));
        Assert.Equal(1L, Scalar("SELECT \"notnull\" FROM pragma_table_info('MatchReport') WHERE name = 'LeagueId'"));
    }

    [Fact]
    public void Migrate_Afterwards_ForeignKeysEnforcedAgain()
    {
        _database.Migrate();

        var exception = Assert.Throws<SQLiteException>(() => Execute(
            $"INSERT INTO League (Id, Version, Name, SeasonId, Category, GameSystem, PlayersPerTeam, AssociationId, AllClubPlayersEligible) " +
            $"VALUES ('{League}', 1, 'Kreisliga', '{Season}', 4, 1, 4, '{Tkv}', 0)"));

        Assert.Contains("FOREIGN KEY", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Migrate_LeagueWithoutAnyAssociation_Deleted()
    {
        // without an association there were no clubs, hence no registrations and reports of the league
        InsertSeasonAndLeague();

        _database.Migrate();

        Assert.Equal(0L, Scalar("SELECT COUNT(*) FROM League"));
    }

    private void InsertClubWithTeamInLeague()
    {
        Execute($"INSERT INTO Association (Id, Version, Name, Abbreviation) VALUES ('{Tkv}', 1, 'Thüringer Testverband', 'TTV')");
        Execute($"INSERT INTO Club (Id, Version, Name, AssociationId) VALUES ('{Club}', 1, 'KSV Musterstadt', '{Tkv}')");
        Execute($"INSERT INTO Team (Id, Version, Name, ClubId) VALUES ('{Team}', 1, 'KSV Musterstadt I', '{Club}')");
        InsertSeasonAndLeague();
    }

    private void InsertSeasonAndLeague()
    {
        Execute($"INSERT INTO Season (Id, Version, Name, StartDate, EndDate) VALUES ('{Season}', 1, '2026/2027', '2026-07-01', '2027-06-30')");
        Execute($"INSERT INTO League (Id, Version, Name, SeasonId, Category, GameSystem, PlayersPerTeam) VALUES ('{League}', 1, 'Kreisliga', '{Season}', 4, 1, 4)");
    }

    private void Execute(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        command.ExecuteNonQuery();
    }

    private object Scalar(string sql)
    {
        using var command = new SQLiteCommand(sql, _connection);
        return command.ExecuteScalar();
    }
}
