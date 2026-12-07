using System.Globalization;
using NHibernate;
using NHibernate.Linq;
using NHibernate.Mapping;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Tests.Model;
using Image = NinePins.Contracts.Image;

namespace NinePins.Tests.Persistence;

public sealed class MappingTests : DatabaseTestBase
{
    [Fact]
    public void Save_MasterDataGraph_LoadsAllProperties()
    {
        var association = new Association("Testkegelverband", "TKX");
        var club = new Club("KSV Musterstadt") { Logo = new Image([1, 2, 3], ImageFormat.Png) };
        var guestClub = new Club("SV Beispielhausen");
        var player = new Player("Max", "Mustermann", new DateOnly(1990, 5, 17), Gender.Male, club)
        {
            PassNumber = "P-1",
            Photo = new Image([4, 5], ImageFormat.Jpeg),
        };
        var guest = new Player("Erika", "Beispiel", new DateOnly(2009, 2, 28), Gender.Female, guestClub);
        var season = Season.CreateSportsYear(2026);
        var league = new League("Landesklasse Männer", season, association, LeagueCategory.Men, GameSystem.Throws120, 6)
        {
            AllClubPlayersEligible = true,
            MatchType = MatchKind.CupMatch,
            SuddenVictory = true,
        };
        var team = new Team("KSV Musterstadt I", club);
        var registration = team.Register(league);
        registration.GrantPlayingRight(player);
        registration.GrantPlayingRight(guest);
        Save(association, club, guestClub, player, guest, season, league, team);

        using var session = Database.OpenSession();
        var loaded = session.Get<Team>(team.Id);

        Assert.Equal("KSV Musterstadt I", loaded.Name);
        Assert.Equal("KSV Musterstadt", loaded.Club.Name);
        Assert.Equal([1, 2, 3], loaded.Club.Logo!.Content.ToArray());
        Assert.Equal(ImageFormat.Png, loaded.Club.Logo.Format);
        var loadedRegistration = Assert.Single(loaded.Registrations);
        Assert.Equal(season.Id, loadedRegistration.Season.Id);
        Assert.Equal(new DateOnly(2027, 6, 30), loadedRegistration.Season.EndDate);
        Assert.Equal(LeagueCategory.Men, loadedRegistration.League.Category);
        Assert.Equal(GameSystem.Throws120, loadedRegistration.League.GameSystem);
        Assert.Equal("TKX", loadedRegistration.League.Association.Abbreviation);
        Assert.True(loadedRegistration.League.AllClubPlayersEligible);
        Assert.Equal(MatchKind.CupMatch, loadedRegistration.League.MatchType);
        Assert.True(loadedRegistration.League.SuddenVictory);
        Assert.Equal(6, loadedRegistration.League.PlayersPerTeam);
        Assert.Equal(2, loadedRegistration.PlayingRights.Count);
        var loadedPlayer = loadedRegistration.PlayingRights.Single(r => !r.IsGuestPlayer).Player;
        Assert.Equal(("Max", "Mustermann", "P-1"), (loadedPlayer.FirstName, loadedPlayer.LastName, loadedPlayer.PassNumber));
        Assert.Equal(new DateOnly(1990, 5, 17), loadedPlayer.BirthDate);
        Assert.Equal(Gender.Male, loadedPlayer.Gender);
        Assert.Equal([4, 5], loadedPlayer.Photo!.Content.ToArray());
        Assert.Equal(guest, loadedRegistration.PlayingRights.Single(r => r.IsGuestPlayer).Player);
    }

    [Fact]
    public void Save_AgeGroupAndVenue_LoadsAllProperties()
    {
        var ageGroup = new AgeGroup("Jugend U18", Gender.Female, 15, 18);
        ageGroup.SetValidity(null, new DateOnly(2020, 6, 30));
        var venue = new Venue("Kegelsporthalle", "Musterstadt")
        {
            LaneCertificationValidUntil = new DateOnly(2028, 3, 31),
            LaneClassification = LaneClassification.B,
            LaneSurface = LaneSurface.Segment,
            PinMaterial = "Kunststoff",
        };
        Save(ageGroup, venue);

        using var session = Database.OpenSession();
        var loadedAgeGroup = session.Get<AgeGroup>(ageGroup.Id);
        var loadedVenue = session.Get<Venue>(venue.Id);

        Assert.Equal(("Jugend U18", Gender.Female, 15, 18), (loadedAgeGroup.Name, loadedAgeGroup.Gender, loadedAgeGroup.MinimumAge, loadedAgeGroup.MaximumAge));
        Assert.Null(loadedAgeGroup.ValidFrom);
        Assert.Equal(new DateOnly(2020, 6, 30), loadedAgeGroup.ValidUntil);
        Assert.Equal(("Kegelsporthalle", "Musterstadt", "Kunststoff"), (loadedVenue.Name, loadedVenue.Town, loadedVenue.PinMaterial));
        Assert.Equal(new DateOnly(2028, 3, 31), loadedVenue.LaneCertificationValidUntil);
        Assert.Equal(LaneClassification.B, loadedVenue.LaneClassification);
        Assert.Equal(LaneSurface.Segment, loadedVenue.LaneSurface);
    }

    [Fact]
    public void Save_OptionalValuesNull_LoadsNull()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");
        var association = new Association("Testkegelverband");
        Save(venue, association);

        using var session = Database.OpenSession();

        Assert.Null(session.Get<Venue>(venue.Id).LaneClassification);
        Assert.Null(session.Get<Venue>(venue.Id).LaneCertificationValidUntil);
        Assert.Null(session.Get<Association>(association.Id).Abbreviation);
    }

    [Fact]
    public void SaveOrUpdate_NewAndChangedEntity_VersionCountsSaves()
    {
        var association = TestData.Association();
        Assert.Equal(0, association.Version);

        InTransaction(s => s.SaveOrUpdate(association));
        Assert.Equal(1, association.Version);

        association.Name = "Geänderter Verband";
        InTransaction(s => s.SaveOrUpdate(association));

        Assert.Equal(2, association.Version);
        Assert.Equal(1, CountRows("Association"));
    }

    [Fact]
    public void Update_StaleEntity_ThrowsStaleObjectStateException()
    {
        var association = TestData.Association();
        Save(association);
        InTransaction(s => s.Get<Association>(association.Id).Name = "Neuer Name");

        association.Name = "Veralteter Name";

        Assert.Throws<StaleObjectStateException>(() => InTransaction(s => s.Update(association)));
    }

    [Fact]
    public void Get_PlayerWithPhoto_PhotoLoadedLazily()
    {
        var player = TestData.Player();
        player.Photo = new Image([1, 2, 3], ImageFormat.Png);
        Save(player.Club, player);

        using var session = Database.OpenSession();
        var loaded = session.Get<Player>(player.Id);

        Assert.False(NHibernateUtil.IsInitialized(loaded.Photo));
        Assert.False(NHibernateUtil.IsInitialized(loaded.Club));
    }

    [Fact]
    public void Save_PhotoReplaced_DeletesOldPhoto()
    {
        var player = TestData.Player();
        player.Photo = new Image([1, 2, 3], ImageFormat.Png);
        Save(player.Club, player);

        InTransaction(s => s.Get<Player>(player.Id).Photo = new Image([4, 5], ImageFormat.Jpeg));

        Assert.Equal(1, CountRows("Image"));
        using var session = Database.OpenSession();
        Assert.Equal([4, 5], session.Get<Player>(player.Id).Photo!.Content.ToArray());
    }

    [Fact]
    public void Save_LogoRemoved_DeletesLogo()
    {
        var club = TestData.Club();
        club.Logo = new Image([1, 2, 3], ImageFormat.Png);
        Save(club);

        InTransaction(s => s.Get<Club>(club.Id).Logo = null);

        Assert.Equal(0, CountRows("Image"));
    }

    [Fact]
    public void Save_OwnerChangedLogoKept_KeepsLogo()
    {
        var club = TestData.Club();
        club.Logo = new Image([1, 2, 3], ImageFormat.Png);
        Save(club);

        InTransaction(s => s.Get<Club>(club.Id).Name = "SV Beispielhausen");

        using var session = Database.OpenSession();
        Assert.Equal([1, 2, 3], session.Get<Club>(club.Id).Logo!.Content.ToArray());
    }

    [Fact]
    public void Delete_Player_DeletesPhoto()
    {
        var player = TestData.Player();
        player.Photo = new Image([1, 2, 3], ImageFormat.Png);
        Save(player.Club, player);

        InTransaction(s => s.Delete(s.Get<Player>(player.Id)));

        Assert.Equal(0, CountRows("Image"));
    }

    [Fact]
    public void Save_ArchivedPlayerTeamAndClub_ArchivedAtLoadedAsIsoText()
    {
        var archivedAt = new DateTime(2026, 11, 9, 20, 15, 30, DateTimeKind.Utc);
        var team = TestData.Team();
        var player = TestData.Player(team.Club);
        team.Club.Archive(archivedAt);
        team.Archive(archivedAt);
        player.Archive(archivedAt);
        Save(team.Club, player, team);

        using var session = Database.OpenSession();
        Assert.Equal(archivedAt, session.Get<Player>(player.Id).ArchivedAt);
        Assert.Equal(archivedAt, session.Get<Team>(team.Id).ArchivedAt);
        Assert.Equal(archivedAt, session.Get<Club>(team.Club.Id).ArchivedAt);
        var stored = session.CreateSQLQuery("select ArchivedAt from Player").UniqueResult<string>();
        Assert.StartsWith("2026-11-09 20:15:30", stored);
    }

    [Theory]
    [InlineData("2026-11-09T20:15:30Z")]
    // 02:30 summer time in Central Europe; the same local time exists again an hour later in winter time
    [InlineData("2026-10-25T00:30:00Z")]
    public void Get_ArchivedPlayerTeamAndClub_SameTimeAndNotDirty(string archived)
    {
        var archivedAt = DateTime.Parse(archived, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var team = TestData.Team();
        var player = TestData.Player(team.Club);
        team.Club.Archive(archivedAt);
        team.Archive(archivedAt);
        player.Archive(archivedAt);
        Save(team.Club, player, team);

        using var session = Database.OpenSession();
        var loaded = new IArchivable[]
        {
            session.Get<Player>(player.Id), session.Get<Team>(team.Id), session.Get<Club>(team.Club.Id),
        };

        Assert.All(loaded, entry => Assert.Equal(DateTimeKind.Utc, entry.ArchivedAt?.Kind));
        Assert.All(loaded, entry => Assert.Equal(archivedAt, entry.ArchivedAt));
        Assert.False(session.IsDirty());
    }

    [Fact]
    public void Save_RevokedPlayingRight_DeletesRow()
    {
        var team = TestData.Team();
        var player = TestData.Player(team.Club);
        var league = TestData.League();
        team.Register(league).GrantPlayingRight(player);
        Save(league.Association, team.Club, player, league.Season, league, team);

        InTransaction(s => s.Get<Team>(team.Id).Registrations[0].RevokePlayingRight(player));

        Assert.Equal(0, CountRows("PlayingRight"));
        Assert.Equal(1, CountRows("TeamRegistration"));
    }

    [Fact]
    public void Get_TextInvalidForSetter_LoadsWithoutValidation()
    {
        // loading uses the backing fields, so data stored by an older version with other limits can
        // still be loaded
        var association = TestData.Association();
        Save(association);
        InTransaction(s => s.CreateSQLQuery("update Association set Name = :name")
            .SetParameter("name", new string('x', Association.MaxNameLength + 1))
            .ExecuteUpdate());

        using var session = Database.OpenSession();

        Assert.Equal(Association.MaxNameLength + 1, session.Get<Association>(association.Id).Name.Length);
    }

    [Fact]
    public void Save_PassNumberOfOtherPlayer_ThrowsPassNumberInUse()
    {
        var club = TestData.Club();
        var first = TestData.Player(club);
        first.PassNumber = "123";
        Save(club, first);
        var second = TestData.Player(club);
        second.PassNumber = "123";

        var exception = Assert.Throws<DomainValidationException>(() => Save(second));

        Assert.Equal(ValidationError.PassNumberInUse, exception.Error);
    }

    [Fact]
    public void Save_SamePassNumberInOneFlush_ThrowsPassNumberInUse()
    {
        var club = TestData.Club();
        var first = TestData.Player(club);
        var second = TestData.Player(club);
        first.PassNumber = second.PassNumber = "123";

        var exception = Assert.Throws<DomainValidationException>(() => Save(club, first, second));

        Assert.Equal(ValidationError.PassNumberInUse, exception.Error);
    }

    [Fact]
    public void Save_PlayersWithoutPassNumber_Saved()
    {
        var club = TestData.Club();

        Save(club, TestData.Player(club), TestData.Player(club));

        Assert.Equal(2, CountRows("Player"));
    }

    [Fact]
    public void Save_SecondVenue_ThrowsVenueAlreadyExists()
    {
        Save(new Venue("Kegelsporthalle", "Musterstadt"));

        var exception = Assert.Throws<DomainValidationException>(() => Save(new Venue("Andere Halle", "Beispielhausen")));

        Assert.Equal(ValidationError.VenueAlreadyExists, exception.Error);
    }

    [Fact]
    public void Save_ChangedVenue_Saved()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");
        Save(venue);

        InTransaction(s => s.Get<Venue>(venue.Id).Town = "Beispielhausen");

        using var session = Database.OpenSession();
        Assert.Equal("Beispielhausen", session.Query<Venue>().Single().Town);
    }

    // Unique constraints are checked per statement and NHibernate executes all inserts of a flush
    // before the updates and deletes. Freeing a unique value and reusing it in the same flush therefore
    // fails; a flush in between solves it (accepted, ADR-0014).

    [Fact]
    public void Save_VenueReplacedInOneFlush_ThrowsVenueAlreadyExists()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");
        Save(venue);

        var exception = Assert.Throws<DomainValidationException>(() => InTransaction(s =>
        {
            s.Delete(s.Get<Venue>(venue.Id));
            s.Save(new Venue("Andere Halle", "Beispielhausen"));
        }));

        Assert.Equal(ValidationError.VenueAlreadyExists, exception.Error);
    }

    [Fact]
    public void Save_VenueReplacedWithFlushBeforeSave_NewVenueSaved()
    {
        var venue = new Venue("Kegelsporthalle", "Musterstadt");
        Save(venue);
        var newVenue = new Venue("Andere Halle", "Beispielhausen");

        InTransaction(s =>
        {
            s.Delete(s.Get<Venue>(venue.Id));
            s.Flush();
            s.Save(newVenue);
        });

        using var session = Database.OpenSession();
        Assert.Equal(newVenue.Id, session.Query<Venue>().Single().Id);
    }

    [Theory]
    [InlineData(PassNumberRelease.Remove)]
    [InlineData(PassNumberRelease.Change)]
    [InlineData(PassNumberRelease.DeletePlayer)]
    public void Save_PassNumberReleasedAndGivenToNewPlayerInOneFlush_ThrowsPassNumberInUse(PassNumberRelease release)
    {
        var (first, second) = SavePlayerWithPassNumberAndCreateSecond();

        var exception = Assert.Throws<DomainValidationException>(() => InTransaction(s =>
        {
            ReleasePassNumber(s, first, release);
            s.Save(second);
        }));

        Assert.Equal(ValidationError.PassNumberInUse, exception.Error);
    }

    [Theory]
    [InlineData(PassNumberRelease.Remove)]
    [InlineData(PassNumberRelease.Change)]
    [InlineData(PassNumberRelease.DeletePlayer)]
    public void Save_PassNumberReleasedAndGivenToNewPlayerWithFlushBeforeSave_Saved(PassNumberRelease release)
    {
        var (first, second) = SavePlayerWithPassNumberAndCreateSecond();

        InTransaction(s =>
        {
            ReleasePassNumber(s, first, release);
            s.Flush();
            s.Save(second);
        });

        AssertPassNumber(second, "123");
    }

    [Fact]
    public void Save_PassNumberMovedToPlayerLoadedFirstInOneFlush_ThrowsPassNumberInUse()
    {
        // the updates are executed in the order the entities were loaded into the session
        var (giver, receiver) = SaveGiverAndReceiverOfPassNumber();

        var exception = Assert.Throws<DomainValidationException>(() => InTransaction(s =>
        {
            var loadedReceiver = s.Get<Player>(receiver.Id);
            s.Get<Player>(giver.Id).PassNumber = null;
            loadedReceiver.PassNumber = "123";
        }));

        Assert.Equal(ValidationError.PassNumberInUse, exception.Error);
    }

    [Fact]
    public void Save_PassNumberMovedToPlayerLoadedFirstWithFlushBetween_Saved()
    {
        var (giver, receiver) = SaveGiverAndReceiverOfPassNumber();

        InTransaction(s =>
        {
            var loadedReceiver = s.Get<Player>(receiver.Id);
            s.Get<Player>(giver.Id).PassNumber = null;
            s.Flush();
            loadedReceiver.PassNumber = "123";
        });

        AssertPassNumber(giver, null);
        AssertPassNumber(receiver, "123");
    }

    [Fact]
    public void Delete_StillReferenced_ThrowsStillInUse()
    {
        // the safety net of ADR-0015: the UI checks the references before deleting
        var league = TestData.League();
        Save(league.Association, league.Season, league);

        var exception = Assert.Throws<DomainValidationException>(() => InTransaction(s => s.Delete(s.Get<Association>(league.Association.Id))));

        Assert.Equal(ValidationError.StillInUse, exception.Error);
    }

    [Fact]
    public void Save_ReferencedEntryDeletedMeanwhile_NotStillInUse()
    {
        // e.g. a second instance of the app deleted the league while this one registers a team in it
        var team = TestData.Team();
        Save(team.Club, team);

        var exception = Assert.ThrowsAny<ADOException>(() => InTransaction(s => s
            .CreateSQLQuery("INSERT INTO TeamRegistration (Id, Version, TeamId, LeagueId) VALUES (:id, 1, :team, :league)")
            .SetParameter("id", Guid.CreateVersion7())
            .SetParameter("team", team.Id)
            .SetParameter("league", Guid.CreateVersion7())
            .ExecuteUpdate()));

        Assert.Contains("FOREIGN KEY", exception.InnerException?.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(typeof(Player), nameof(Player.FirstName), Player.MaxNameLength)]
    [InlineData(typeof(Player), nameof(Player.PassNumber), Player.MaxPassNumberLength)]
    [InlineData(typeof(Association), nameof(Association.Abbreviation), Association.MaxAbbreviationLength)]
    [InlineData(typeof(League), nameof(League.Name), League.MaxNameLength)]
    [InlineData(typeof(Venue), nameof(Venue.PinMaterial), Venue.MaxPinMaterialLength)]
    public void Mapping_StringProperty_LengthFromEntityLimit(Type entityType, string property, int expected)
    {
        var column = GetColumn(entityType, property);

        Assert.Equal(expected, column.Length);
    }

    [Theory]
    [InlineData(typeof(Player), nameof(Player.FirstName), false)]
    [InlineData(typeof(Player), nameof(Player.PassNumber), true)]
    [InlineData(typeof(Player), nameof(Player.Club), false)]
    [InlineData(typeof(Player), nameof(Player.Photo), true)]
    [InlineData(typeof(Venue), nameof(Venue.LaneSurface), true)]
    [InlineData(typeof(Season), nameof(Season.StartDate), false)]
    public void Mapping_Property_NullableFromAnnotation(Type entityType, string property, bool expected)
    {
        var column = GetColumn(entityType, property);

        Assert.Equal(expected, column.IsNullable);
    }

    [Theory]
    [InlineData(typeof(Club), nameof(Club.Name), "field.camelcase-underscore")]
    [InlineData(typeof(League), nameof(League.Association), "field.camelcase-underscore")]
    [InlineData(typeof(Season), nameof(Season.StartDate), "property")]
    [InlineData(typeof(Team), nameof(Team.Registrations), "field.camelcase-underscore")]
    public void Mapping_Property_FieldAccessIfBackingField(Type entityType, string property, string expected)
    {
        var mappedProperty = Database.GetConfiguration().GetClassMapping(entityType).GetProperty(property);

        Assert.Equal(expected, mappedProperty.PropertyAccessorName);
    }

    [Fact]
    public void Mapping_AllEntities_Mapped()
    {
        // abstract base classes such as ArchivableEntity have no table of their own
        var entityTypes = typeof(Entity).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Entity)) && !t.IsAbstract);

        Assert.All(entityTypes, t => Assert.NotNull(Database.GetConfiguration().GetClassMapping(t)));
    }

    public enum PassNumberRelease
    {
        Remove,
        Change,
        DeletePlayer,
    }

    private (Player First, Player Second) SavePlayerWithPassNumberAndCreateSecond()
    {
        var club = TestData.Club();
        var first = TestData.Player(club);
        first.PassNumber = "123";
        Save(club, first);
        var second = TestData.Player(club);
        second.PassNumber = "123";
        return (first, second);
    }

    private (Player Giver, Player Receiver) SaveGiverAndReceiverOfPassNumber()
    {
        var club = TestData.Club();
        var giver = TestData.Player(club);
        giver.PassNumber = "123";
        var receiver = TestData.Player(club);
        Save(club, giver, receiver);
        return (giver, receiver);
    }

    private static void ReleasePassNumber(ISession session, Player player, PassNumberRelease release)
    {
        var loaded = session.Get<Player>(player.Id);
        switch (release)
        {
            case PassNumberRelease.Remove:
                loaded.PassNumber = null;
                break;
            case PassNumberRelease.Change:
                loaded.PassNumber = "456";
                break;
            case PassNumberRelease.DeletePlayer:
                session.Delete(loaded);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(release));
        }
    }

    private void AssertPassNumber(Player player, string? expected)
    {
        using var session = Database.OpenSession();
        Assert.Equal(expected, session.Get<Player>(player.Id).PassNumber);
    }

    private Column GetColumn(Type entityType, string property)
    {
        var mappedProperty = Database.GetConfiguration().GetClassMapping(entityType).GetProperty(property);
        return Assert.Single(mappedProperty.ColumnIterator.OfType<Column>());
    }
}
