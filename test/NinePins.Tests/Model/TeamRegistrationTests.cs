using NinePins.Contracts;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.Model;

public class TeamRegistrationTests
{
    [Fact]
    public void Register_League_RegisteredForLeagueSeason()
    {
        var team = TestData.Team();
        var league = TestData.League();

        var registration = team.Register(league);

        Assert.Same(team, registration.Team);
        Assert.Same(league, registration.League);
        Assert.Same(league.Season, registration.Season);
        Assert.Equal([registration], team.Registrations);
        Assert.Same(registration, team.GetRegistration(league));
    }

    [Fact]
    public void Register_SameLeagueAgain_ThrowsTeamAlreadyRegisteredInLeague()
    {
        var team = TestData.Team();
        var league = TestData.League();
        team.Register(league);

        var exception = Assert.Throws<DomainValidationException>(() => team.Register(league));

        Assert.Equal(ValidationError.TeamAlreadyRegisteredInLeague, exception.Error);
        Assert.Single(team.Registrations);
    }

    [Fact]
    public void Register_SecondLeagueInSameSeason_RegisteredInBoth()
    {
        // e.g. a cup team in the cups of two associations (Q82)
        var team = TestData.Team();
        var season = TestData.Season();
        var first = TestData.League(season);
        var second = TestData.League(season);

        team.Register(first);
        team.Register(second);

        Assert.Equal([first, second], team.Registrations.Select(r => r.League));
        Assert.Same(second, team.GetRegistration(second)!.League);
    }

    [Fact]
    public void Register_NextSeason_SecondRegistration()
    {
        var team = TestData.Team();
        team.Register(TestData.League(TestData.Season(2026)));

        team.Register(TestData.League(TestData.Season(2027)));

        Assert.Equal(2, team.Registrations.Count);
    }

    [Fact]
    public void GetRegistration_NotRegistered_Null()
    {
        var team = TestData.Team();

        Assert.Null(team.GetRegistration(TestData.League()));
    }

    [Fact]
    public void RemoveRegistration_Registered_RemovedAndLeagueFreeAgain()
    {
        var team = TestData.Team();
        var league = TestData.League();
        var registration = team.Register(league);

        Assert.True(team.RemoveRegistration(registration));

        Assert.Empty(team.Registrations);
        team.Register(league);
    }

    [Fact]
    public void Registrations_CastToList_CannotBeModified()
    {
        var team = TestData.Team();
        team.Register(TestData.League());

        var registrations = Assert.IsAssignableFrom<IList<TeamRegistration>>(team.Registrations);

        Assert.Throws<NotSupportedException>(registrations.Clear);
    }

    [Fact]
    public void GrantPlayingRight_PlayerOfTeamClub_NoGuestPlayer()
    {
        var club = TestData.Club();
        var registration = TestData.Team(club).Register(TestData.League());
        var player = TestData.Player(club);

        var playingRight = registration.GrantPlayingRight(player);

        Assert.Same(player, playingRight.Player);
        Assert.Same(registration, playingRight.Registration);
        Assert.False(playingRight.IsGuestPlayer);
        Assert.True(registration.HasPlayingRight(player));
    }

    [Fact]
    public void GrantPlayingRight_PlayerOfOtherClub_GuestPlayer()
    {
        var registration = TestData.Team(TestData.Club("KSV Musterstadt")).Register(TestData.League());
        var player = TestData.Player(TestData.Club("SV Beispielhausen"));

        var playingRight = registration.GrantPlayingRight(player);

        Assert.True(playingRight.IsGuestPlayer);
    }

    [Fact]
    public void GrantPlayingRight_PlayerChangesClubAfterwards_GuestFlagUnchanged()
    {
        var club = TestData.Club();
        var registration = TestData.Team(club).Register(TestData.League());
        var player = TestData.Player(club);
        var playingRight = registration.GrantPlayingRight(player);

        player.Club = TestData.Club("SV Beispielhausen");

        Assert.False(playingRight.IsGuestPlayer);
    }

    [Fact]
    public void GrantPlayingRight_PlayerTwice_ThrowsPlayerAlreadyRegistered()
    {
        var club = TestData.Club();
        var registration = TestData.Team(club).Register(TestData.League());
        var player = TestData.Player(club);
        registration.GrantPlayingRight(player);

        var exception = Assert.Throws<DomainValidationException>(() => registration.GrantPlayingRight(player));

        Assert.Equal(ValidationError.PlayerAlreadyRegistered, exception.Error);
        Assert.Single(registration.PlayingRights);
    }

    [Fact]
    public void GrantPlayingRight_PlayerInTwoTeamsOfSeason_Allowed()
    {
        var season = TestData.Season();
        var player = TestData.Player(TestData.Club("SV Beispielhausen"));
        var ownTeam = TestData.Team(player.Club).Register(TestData.League(season));
        var guestTeam = TestData.Team(TestData.Club("KSV Musterstadt")).Register(TestData.League(season));

        ownTeam.GrantPlayingRight(player);
        guestTeam.GrantPlayingRight(player);

        Assert.True(ownTeam.HasPlayingRight(player));
        Assert.True(guestTeam.HasPlayingRight(player));
    }

    [Fact]
    public void RevokePlayingRight_RegisteredPlayer_Removed()
    {
        var club = TestData.Club();
        var registration = TestData.Team(club).Register(TestData.League());
        var player = TestData.Player(club);
        registration.GrantPlayingRight(player);

        Assert.True(registration.RevokePlayingRight(player));

        Assert.False(registration.HasPlayingRight(player));
        Assert.Empty(registration.PlayingRights);
    }

    [Fact]
    public void RevokePlayingRight_PlayerNotRegistered_False()
    {
        var registration = TestData.Team().Register(TestData.League());

        Assert.False(registration.RevokePlayingRight(TestData.Player()));
    }
}
