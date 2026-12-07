using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Tests.MatchReports;

namespace NinePins.Tests.Persistence;

public sealed class MatchReportMappingTests : DatabaseTestBase
{
    private readonly MatchReportTestData _data = new();

    [Fact]
    public void Save_FinishedReport_LoadsAllProperties()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.MatchNumber = "1205";
        report.MatchDay = 2;
        report.RefereeName = "Schiri";
        report.Remarks = "Spieler5 für Spieler1 ab Wurf 66.";
        report.HostTeam.RefereeOk = true;
        report.ChecklistItems[0].Answer = true;
        report.ChecklistItems[1].Answer = false;
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups, StandInMarker.FromOtherTeam);
        report.Finish();
        SaveWithMasterData(report);

        using var session = Database.OpenSession();
        var loaded = session.Get<MatchReport>(report.Id);

        Assert.Equal(MatchReportState.Finished, loaded.State);
        Assert.Equal((GameSystem.Throws120, 4, "de-DE", "TKX"), (loaded.GameSystem, loaded.PlayersPerTeam, loaded.CultureName, loaded.AssociationName));
        Assert.Equal(_data.League.Id, loaded.League!.Id);
        Assert.Equal(("Landesklasse Männer", LeagueCategory.Men), (loaded.LeagueName, loaded.LeagueCategory));
        Assert.Equal(("1205", 2, MatchKind.LeagueMatch), (loaded.MatchNumber, loaded.MatchDay, loaded.MatchType));
        Assert.Equal(MatchReportTestData.MatchDate, loaded.Date);
        Assert.Equal((new TimeOnly(12, 45), new TimeOnly(14, 43)), (loaded.StartTime, loaded.EndTime));
        Assert.Equal(("Kegelsportzentrum", "Musterstadt", "Testkegel", 4), (loaded.VenueName, loaded.Town, loaded.PinMaterial, loaded.LaneCount));
        Assert.Equal(new DateOnly(2027, 12, 31), loaded.LaneCertificationValidUntil);
        Assert.Equal((LaneClassification.B, LaneSurface.Plastic), (loaded.LaneClassification, loaded.LaneSurface));
        Assert.Equal(("Schiri", "Spieler5 für Spieler1 ab Wurf 66."), (loaded.RefereeName, loaded.Remarks));
        Assert.Equal((8.5m, 7.5m), (loaded.HostSetPoints, loaded.GuestSetPoints));
        Assert.Equal((1991, 2035, 2m, 4m, 0, 2),
            (loaded.HostTotalPins, loaded.GuestTotalPins, loaded.HostMatchPoints, loaded.GuestMatchPoints, loaded.HostTablePoints, loaded.GuestTablePoints));
        Assert.Equal([("Bahn/Kugelmaterial in Ordnung", true), ("Protest", false)], loaded.ChecklistItems.Select(i => (i.Text, i.Answer)));
    }

    [Fact]
    public void Save_Report_LoadsTeamsLineUpAndResults()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups, StandInMarker.FromOtherTeam);
        SaveWithMasterData(report);

        using var session = Database.OpenSession();
        var loaded = session.Get<MatchReport>(report.Id);

        Assert.Equal(MatchReportState.InProgress, loaded.State);
        Assert.Equal(("KSV Musterstadt I", "Mustermann", (bool?)null), (loaded.HostTeam.TeamName, loaded.HostTeam.CaptainName, loaded.HostTeam.RefereeOk));
        Assert.Equal(_data.GuestTeam.Id, loaded.GuestTeam.Team.Id);
        var position = loaded.HostTeam.GetPosition(1);
        Assert.Equal(_data.HostPlayers[0].Id, position.StartingPlayer!.Player.Id);
        Assert.Equal(("Spieler1", "Heim", "Heim-1", new DateOnly(1981, 3, 15), "Männer", (StandInMarker?)null),
            (position.StartingPlayer.FirstName, position.StartingPlayer.LastName, position.StartingPlayer.PassNumber,
                position.StartingPlayer.BirthDate, position.StartingPlayer.AgeGroupName, position.StartingPlayer.StandIn));
        Assert.Equal((LineUpRole.Substitute, "Männer", StandInMarker.FromOtherTeam),
            (position.Substitute!.Role, position.Substitute.AgeGroupName, position.Substitute.StandIn));
        Assert.Equal(report.HostTeam.GetLaneResults(), loaded.HostTeam.GetLaneResults());
        Assert.Equal(report.GuestTeam.GetLaneResults(), loaded.GuestTeam.GetLaneResults());
        Assert.Equal((2m, 4m), (loaded.Score().Host.MatchPoints, loaded.Score().Guest.MatchPoints));
    }

    [Fact]
    public void Save_RemovedLaneResultAndSubstitute_DeletesRows()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.HostTeam.GetPosition(1).SetSubstitute(_data.HostPlayers[4], _data.AgeGroups);
        SaveWithMasterData(report);

        InTransaction(s =>
        {
            var loaded = s.Get<MatchReport>(report.Id);
            loaded.HostTeam.GetPosition(1).SetLaneResult(4, null);
            loaded.HostTeam.GetPosition(1).RemoveSubstitute();
        });

        Assert.Equal(2 * 4 * 4 - 1, CountRows("MatchLane"));
        Assert.Equal(2 * 4, CountRows("MatchPlayer"));
    }

    [Fact]
    public void Save_ChangedLaneResult_Updated()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        SaveWithMasterData(report);

        InTransaction(s => s.Get<MatchReport>(report.Id).GuestTeam.GetPosition(2).SetLaneResult(3, new LaneResult(90, 140, 2)));

        using var session = Database.OpenSession();
        Assert.Equal(new LaneResult(90, 140, 2), session.Get<MatchReport>(report.Id).GuestTeam.GetPosition(2).GetLaneResult(3));
    }

    [Fact]
    public void Save_FinishedBySuddenVictory_LoadsSuddenVictoriesAndWinner()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(18, 25);
        report.Finish();
        SaveWithMasterData(report);

        using var session = Database.OpenSession();
        var loaded = session.Get<MatchReport>(report.Id);

        Assert.True(loaded.SuddenVictory);
        Assert.Equal([(1, 20, 20), (2, 18, 25)], loaded.SuddenVictoryRounds.Select(s => (s.Number, s.HostPins, s.GuestPins)));
        Assert.Equal(MatchSide.Guest, loaded.SuddenVictoryWinner);
        Assert.Equal((null, null), (loaded.HostTablePoints, loaded.GuestTablePoints));
    }

    [Fact]
    public void Delete_Report_DeletesAllParts()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 23);
        SaveWithMasterData(report);

        InTransaction(s => s.Delete(s.Get<MatchReport>(report.Id)));

        Assert.All(new[] { "MatchReport", "MatchTeam", "MatchPosition", "MatchPlayer", "MatchLane", "MatchChecklistItem", "SuddenVictoryRound" },
            table => Assert.Equal(0, CountRows(table)));
        Assert.Equal(2, CountRows("Team"));
    }

    [Fact]
    public void Save_StartTime_StoredAsIsoTextWithDummyDate()
    {
        var report = _data.CreateReport();
        report.StartTime = new TimeOnly(9, 5);
        SaveWithMasterData(report);

        using var session = Database.OpenSession();
        var stored = session.CreateSQLQuery("select StartTime from MatchReport").UniqueResult<string>();

        Assert.Equal("2000-01-01 09:05:00", stored);
    }

    [Fact]
    public void Save_AssociationChecklist_LoadedInOrder()
    {
        var association = new Association("Testkegelverband");
        association.AddChecklistItem("A");
        association.AddChecklistItem("B");
        association.AddChecklistItem("C");
        association.MoveChecklistItem(association.ChecklistItems[2], 1);
        Save(association);

        using var session = Database.OpenSession();

        Assert.Equal(["C", "A", "B"], session.Get<Association>(association.Id).ChecklistItems.Select(i => i.Text));
    }

    [Fact]
    public void Save_AbortedReport_LoadedAbortedWithoutResult()
    {
        var report = MatchReportTestData.CreateSampleReport(_data);
        report.Abort();
        SaveWithMasterData(report);

        using var session = Database.OpenSession();
        var loaded = session.Get<MatchReport>(report.Id);

        Assert.Equal(MatchReportState.Aborted, loaded.State);
        Assert.Null(loaded.HostTotalPins);
        Assert.Equal(0, loaded.ReopenCount);
    }

    [Fact]
    public void Save_VenueLaneCount_Loaded()
    {
        Save(_data.Venue);

        using var session = Database.OpenSession();

        Assert.Equal(4, session.Get<Venue>(_data.Venue.Id).LaneCount);
    }

    private void SaveWithMasterData(MatchReport report)
    {
        var entities = new List<object> { _data.Association, _data.HostClub, _data.GuestClub, _data.Season, _data.League };
        entities.AddRange(_data.HostPlayers);
        entities.AddRange(_data.GuestPlayers);
        entities.AddRange([_data.HostTeam, _data.GuestTeam, report]);
        Save([.. entities]);
    }
}
