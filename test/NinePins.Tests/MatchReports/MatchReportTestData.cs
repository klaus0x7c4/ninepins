using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Tests.GameSystems;

namespace NinePins.Tests.MatchReports;

/// <summary>
/// an invented match: two clubs with one team each, a league with registered players
/// </summary>
internal sealed class MatchReportTestData
{
    public MatchReportTestData(GameSystem gameSystem = GameSystem.Throws120, int playersPerTeam = 4)
    {
        Association = new Association("Testkegelverband", "TKX");
        Association.AddChecklistItem("Bahn/Kugelmaterial in Ordnung");
        Association.AddChecklistItem("Protest");
        HostClub = new Club("KSV Musterstadt");
        GuestClub = new Club("SV Beispielhausen");
        Season = Season.CreateSportsYear(2026);
        League = new League("Landesklasse Männer", Season, Association, LeagueCategory.Men, gameSystem, playersPerTeam);
        HostTeam = new Team("KSV Musterstadt I", HostClub);
        GuestTeam = new Team("SV Beispielhausen II", GuestClub);
        HostPlayers = CreatePlayers(HostClub, "Heim", playersPerTeam + 1);
        GuestPlayers = CreatePlayers(GuestClub, "Gast", playersPerTeam + 1);
        var hostRegistration = HostTeam.Register(League);
        var guestRegistration = GuestTeam.Register(League);
        foreach (var player in HostPlayers)
        {
            hostRegistration.GrantPlayingRight(player);
        }
        foreach (var player in GuestPlayers)
        {
            guestRegistration.GrantPlayingRight(player);
        }
        Venue = new Venue("Kegelsportzentrum", "Musterstadt")
        {
            LaneCount = 4,
            LaneCertificationValidUntil = new DateOnly(2027, 12, 31),
            LaneClassification = LaneClassification.B,
            LaneSurface = LaneSurface.Plastic,
            PinMaterial = "Testkegel",
        };
    }

    public static DateOnly MatchDate { get; } = new(2026, 9, 26);

    public Association Association { get; }

    public Club HostClub { get; }

    public Club GuestClub { get; }

    public Season Season { get; }

    public League League { get; }

    public Team HostTeam { get; }

    public Team GuestTeam { get; }

    /// <summary>
    /// registered players of the host team; one more than the positions, e.g. for a substitute
    /// </summary>
    public IReadOnlyList<Player> HostPlayers { get; }

    public IReadOnlyList<Player> GuestPlayers { get; }

    public Venue Venue { get; }

    /// <summary>
    /// age groups of the men; the players of the test data (born 1981 – 1986) are in "Männer"
    /// </summary>
    public IReadOnlyList<AgeGroup> AgeGroups { get; } =
    [
        new AgeGroup("Männer", Gender.Male, 19, 49),
        new AgeGroup("Senioren A", Gender.Male, 50, 59),
    ];

    public MatchReport CreateReport()
    {
        return MatchReport.CreateLeagueMatch(League, HostTeam, GuestTeam, MatchDate, Venue);
    }

    /// <summary>
    /// report with complete line-ups (no substitutes)
    /// </summary>
    public MatchReport CreateReportWithLineUp()
    {
        var report = CreateReport();
        for (var number = 1; number <= report.PlayersPerTeam; number++)
        {
            report.HostTeam.GetPosition(number).SetPlayer(HostPlayers[number - 1], AgeGroups);
            report.GuestTeam.GetPosition(number).SetPlayer(GuestPlayers[number - 1], AgeGroups);
        }
        return report;
    }

    /// <summary>
    /// report of the sample report with 4 players (2.0 : 4.0), ready to be finished
    /// </summary>
    public static MatchReport CreateSampleReport(MatchReportTestData? data = null)
    {
        data ??= new MatchReportTestData();
        var report = data.CreateReportWithLineUp();
        EnterResults(report.HostTeam, ScoringTestData.Sample4PlayersHost);
        EnterResults(report.GuestTeam, ScoringTestData.Sample4PlayersGuest);
        report.StartTime = new TimeOnly(12, 45);
        report.EndTime = new TimeOnly(14, 43);
        report.HostTeam.CaptainName = "Mustermann";
        report.GuestTeam.CaptainName = "Beispiel";
        return report;
    }

    /// <summary>
    /// report of a cup match with Sudden Victory and 4 players that ended in a draw (both teams with the results of
    /// the host team of the sample report: 3 : 3 MP, 8 : 8 SP), ready to be finished except for the Sudden Victory
    /// </summary>
    public static MatchReport CreateSuddenVictoryDraw(MatchReportTestData? data = null)
    {
        data ??= new MatchReportTestData();
        data.League.SuddenVictory = true;
        var report = CreateSampleReport(data);
        EnterResults(report.GuestTeam, ScoringTestData.Sample4PlayersHost);
        return report;
    }

    /// <summary>
    /// report of a cup match with Sudden Victory and 4 players that the host team won by set points: 3 : 3 MP,
    /// 8.5 : 7.5 SP and equal pins
    /// </summary>
    public static MatchReport CreateSetPointsWin(MatchReportTestData? data = null)
    {
        var report = CreateSuddenVictoryDraw(data);
        // the host wins two lanes of the first duel, the guest one lane of the second duel
        SetLane(report.HostTeam, 1, 1, 151);
        SetLane(report.GuestTeam, 1, 1, 150);
        SetLane(report.HostTeam, 1, 2, 151);
        SetLane(report.GuestTeam, 1, 2, 150);
        SetLane(report.HostTeam, 2, 1, 150);
        SetLane(report.GuestTeam, 2, 1, 152);
        return report;

        static void SetLane(MatchTeam team, int position, int lane, int totalPins) =>
            team.GetPosition(position).SetLaneResult(lane, new LaneResult(100, totalPins, 1));
    }

    public static void EnterResults(MatchTeam team, IReadOnlyList<IReadOnlyList<LaneResult?>> results)
    {
        for (var position = 0; position < results.Count; position++)
        {
            for (var lane = 0; lane < results[position].Count; lane++)
            {
                team.GetPosition(position + 1).SetLaneResult(lane + 1, results[position][lane]);
            }
        }
    }

    private static List<Player> CreatePlayers(Club club, string lastName, int count)
    {
        return [.. Enumerable.Range(1, count).Select(i =>
            new Player($"Spieler{i}", lastName, new DateOnly(1980 + i, 3, 15), Gender.Male, club) { PassNumber = $"{lastName}-{i}" })];
    }
}
