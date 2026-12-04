using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;

namespace NinePins.Tests.MatchReports;

public class MatchReportWarningsTests
{
    private static readonly DateOnly Today = new(2026, 11, 4);

    private readonly MatchReportTestData _data = new();

    [Fact]
    public void Find_SampleReport_NoWarnings()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Theory]
    [InlineData(50, 69, 0, WarningCode.TotalPinsLow, 70)]
    [InlineData(120, 181, 0, WarningCode.TotalPinsHigh, 180)]
    [InlineData(121, 170, 0, WarningCode.FullPinsHigh, 120)]
    [InlineData(90, 166, 0, WarningCode.ClearingPinsHigh, 75)]
    [InlineData(80, 110, 11, WarningCode.MissesHigh, 10)]
    public void Find_UnusualLaneResult_WarningWithPositionAndLane(int full, int total, int misses, WarningCode expected, int limit)
    {
        var report = _data.CreateReportWithLineUp();
        report.GuestTeam.GetPosition(3).SetLaneResult(2, new LaneResult(full, total, misses));

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(new MatchReportWarning(expected, MatchSide.Guest, 3, null, 2, [limit]), warning);
        Assert.Equal([limit], warning.Arguments);
    }

    [Theory]
    [InlineData(50, 70, 0)]
    [InlineData(120, 170, 0)]
    [InlineData(110, 180, 0)]
    [InlineData(105, 180, 0)]
    [InlineData(70, 110, 10)]
    public void Find_LaneResultAtLimits_NoWarning(int full, int total, int misses)
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(full, total, misses));

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_LaneWithZeroPins_NoWarning()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, LaneResult.Zero);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_Throws100Limits_UsedForThatGameSystem()
    {
        var data = new MatchReportTestData(GameSystem.Throws100, 4);
        var report = data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(150, 250, 15));
        report.HostTeam.GetPosition(2).SetLaneResult(1, new LaneResult(150, 250, 16));

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal((WarningCode.MissesHigh, 2), (warning.Code, warning.Position!.Value));
    }

    [Fact]
    public void Find_ChangedLimits_Used()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 9));
        var limits = report.Rules.DefaultWarningLimits with { MaxMissesPerLane = 8 };

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today, limits));

        Assert.Equal(WarningCode.MissesHigh, warning.Code);
    }

    [Fact]
    public void Find_MatchDateInFuture_Warning()
    {
        var report = _data.CreateReport();

        var warning = Assert.Single(MatchReportWarnings.Find(report, report.Date.AddDays(-1)));

        Assert.Equal((WarningCode.MatchDateInFuture, null, null, null), (warning.Code, warning.Side, warning.Position, warning.Lane));
    }

    [Fact]
    public void Find_MatchDateToday_NoWarning()
    {
        var report = _data.CreateReport();

        Assert.Empty(MatchReportWarnings.Find(report, report.Date));
    }

    [Fact]
    public void Find_MatchDateOutsideSeason_Warning()
    {
        var report = _data.CreateReport();
        report.Date = new DateOnly(2026, 6, 30);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(WarningCode.MatchDateOutsideSeason, warning.Code);
        Assert.Equal([new DateOnly(2026, 7, 1), new DateOnly(2027, 6, 30)], warning.Arguments);
    }

    [Fact]
    public void Find_LeagueWithAllClubPlayersEligible_NoPlayingRightWarnings()
    {
        // e.g. a cup or friendly match (Q82); the teams are not registered in this league either
        var report = _data.CreateReport();
        report.League = DefaultLeague.CreateFriendlyMatch(_data.Season, _data.Association);
        report.HostTeam.GetPosition(1).SetPlayer(new Player("Neu", "Spieler", new DateOnly(1990, 1, 1), Gender.Male, _data.HostClub), _data.AgeGroups);
        report.GuestTeam.GetPosition(1).SetPlayer(_data.GuestPlayers[0], _data.AgeGroups);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_LeagueWithAllClubPlayersEligiblePlayerOfOtherClub_Warning()
    {
        // only the players of the team's club are eligible without a playing right (Q82)
        var report = _data.CreateReport();
        report.League = DefaultLeague.CreateFriendlyMatch(_data.Season, _data.Association);
        report.HostTeam.GetPosition(1).SetPlayer(_data.GuestPlayers[4], _data.AgeGroups);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal((WarningCode.PlayingRightMissing, MatchSide.Host, 1), (warning.Code, warning.Side, warning.Position));
    }

    [Fact]
    public void Find_LeagueWithAllClubPlayersEligibleGuestWithPlayingRight_NoWarning()
    {
        var friendly = DefaultLeague.CreateFriendlyMatch(_data.Season, _data.Association);
        _data.HostTeam.Register(friendly).GrantPlayingRight(_data.GuestPlayers[4]);
        var report = _data.CreateReport();
        report.League = friendly;
        report.HostTeam.GetPosition(1).SetPlayer(_data.GuestPlayers[4], _data.AgeGroups);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_PlayingRightInOtherLeagueOfSeason_Warning()
    {
        // playing rights belong to the registration in a league, not to the season (Q82)
        var report = _data.CreateReport();
        report.League = new League("Kreispokal", _data.Season, _data.Association, LeagueCategory.Men, GameSystem.Throws120, 4);
        report.GuestTeam.GetPosition(1).SetPlayer(_data.GuestPlayers[0], _data.AgeGroups);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(WarningCode.PlayingRightMissing, warning.Code);
    }

    [Fact]
    public void Find_LaneCertificationExpired_Warning()
    {
        var report = _data.CreateReport();
        report.LaneCertificationValidUntil = report.Date.AddDays(-1);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(WarningCode.LaneCertificationExpired, warning.Code);
    }

    [Fact]
    public void Find_LaneCertificationExpiresOnMatchDate_NoWarning()
    {
        var report = _data.CreateReport();
        report.LaneCertificationValidUntil = report.Date;

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_TooManySubstitutions_WarningForTheTeam()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);
        report.HostTeam.GetPosition(2).SetSubstitute(new Player("Ersatz", "Heim", new DateOnly(1990, 1, 1), Gender.Male, _data.HostClub),
            _data.AgeGroups, StandInMarker.FromOtherTeam);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal((WarningCode.TooManySubstitutions, MatchSide.Host), (warning.Code, warning.Side!.Value));
        Assert.Equal([1], warning.Arguments);
    }

    [Fact]
    public void Find_SubstitutionsWithinLeagueSetting_NoWarning()
    {
        _data.League.MaxSubstitutionsPerTeam = 2;
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);
        report.HostTeam.GetPosition(2).SetSubstitute(new Player("Ersatz", "Heim", new DateOnly(1990, 1, 1), Gender.Male, _data.HostClub),
            _data.AgeGroups, StandInMarker.FromOtherTeam);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_OneSubstitution_NoWarning()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_PlayerWithoutPlayingRight_Warning()
    {
        var report = _data.CreateReport();
        report.GuestTeam.GetPosition(2).SetPlayer(new Player("Neu", "Gast", new DateOnly(1990, 1, 1), Gender.Male, _data.GuestClub), _data.AgeGroups);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(new MatchReportWarning(WarningCode.PlayingRightMissing, MatchSide.Guest, 2, LineUpRole.Player, null, ["Neu Gast"]), warning);
    }

    [Fact]
    public void Find_PlayerAndSubstituteWithoutPlayingRight_DistinguishableWarnings()
    {
        var report = _data.CreateReport();
        var position = report.GuestTeam.GetPosition(2);
        position.SetPlayer(new Player("Neu", "Gast", new DateOnly(1990, 1, 1), Gender.Male, _data.GuestClub), _data.AgeGroups);
        position.SetSubstitute(new Player("Ersatz", "Gast", new DateOnly(1990, 1, 1), Gender.Male, _data.GuestClub), _data.AgeGroups);

        var warnings = MatchReportWarnings.Find(report, Today);

        Assert.Equal([(LineUpRole.Player, "Neu Gast"), (LineUpRole.Substitute, "Ersatz Gast")],
            warnings.Select(w => (w.Role!.Value, (string)w.Arguments[0])));
    }

    [Fact]
    public void Equals_SameValuesAndArguments_Equal()
    {
        var warning = new MatchReportWarning(WarningCode.TotalPinsLow, MatchSide.Host, 1, null, 2, [70]);
        var same = new MatchReportWarning(WarningCode.TotalPinsLow, MatchSide.Host, 1, null, 2, [70]);

        Assert.Equal(warning, same);
        Assert.Equal(warning.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(warning, same with { Arguments = [71] });
    }

    [Fact]
    public void Find_StandInWithoutPlayingRight_NoWarning()
    {
        var report = _data.CreateReport();
        var otherTeamPlayer = new Player("Ersatz", "Gast", new DateOnly(1990, 1, 1), Gender.Male, _data.GuestClub);
        report.GuestTeam.GetPosition(2).SetPlayer(otherTeamPlayer, _data.AgeGroups, StandInMarker.FromHigherTeam);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_UnmarkedStandInWithoutPlayingRight_NoWarning()
    {
        // the association does not mark stand-ins (Q112)
        var report = _data.CreateReport();
        var otherTeamPlayer = new Player("Ersatz", "Gast", new DateOnly(1990, 1, 1), Gender.Male, _data.GuestClub);
        report.GuestTeam.GetPosition(2).SetPlayer(otherTeamPlayer, _data.AgeGroups, StandInMarker.Unmarked);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }

    [Fact]
    public void Find_TeamNotRegisteredInSeason_WarningPerPlayer()
    {
        var report = _data.CreateReport();
        report.GuestTeam.Team = new Team("SV Beispielhausen III", _data.GuestClub);
        report.GuestTeam.GetPosition(1).SetPlayer(_data.GuestPlayers[0], _data.AgeGroups);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(WarningCode.PlayingRightMissing, warning.Code);
    }

    [Theory]
    [InlineData(4, 13, 0, 14, 36, null)]
    [InlineData(4, 13, 0, 14, 35, WarningCode.MatchDurationTooShort)]
    [InlineData(4, 13, 0, 16, 12, null)]
    [InlineData(4, 13, 0, 16, 13, WarningCode.MatchDurationTooLong)]
    [InlineData(2, 12, 0, 16, 0, null)]
    [InlineData(2, 12, 0, 15, 0, WarningCode.MatchDurationTooShort)]
    public void Find_MatchDuration_WarningOutsideEstimate(int lanes, int startHour, int startMinute, int endHour, int endMinute,
        WarningCode? expected)
    {
        // 120 throws, 4 players per team: 4 lanes → 96 min (warning above 192 min), 2 lanes → 192 min
        var report = _data.CreateReport();
        report.LaneCount = lanes;
        report.StartTime = new TimeOnly(startHour, startMinute);
        report.EndTime = new TimeOnly(endHour, endMinute);

        var warnings = MatchReportWarnings.Find(report, Today);

        Assert.Equal(expected is null ? [] : [expected.Value], warnings.Select(w => w.Code));
    }

    [Fact]
    public void Find_EndBeforeStart_EndsNextDayWarningAndDurationOverMidnight()
    {
        // 24-hour bowling: 10:00 until 09:30 on the next day
        var report = _data.CreateReport();
        report.StartTime = new TimeOnly(10, 0);
        report.EndTime = new TimeOnly(9, 30);

        var warnings = MatchReportWarnings.Find(report, Today);

        Assert.Equal([WarningCode.MatchEndsNextDay, WarningCode.MatchDurationTooLong], warnings.Select(w => w.Code));
    }

    [Fact]
    public void Find_EndShortlyAfterMidnight_OnlyEndsNextDayWarning()
    {
        // 4 lanes: 96 min pure playing time, 22:30 – 00:30 = 120 min
        var report = _data.CreateReport();
        report.StartTime = new TimeOnly(22, 30);
        report.EndTime = new TimeOnly(0, 30);

        var warning = Assert.Single(MatchReportWarnings.Find(report, Today));

        Assert.Equal(WarningCode.MatchEndsNextDay, warning.Code);
    }

    [Fact]
    public void Find_UnknownLaneCount_NoDurationWarning()
    {
        var report = _data.CreateReport();
        report.LaneCount = null;
        report.StartTime = new TimeOnly(13, 0);
        report.EndTime = new TimeOnly(13, 30);

        Assert.Empty(MatchReportWarnings.Find(report, Today));
    }
}
