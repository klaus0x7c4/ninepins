using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Tests.GameSystems;

namespace NinePins.Tests.MatchReports;

public class MatchReportTests
{
    private readonly MatchReportTestData _data = new();

    [Fact]
    public void CreateLeagueMatch_League_DefaultsFromLeagueAndVenue()
    {
        var report = _data.CreateReport();

        Assert.Equal(MatchReportState.InProgress, report.State);
        Assert.Equal(GameSystem.Throws120, report.GameSystem);
        Assert.Equal(4, report.PlayersPerTeam);
        Assert.Equal(MatchKind.LeagueMatch, report.MatchType);
        Assert.Equal(MatchReportTestData.MatchDate, report.Date);
        Assert.Equal("de-DE", report.CultureName);
        Assert.Equal(_data.League, report.League);
        Assert.Equal("Landesklasse Männer", report.LeagueName);
        Assert.Equal(LeagueCategory.Men, report.LeagueCategory);
        Assert.Equal("TKX", report.AssociationName);
        Assert.Equal("Kegelsportzentrum", report.VenueName);
        Assert.Equal("Musterstadt", report.Town);
        Assert.Equal(new DateOnly(2027, 12, 31), report.LaneCertificationValidUntil);
        Assert.Equal(LaneClassification.B, report.LaneClassification);
        Assert.Equal(LaneSurface.Plastic, report.LaneSurface);
        Assert.Equal("Testkegel", report.PinMaterial);
        Assert.Equal(4, report.LaneCount);
    }

    [Theory]
    [InlineData(4, 3)]
    [InlineData(6, 2)]
    public void MaxSubstitutionsPerTeam_PlayersPerTeam_LeagueSettingOnlyForTheLeaguePlayers(int playersPerTeam, int expected)
    {
        // the league is played with 4 players and allows 3 substitutions; a report with 6 players gets the default
        _data.League.MaxSubstitutionsPerTeam = 3;
        var report = new MatchReport(_data.League, GameSystem.Throws120, playersPerTeam, _data.HostTeam, _data.GuestTeam,
            MatchReportTestData.MatchDate);

        Assert.Equal(expected, report.MaxSubstitutionsPerTeam);
    }

    [Fact]
    public void MaxSubstitutionsPerTeam_LeagueChangedAfterwards_ReportKeepsCopy()
    {
        var report = new MatchReport(_data.League, GameSystem.Throws120, _data.League.PlayersPerTeam, _data.HostTeam,
            _data.GuestTeam, MatchReportTestData.MatchDate);
        var copied = report.MaxSubstitutionsPerTeam;

        _data.League.MaxSubstitutionsPerTeam = copied + 1;

        Assert.Equal(copied, report.MaxSubstitutionsPerTeam);
    }

    [Fact]
    public void Constructor_Teams_HostAndGuestWithEmptyPositions()
    {
        var report = _data.CreateReport();

        Assert.Equal(MatchSide.Host, report.HostTeam.Side);
        Assert.Equal(_data.HostTeam, report.HostTeam.Team);
        Assert.Equal("KSV Musterstadt I", report.HostTeam.TeamName);
        Assert.Equal(MatchSide.Guest, report.GuestTeam.Side);
        Assert.Equal("SV Beispielhausen II", report.GuestTeam.TeamName);
        Assert.Equal([1, 2, 3, 4], report.HostTeam.Positions.Select(p => p.Number));
        Assert.All(report.Teams.SelectMany(t => t.Positions), p => Assert.True(p.IsEmpty));
    }

    [Fact]
    public void Constructor_AssociationWithChecklist_ChecklistCopied()
    {
        var report = _data.CreateReport();

        Assert.Equal(["Bahn/Kugelmaterial in Ordnung", "Protest"], report.ChecklistItems.Select(i => i.Text));
        Assert.Equal([1, 2], report.ChecklistItems.Select(i => i.Number));
        Assert.All(report.ChecklistItems, i => Assert.Null(i.Answer));
    }

    [Fact]
    public void Constructor_TemplateChangedLater_ReportKeepsCopy()
    {
        var report = _data.CreateReport();

        _data.Association.ChecklistItems[1].Text = "Protest eingelegt";
        _data.HostTeam.Name = "KSV Musterstadt 1";

        Assert.Equal("Protest", report.ChecklistItems[1].Text);
        Assert.Equal("KSV Musterstadt I", report.HostTeam.TeamName);
    }

    [Fact]
    public void Constructor_GameSystemOtherThanLeague_LeagueDataCopiedGameSystemKept()
    {
        // e.g. a friendly match with another number of players than the default of the league (Q82)
        var report = new MatchReport(_data.League, GameSystem.Throws100, 6, _data.HostTeam, _data.GuestTeam, MatchReportTestData.MatchDate, "en-GB")
        {
            MatchType = MatchKind.ClubMatch,
        };

        Assert.Same(_data.League, report.League);
        Assert.Equal("Landesklasse Männer", report.LeagueName);
        Assert.Equal("TKX", report.AssociationName);
        Assert.Equal(GameSystem.Throws100, report.GameSystem);
        Assert.Null(report.VenueName);
        Assert.Equal("en-GB", report.CultureName);
        Assert.Equal(6, report.HostTeam.Positions.Count);
    }

    [Fact]
    public void Constructor_UnsupportedPlayersPerTeam_ThrowsPlayersPerTeamNotSupported()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new MatchReport(_data.League, GameSystem.Throws200, 4, _data.HostTeam, _data.GuestTeam, MatchReportTestData.MatchDate));

        Assert.Equal(ValidationError.PlayersPerTeamNotSupported, exception.Error);
    }

    [Fact]
    public void Constructor_SameTeam_ThrowsHostAndGuestTeamSame()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new MatchReport(_data.League, GameSystem.Throws120, 4, _data.HostTeam, _data.HostTeam, MatchReportTestData.MatchDate));

        Assert.Equal(ValidationError.HostAndGuestTeamSame, exception.Error);
    }

    [Fact]
    public void Team_SetToTeamOfOtherSide_ThrowsHostAndGuestTeamSame()
    {
        var report = _data.CreateReport();

        var exception = Assert.Throws<DomainValidationException>(() => report.GuestTeam.Team = _data.HostTeam);

        Assert.Equal(ValidationError.HostAndGuestTeamSame, exception.Error);
    }

    [Fact]
    public void Team_Changed_TeamNameCopied()
    {
        var report = _data.CreateReport();
        var other = new Team("SV Beispielhausen III", _data.GuestClub);

        report.GuestTeam.Team = other;

        Assert.Equal("SV Beispielhausen III", report.GuestTeam.TeamName);
    }

    [Fact]
    public void League_SetToNull_ThrowsArgumentNull()
    {
        var report = _data.CreateReport();

        Assert.Throws<ArgumentNullException>(() => report.League = null!);
        Assert.Same(_data.League, report.League);
    }

    [Fact]
    public void LeagueName_Changed_KeptForReport()
    {
        var report = _data.CreateReport();

        report.LeagueName = "Kreispokal";

        Assert.Same(_data.League, report.League);

        Assert.Equal("Kreispokal", report.LeagueName);
    }

    [Theory]
    [InlineData(12, 45, 14, 43, 118, false)]
    [InlineData(10, 0, 9, 59, 24 * 60 - 1, true)]
    [InlineData(22, 0, 1, 30, 210, true)]
    [InlineData(10, 0, 10, 0, 24 * 60, true)]
    public void Duration_StartAndEnd_EndNotAfterStartIsNextDay(int startHour, int startMinute, int endHour, int endMinute,
        int expectedMinutes, bool endsNextDay)
    {
        var report = _data.CreateReport();

        report.StartTime = new TimeOnly(startHour, startMinute);
        report.EndTime = new TimeOnly(endHour, endMinute);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), report.Duration);
        Assert.Equal(endsNextDay, report.EndsNextDay);
    }

    [Fact]
    public void Duration_EndMissing_Null()
    {
        var report = _data.CreateReport();
        report.StartTime = new TimeOnly(13, 0);

        Assert.Null(report.Duration);
        Assert.False(report.EndsNextDay);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void MatchDay_LowerThanOne_ThrowsMatchDayInvalid(int matchDay)
    {
        var report = _data.CreateReport();

        var exception = Assert.Throws<DomainValidationException>(() => report.MatchDay = matchDay);

        Assert.Equal(ValidationError.MatchDayInvalid, exception.Error);
    }

    [Fact]
    public void LaneCount_Zero_ThrowsLaneCountInvalid()
    {
        var report = _data.CreateReport();

        var exception = Assert.Throws<DomainValidationException>(() => report.LaneCount = 0);

        Assert.Equal(ValidationError.LaneCountInvalid, exception.Error);
    }

    [Theory]
    [InlineData(nameof(MatchReport.MatchNumber), MatchReport.MaxMatchNumberLength, ValidationError.MatchNumberTooLong)]
    [InlineData(nameof(MatchReport.RefereeName), MatchReport.MaxRefereeNameLength, ValidationError.RefereeNameTooLong)]
    [InlineData(nameof(MatchReport.Remarks), MatchReport.MaxRemarksLength, ValidationError.RemarksTooLong)]
    [InlineData(nameof(MatchReport.VenueName), MatchReport.MaxVenueNameLength, ValidationError.NameTooLong)]
    [InlineData(nameof(MatchReport.Town), MatchReport.MaxTownLength, ValidationError.TownTooLong)]
    public void TextProperty_TooLong_ThrowsTooLong(string property, int maxLength, ValidationError expected)
    {
        var report = _data.CreateReport();
        var setter = typeof(MatchReport).GetProperty(property)!;

        setter.SetValue(report, new string('x', maxLength));
        var exception = Assert.Throws<System.Reflection.TargetInvocationException>(
            () => setter.SetValue(report, new string('x', maxLength + 1)));

        Assert.Equal(expected, Assert.IsType<DomainValidationException>(exception.InnerException).Error);
    }

    [Fact]
    public void CaptainName_TooLong_ThrowsCaptainNameTooLong()
    {
        var report = _data.CreateReport();

        var exception = Assert.Throws<DomainValidationException>(
            () => report.HostTeam.CaptainName = new string('x', MatchTeam.MaxCaptainNameLength + 1));

        Assert.Equal(ValidationError.CaptainNameTooLong, exception.Error);
    }

    [Fact]
    public void Remarks_Whitespace_Null()
    {
        var report = _data.CreateReport();

        report.Remarks = "  ";

        Assert.Null(report.Remarks);
    }

    [Fact]
    public void SetPlayer_Player_DataCopied()
    {
        var report = _data.CreateReport();
        var player = _data.HostPlayers[0];

        var entry = report.HostTeam.GetPosition(1).SetPlayer(player, _data.AgeGroups, StandInMarker.FromHigherTeam);
        player.LastName = "Geändert";

        Assert.Same(entry, report.HostTeam.GetPosition(1).StartingPlayer);
        Assert.Equal(LineUpRole.Player, entry.Role);
        Assert.Equal(player, entry.Player);
        Assert.Equal(("Spieler1", "Heim", "Heim-1"), (entry.FirstName, entry.LastName, entry.PassNumber));
        Assert.Equal(new DateOnly(1981, 3, 15), entry.BirthDate);
        Assert.Equal("Männer", entry.AgeGroupName);
        Assert.Equal(StandInMarker.FromHigherTeam, entry.StandIn);
        Assert.False(report.HostTeam.GetPosition(1).IsEmpty);
    }

    [Fact]
    public void SetPlayer_MatchDateBeforeLeagueSeason_AgeGroupOfTheLeagueSeason()
    {
        // born 1977-03-15: 49 at the end of the sports year 2025/26, 50 at the end of 2026/27 (league season)
        var player = new Player("Alt", "Heim", new DateOnly(1977, 3, 15), Gender.Male, _data.HostClub);
        var report = new MatchReport(_data.League, GameSystem.Throws120, 4, _data.HostTeam, _data.GuestTeam, new DateOnly(2026, 6, 30));

        var entry = report.HostTeam.GetPosition(1).SetPlayer(player, _data.AgeGroups);

        Assert.Equal("Senioren A", entry.AgeGroupName);
    }

    [Fact]
    public void RefreshMasterData_ChangedPlayerAndLeague_CopiesAgain()
    {
        var player = new Player("Alt", "Heim", new DateOnly(1977, 3, 15), Gender.Male, _data.HostClub);
        var previousSeason = new League("Landesklasse Männer", Season.CreateSportsYear(2025), _data.Association, LeagueCategory.Men, GameSystem.Throws120, 4);
        var report = new MatchReport(previousSeason, GameSystem.Throws120, 4, _data.HostTeam, _data.GuestTeam, new DateOnly(2026, 6, 30));
        var entry = report.HostTeam.GetPosition(1).SetPlayer(player, _data.AgeGroups);
        Assert.Equal("Männer", entry.AgeGroupName);
        player.LastName = "Korrigiert";
        _data.HostTeam.Name = "KSV Musterstadt 1";
        report.League = _data.League;

        report.RefreshMasterData(_data.AgeGroups);

        Assert.Equal(("Korrigiert", "Senioren A"), (entry.LastName, entry.AgeGroupName));
        Assert.Equal("KSV Musterstadt 1", report.HostTeam.TeamName);
    }

    [Fact]
    public void RefreshMasterData_AssociationOfLeagueChanged_AssociationAndChecklistCopied()
    {
        var report = _data.CreateReport();
        report.ChecklistItems[0].Answer = true;
        var association = new Association("Deutscher Testverband", "DTV");
        association.AddChecklistItem("Nur eine Frage");
        _data.League.Association = association;

        report.RefreshMasterData(_data.AgeGroups);

        Assert.Same(association, report.Association);
        Assert.Equal("DTV", report.AssociationName);
        Assert.Equal([("Nur eine Frage", (bool?)null)], report.ChecklistItems.Select(i => (i.Text, i.Answer)));
    }

    [Fact]
    public void RefreshMasterData_AssociationRenamed_NameCopiedChecklistKept()
    {
        var report = _data.CreateReport();
        report.ChecklistItems[0].Answer = true;
        _data.Association.Abbreviation = "TKV neu";

        report.RefreshMasterData(_data.AgeGroups);

        Assert.Equal("TKV neu", report.AssociationName);
        Assert.True(report.ChecklistItems[0].Answer);
    }

    [Fact]
    public void RefreshMasterData_Finished_ThrowsMatchReportFinished()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Finish();

        var exception = Assert.Throws<DomainValidationException>(() => report.RefreshMasterData(_data.AgeGroups));

        Assert.Equal(ValidationError.MatchReportFinished, exception.Error);
    }

    [Fact]
    public void IsDeletable_InProgressAndFinished_OnlyInProgress()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        Assert.True(report.IsDeletable);

        report.Finish();

        Assert.False(report.IsDeletable);
    }

    [Fact]
    public void CreateLeagueMatch_LeagueWithCupMatch_MatchTypeOfLeague()
    {
        _data.League.MatchType = MatchKind.CupMatch;

        var report = _data.CreateReport();

        Assert.Equal(MatchKind.CupMatch, report.MatchType);
    }

    [Fact]
    public void League_OtherGameSystem_LeagueDataCopiedGameSystemKept()
    {
        var report = _data.CreateReport();
        var league = new League("Pokal", _data.Season, _data.Association, LeagueCategory.Mixed, GameSystem.Throws120, 6);

        report.League = league;

        Assert.Equal(("Pokal", (LeagueCategory?)LeagueCategory.Mixed), (report.LeagueName, report.LeagueCategory));
        Assert.Equal(4, report.PlayersPerTeam);
    }

    [Fact]
    public void League_OtherAssociation_AssociationAndChecklistCopied()
    {
        var report = _data.CreateReport();
        report.ChecklistItems[0].Answer = true;
        var association = new Association("Deutscher Testverband", "DTV");
        association.AddChecklistItem("Nur eine Frage");

        report.League = new League("2. Bundesliga", _data.Season, association, LeagueCategory.Men, GameSystem.Throws120, 4);

        Assert.Equal("DTV", report.AssociationName);
        Assert.Equal([("Nur eine Frage", (bool?)null)], report.ChecklistItems.Select(i => (i.Text, i.Answer)));
    }

    [Fact]
    public void League_SameAssociation_ChecklistKept()
    {
        var report = _data.CreateReport();
        report.ChecklistItems[0].Answer = true;

        report.League = new League("Kreisliga", _data.Season, _data.Association, LeagueCategory.Men, GameSystem.Throws120, 4);

        Assert.True(report.ChecklistItems[0].Answer);
    }

    [Fact]
    public void Team_HostTeamOfOtherClub_AssociationAndChecklistKept()
    {
        // the association belongs to the league, not to the club (Q82)
        var report = _data.CreateReport();
        report.ChecklistItems[0].Answer = true;

        report.HostTeam.Team = new Team("Fremd I", new Club("Fremder Verein"));

        Assert.Equal("TKX", report.AssociationName);
        Assert.True(report.ChecklistItems[0].Answer);
    }

    [Fact]
    public void SetPlayer_OtherPlayer_Replaced()
    {
        var report = _data.CreateReport();
        var position = report.HostTeam.GetPosition(1);
        position.SetPlayer(_data.HostPlayers[0], _data.AgeGroups);

        position.SetPlayer(_data.HostPlayers[1], _data.AgeGroups);

        Assert.Equal(_data.HostPlayers[1], Assert.Single(position.Players).Player);
    }

    [Fact]
    public void SetPlayer_SamePlayerAgain_Replaced()
    {
        var report = _data.CreateReport();
        var position = report.HostTeam.GetPosition(1);
        position.SetPlayer(_data.HostPlayers[0], _data.AgeGroups);

        position.SetPlayer(_data.HostPlayers[0], _data.AgeGroups, StandInMarker.FromOtherTeam);

        Assert.Equal(StandInMarker.FromOtherTeam, Assert.Single(position.Players).StandIn);
    }

    [Fact]
    public void SetPlayer_PlayerOnOtherPosition_ThrowsPlayerAlreadyInLineUp()
    {
        var report = _data.CreateReport();
        report.HostTeam.GetPosition(1).SetPlayer(_data.HostPlayers[0], _data.AgeGroups);

        var exception = Assert.Throws<DomainValidationException>(() => report.HostTeam.GetPosition(2).SetPlayer(_data.HostPlayers[0], _data.AgeGroups));

        Assert.Equal(ValidationError.PlayerAlreadyInLineUp, exception.Error);
    }

    [Fact]
    public void SetPlayer_PlayerInOtherTeam_ThrowsPlayerAlreadyInLineUp()
    {
        var report = _data.CreateReport();
        report.HostTeam.GetPosition(1).SetPlayer(_data.HostPlayers[0], _data.AgeGroups);

        var exception = Assert.Throws<DomainValidationException>(() => report.GuestTeam.GetPosition(1).SetPlayer(_data.HostPlayers[0], _data.AgeGroups));

        Assert.Equal(ValidationError.PlayerAlreadyInLineUp, exception.Error);
    }

    [Fact]
    public void SetSubstitute_PlayerOfThePosition_ThrowsPlayerAlreadyInLineUp()
    {
        var report = _data.CreateReportWithLineUp();

        var exception = Assert.Throws<DomainValidationException>(() => report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[0], _data.AgeGroups));

        Assert.Equal(ValidationError.PlayerAlreadyInLineUp, exception.Error);
    }

    [Fact]
    public void SetSubstitute_PositionWithPlayer_SubstituteAdded()
    {
        var report = _data.CreateReportWithLineUp();
        var position = report.HostTeam.GetPosition(1);

        var substitute = position.SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);

        Assert.Same(substitute, position.Substitute);
        Assert.Equal(LineUpRole.Substitute, substitute.Role);
        Assert.Equal(2, position.Players.Count);
        Assert.Equal(1, report.HostTeam.SubstitutionCount);
    }

    [Fact]
    public void SetSubstitute_EmptyPosition_ThrowsSubstituteWithoutPlayer()
    {
        var report = _data.CreateReport();

        var exception = Assert.Throws<DomainValidationException>(() => report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups));

        Assert.Equal(ValidationError.SubstituteWithoutPlayer, exception.Error);
    }

    [Fact]
    public void RemovePlayer_WithSubstitute_ThrowsSubstituteWithoutPlayer()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);

        var exception = Assert.Throws<DomainValidationException>(() => report.HostTeam.GetPosition(1).RemovePlayer());

        Assert.Equal(ValidationError.SubstituteWithoutPlayer, exception.Error);
    }

    [Fact]
    public void RemovePlayer_WithResults_ThrowsPlayerHasResults()
    {
        var report = _data.CreateReportWithLineUp();
        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 1));

        var exception = Assert.Throws<DomainValidationException>(() => report.HostTeam.GetPosition(1).RemovePlayer());

        Assert.Equal(ValidationError.PlayerHasResults, exception.Error);
    }

    [Fact]
    public void RemovePlayer_AfterRemovingSubstitute_PositionEmptyAndPlayerSelectableAgain()
    {
        var report = _data.CreateReportWithLineUp();
        var position = report.HostTeam.GetPosition(1);
        position.SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);

        position.RemoveSubstitute();
        position.RemovePlayer();
        report.HostTeam.GetPosition(2).SetSubstitute(_data.HostPlayers[0], _data.AgeGroups);

        Assert.True(position.IsEmpty);
        Assert.Null(report.FindInLineUp(_data.HostPlayers[4]));
    }

    [Fact]
    public void SetLaneResult_Result_Stored()
    {
        var report = _data.CreateReportWithLineUp();
        var position = report.HostTeam.GetPosition(1);

        position.SetLaneResult(2, new LaneResult(90, 130, 1));

        Assert.Equal(new LaneResult(90, 130, 1), position.GetLaneResult(2));
        Assert.Null(position.GetLaneResult(1));
        Assert.Equal([null, new LaneResult(90, 130, 1), null, null], position.GetLaneResults());
    }

    [Fact]
    public void SetLaneResult_Changed_Replaced()
    {
        var report = _data.CreateReportWithLineUp();
        var position = report.HostTeam.GetPosition(1);
        position.SetLaneResult(2, new LaneResult(90, 130, 1));

        position.SetLaneResult(2, new LaneResult(91, 131, 0));

        Assert.Equal(new LaneResult(91, 131, 0), Assert.Single(position.Lanes).Result);
    }

    [Fact]
    public void SetLaneResult_Null_Removed()
    {
        var report = _data.CreateReportWithLineUp();
        var position = report.HostTeam.GetPosition(1);
        position.SetLaneResult(2, new LaneResult(90, 130, 1));

        position.SetLaneResult(2, null);

        Assert.Empty(position.Lanes);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void SetLaneResult_LaneOutsideGameSystem_ThrowsLaneNumberInvalid(int lane)
    {
        var report = _data.CreateReportWithLineUp();

        var exception = Assert.Throws<DomainValidationException>(
            () => report.HostTeam.GetPosition(1).SetLaneResult(lane, new LaneResult(90, 130, 1)));

        Assert.Equal(ValidationError.LaneNumberInvalid, exception.Error);
        Assert.Equal([4], exception.Arguments);
    }

    [Fact]
    public void SetLaneResult_ImpossibleForGameSystem_ThrowsFullPinsTooHigh()
    {
        var report = _data.CreateReportWithLineUp();

        var exception = Assert.Throws<DomainValidationException>(
            () => report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(136, 136, 0)));

        Assert.Equal(ValidationError.FullPinsTooHigh, exception.Error);
    }

    [Fact]
    public void SetLaneResult_EmptyPosition_ThrowsPositionWithoutPlayer()
    {
        var report = _data.CreateReport();

        var exception = Assert.Throws<DomainValidationException>(
            () => report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 1)));

        Assert.Equal(ValidationError.PositionWithoutPlayer, exception.Error);
    }

    [Fact]
    public void GetLaneResults_EmptyPosition_Null()
    {
        var report = _data.CreateReport();

        Assert.Null(report.HostTeam.GetPosition(1).GetLaneResults());
    }

    [Fact]
    public void Score_SampleResults_ResultOfTheSampleReport()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);

        var score = report.Score();

        Assert.True(score.IsComplete);
        Assert.Equal((2m, 4m), (score.Host.MatchPoints, score.Guest.MatchPoints));
        Assert.Equal((1991, 2035), (score.Host.Totals.TotalPins, score.Guest.Totals.TotalPins));
    }

    [Fact]
    public void Score_EmptyPositionOfTeamPlayingShort_CountsZero()
    {
        var report = _data.CreateReport();
        for (var number = 1; number <= 3; number++)
        {
            report.HostTeam.GetPosition(number).SetPlayer(_data.HostPlayers[number - 1], _data.AgeGroups);
        }
        for (var number = 1; number <= 4; number++)
        {
            report.GuestTeam.GetPosition(number).SetPlayer(_data.GuestPlayers[number - 1], _data.AgeGroups);
        }
        MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Sample4PlayersHost.Take(3).ToList());
        MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Sample4PlayersGuest);

        var score = report.Score();

        Assert.True(score.IsComplete);
        Assert.Equal(0, score.Host.Positions[3].Totals.TotalPins);
        Assert.Null(score.Host.Positions[3].Placement);
        Assert.Equal(1m, score.Guest.Positions[3].MatchPoints);
    }

    [Fact]
    public void Score_NewReportWithoutPlayers_NothingDecided()
    {
        var report = _data.CreateReport();

        var score = report.Score();

        Assert.False(score.IsComplete);
        Assert.All(score.Host.Positions, p => Assert.Null(p.Placement));
        Assert.Null(score.Host.MatchPoints);
        Assert.Null(score.Host.TablePoints);
    }

    [Fact]
    public void GetFinishErrors_NewReport_AllMissing()
    {
        var report = _data.CreateReport();
        report.HostTeam.GetPosition(1).SetPlayer(_data.HostPlayers[0], _data.AgeGroups);

        Assert.Equal(
            [ValidationError.ResultsIncomplete, ValidationError.StartTimeRequired, ValidationError.EndTimeRequired, ValidationError.CaptainNameRequired],
            report.GetFinishErrors());
    }

    [Fact]
    public void Finish_NoPlayers_ThrowsResultsIncomplete()
    {
        var report = _data.CreateReport();
        report.StartTime = new TimeOnly(10, 0);
        report.EndTime = new TimeOnly(12, 0);
        report.HostTeam.CaptainName = "Mustermann";
        report.GuestTeam.CaptainName = "Beispiel";

        var exception = Assert.Throws<DomainValidationException>(report.Finish);

        Assert.Equal(ValidationError.ResultsIncomplete, exception.Error);
        Assert.False(report.IsFinished);
    }

    [Fact]
    public void Finish_OneTeamWithoutPlayers_ThrowsResultsIncomplete()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        foreach (var position in report.GuestTeam.Positions)
        {
            for (var lane = 1; lane <= report.Rules.LaneCount; lane++)
            {
                position.SetLaneResult(lane, null);
            }
            position.RemoveSubstitute();
            position.RemovePlayer();
        }

        var exception = Assert.Throws<DomainValidationException>(report.Finish);

        Assert.Equal(ValidationError.ResultsIncomplete, exception.Error);
    }

    [Fact]
    public void GetFinishErrors_OneCaptainMissing_CaptainNameRequired()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.GuestTeam.CaptainName = null;

        Assert.Equal([ValidationError.CaptainNameRequired], report.GetFinishErrors());
    }

    [Fact]
    public void Finish_Complete_ResultStored()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);

        report.Finish();

        Assert.True(report.IsFinished);
        Assert.Equal(MatchReportState.Finished, report.State);
        Assert.Equal((1991, 2035), (report.HostTotalPins, report.GuestTotalPins));
        Assert.Equal((2m, 4m), (report.HostMatchPoints, report.GuestMatchPoints));
        Assert.Equal((0, 2), (report.HostTablePoints, report.GuestTablePoints));
    }

    [Fact]
    public void Finish_TotalPinsSystem_NoMatchPointsStored()
    {
        var data = new MatchReportTestData(GameSystem.Throws100, 4);
        var report = data.CreateReportWithLineUp();
        MatchReportTestData.EnterResults(report.HostTeam, ScoringTestData.Team(4, 2, new LaneResult(150, 210, 2)));
        MatchReportTestData.EnterResults(report.GuestTeam, ScoringTestData.Team(4, 2, new LaneResult(150, 211, 2)));
        report.StartTime = new TimeOnly(10, 0);
        report.EndTime = new TimeOnly(12, 0);
        report.HostTeam.CaptainName = "Mustermann";
        report.GuestTeam.CaptainName = "Beispiel";

        report.Finish();

        Assert.Equal((1680, 1688), (report.HostTotalPins, report.GuestTotalPins));
        Assert.Null(report.HostMatchPoints);
        Assert.Equal((0, 2), (report.HostTablePoints, report.GuestTablePoints));
    }

    [Fact]
    public void Finish_ResultsMissing_ThrowsResultsIncomplete()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.GuestTeam.GetPosition(4).SetLaneResult(4, null);

        var exception = Assert.Throws<DomainValidationException>(report.Finish);

        Assert.Equal(ValidationError.ResultsIncomplete, exception.Error);
        Assert.False(report.IsFinished);
    }

    [Fact]
    public void Finished_ChangeAnything_ThrowsMatchReportFinished()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Finish();

        Action[] changes =
        [
            () => report.Remarks = "Tippfehler",
            () => report.MatchDay = 3,
            () => report.League = _data.League,
            () => report.CopyVenue(_data.Venue),
            () => report.HostTeam.CaptainName = "Anders",
            () => report.HostTeam.RefereeOk = true,
            () => report.ChecklistItems[0].Answer = true,
            () => report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 1)),
            () => report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups),
            () => report.HostTeam.GetPosition(1).RemoveSubstitute(),
            report.Finish,
            // invalid values: the finished report is reported first
            () => report.Remarks = new string('x', MatchReport.MaxRemarksLength + 1),
            () => report.MatchDay = 0,
            () => report.HostTeam.GetPosition(2).SetSubstitute(_data.HostPlayers[0], _data.AgeGroups),
        ];

        Assert.All(changes, change => Assert.Equal(ValidationError.MatchReportFinished, Assert.Throws<DomainValidationException>(change).Error));
    }

    [Fact]
    public void Finish_Complete_SetPointsStored()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);

        report.Finish();

        Assert.Equal((8.5m, 7.5m), (report.HostSetPoints, report.GuestSetPoints));
    }

    [Fact]
    public void Abort_InProgress_AbortedWithoutResult()
    {
        var report = _data.CreateReport();

        report.Abort();

        Assert.Equal(MatchReportState.Aborted, report.State);
        Assert.True(report.IsAborted);
        Assert.False(report.IsInProgress);
        Assert.False(report.IsDeletable);
        Assert.Null(report.HostTotalPins);
    }

    [Fact]
    public void Aborted_ChangeAnything_ThrowsMatchReportAborted()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Abort();

        Action[] changes =
        [
            () => report.Remarks = "Stromausfall",
            () => report.EndTime = new TimeOnly(18, 0),
            () => report.HostTeam.CaptainName = "Anders",
            () => report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(90, 130, 1)),
            report.Finish,
            report.Abort,
        ];

        Assert.All(changes, change => Assert.Equal(ValidationError.MatchReportAborted, Assert.Throws<DomainValidationException>(change).Error));
    }

    [Fact]
    public void Abort_Finished_ThrowsMatchReportFinished()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Finish();

        var exception = Assert.Throws<DomainValidationException>(report.Abort);

        Assert.Equal(ValidationError.MatchReportFinished, exception.Error);
    }

    [Fact]
    public void Reopen_Aborted_InProgressWithoutCorrection()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Abort();

        report.Reopen();
        report.Remarks = "Spiel fortgesetzt";

        Assert.Equal(MatchReportState.InProgress, report.State);
        Assert.Equal(0, report.ReopenCount);
    }

    [Fact]
    public void Reopen_InProgress_ThrowsInvalidOperation()
    {
        var report = _data.CreateReport();

        Assert.Throws<InvalidOperationException>(report.Reopen);
        Assert.Equal(0, report.ReopenCount);
    }

    [Fact]
    public void Reopen_TwiceFinished_ReopenCountTwo()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Finish();
        report.Reopen();
        report.Finish();

        report.Reopen();

        Assert.Equal(2, report.ReopenCount);
        Assert.Null(report.HostSetPoints);
    }

    [Fact]
    public void Reopen_Finished_InProgressAndResultRemoved()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Finish();

        report.Reopen();
        report.Remarks = "Tippfehler korrigiert";

        Assert.Equal(MatchReportState.InProgress, report.State);
        Assert.Null(report.HostTotalPins);
        Assert.Null(report.GuestMatchPoints);
        Assert.Null(report.HostTablePoints);
    }

    [Fact]
    public void Reopen_ChangedAndFinishedAgain_NewResultStored()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Finish();
        report.Reopen();

        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(83, 200, 0));
        report.Finish();

        Assert.Equal(1991 - 118 + 200, report.HostTotalPins);
    }
}
