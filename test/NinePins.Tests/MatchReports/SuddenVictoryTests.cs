using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;

namespace NinePins.Tests.MatchReports;

/// <summary>
/// Sudden Victory of cup matches (DKBC SpO C 3.5, Q114–Q118)
/// </summary>
public sealed class SuddenVictoryTests
{
    private readonly MatchReportTestData _data = new();

    [Fact]
    public void CreateLeagueMatch_LeagueWithSuddenVictory_SettingCopied()
    {
        _data.League.SuddenVictory = true;

        var report = _data.CreateReport();
        _data.League.SuddenVictory = false;

        Assert.True(report.SuddenVictory);
    }

    [Fact]
    public void CreateLeagueMatch_LeagueWithoutSuddenVictory_Off()
    {
        Assert.False(_data.CreateReport().SuddenVictory);
    }

    [Fact]
    public void Constructor_GameSystemWithoutSuddenVictory_Off()
    {
        _data.League.SuddenVictory = true;

        var report = new MatchReport(_data.League, GameSystem.Throws100, 6, _data.HostTeam, _data.GuestTeam, MatchReportTestData.MatchDate);

        Assert.False(report.SuddenVictory);
    }

    [Fact]
    public void League_OtherLeague_SettingCopied()
    {
        var report = _data.CreateReport();
        var cup = new League("Pokal", _data.Season, _data.Association, LeagueCategory.Men, GameSystem.Throws120, 4) { SuddenVictory = true };

        report.League = cup;

        Assert.True(report.SuddenVictory);
    }

    [Fact]
    public void LeagueSuddenVictory_GameSystemWithoutSuddenVictory_ThrowsSuddenVictoryNotSupported()
    {
        var league = new League("Liga", _data.Season, _data.Association, LeagueCategory.Men, GameSystem.Throws100, 6);

        var exception = Assert.Throws<DomainValidationException>(() => league.SuddenVictory = true);

        Assert.Equal(ValidationError.SuddenVictoryNotSupported, exception.Error);
    }

    [Fact]
    public void LeagueSetGameSystem_GameSystemWithoutSuddenVictory_TurnedOff()
    {
        _data.League.SuddenVictory = true;

        _data.League.SetGameSystem(GameSystem.Throws200, 6);

        Assert.False(_data.League.SuddenVictory);
    }

    [Fact]
    public void SuddenVictory_ReportWithGameSystemWithoutSuddenVictory_ThrowsSuddenVictoryNotSupported()
    {
        var report = new MatchReport(_data.League, GameSystem.Throws100, 6, _data.HostTeam, _data.GuestTeam, MatchReportTestData.MatchDate);

        var exception = Assert.Throws<DomainValidationException>(() => report.SuddenVictory = true);

        Assert.Equal(ValidationError.SuddenVictoryNotSupported, exception.Error);
    }

    [Fact]
    public void Score_DrawWithSuddenVictory_FinalScoreKeptNoTablePoints()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);

        var score = report.Score();

        Assert.True(score.IsSuddenVictoryDraw);
        Assert.Null(score.SuddenVictoryWinner);
        Assert.Equal((3m, 3m, 8m, 8m), (score.Host.MatchPoints, score.Guest.MatchPoints, score.Host.SetPoints, score.Guest.SetPoints));
        Assert.Equal((null, null), (score.Host.TablePoints, score.Guest.TablePoints));
    }

    [Fact]
    public void Score_DrawWithoutSuddenVictory_DrawWithTablePoints()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.SuddenVictory = false;

        var score = report.Score();

        Assert.False(score.IsSuddenVictoryDraw);
        Assert.Equal((1, 1), (score.Host.TablePoints, score.Guest.TablePoints));
    }

    [Fact]
    public void Score_MoreMatchPoints_WinnerByMatchPoints()
    {
        _data.League.SuddenVictory = true;
        var report = MatchReportTestData.CreateSampleReport(_data);

        Assert.Equal(new MatchWinner(MatchSide.Guest, WinCriterion.MatchPoints), report.Score().Winner);
    }

    [Fact]
    public void Score_EqualMatchPointsMoreSetPoints_WinnerBySetPoints()
    {
        var report = MatchReportTestData.CreateSetPointsWin(_data);

        var score = report.Score();

        Assert.Equal((3m, 3m, 8.5m, 7.5m), (score.Host.MatchPoints, score.Guest.MatchPoints, score.Host.SetPoints, score.Guest.SetPoints));
        Assert.False(score.IsSuddenVictoryDraw);
        Assert.Equal((null, null), (score.Host.TablePoints, score.Guest.TablePoints));
        Assert.Equal(new MatchWinner(MatchSide.Host, WinCriterion.SetPoints), score.Winner);
    }

    [Fact]
    public void Score_MatchWithoutSuddenVictory_NoWinner()
    {
        Assert.Null(MatchReportTestData.CreateSampleReport(_data).Score().Winner);
    }

    [Fact]
    public void Score_ResultsMissing_NoSuddenVictoryDraw()
    {
        _data.League.SuddenVictory = true;
        var report = _data.CreateReportWithLineUp();

        Assert.False(report.Score().IsSuddenVictoryDraw);
    }

    [Fact]
    public void AddSuddenVictoryRound_NoDraw_ThrowsSuddenVictoryNotPossible()
    {
        _data.League.SuddenVictory = true;
        var report = MatchReportTestData.CreateSampleReport(_data);

        var exception = Assert.Throws<DomainValidationException>(() => report.AddSuddenVictoryRound(20, 18));

        Assert.Equal(ValidationError.SuddenVictoryNotPossible, exception.Error);
    }

    [Fact]
    public void AddSuddenVictoryRound_ReportWithoutSuddenVictory_ThrowsSuddenVictoryNotPossible()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.SuddenVictory = false;

        var exception = Assert.Throws<DomainValidationException>(() => report.AddSuddenVictoryRound(20, 18));

        Assert.Equal(ValidationError.SuddenVictoryNotPossible, exception.Error);
    }

    [Fact]
    public void AddSuddenVictoryRound_EqualThenDecided_NumberedLastDecides()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);

        report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(18, 25);

        Assert.Equal([(1, 20, 20), (2, 18, 25)], report.SuddenVictoryRounds.Select(s => (s.Number, s.HostPins, s.GuestPins)));
        Assert.Equal(MatchSide.Guest, report.Score().SuddenVictoryWinner);
    }

    [Fact]
    public void SuddenVictoryPins_TwoRounds_PinsAddedUp()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        Assert.Null(report.SuddenVictoryPins);

        report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(18, 25);

        Assert.Equal((38, 45), report.SuddenVictoryPins);
    }

    [Fact]
    public void AddSuddenVictoryRound_AlreadyDecided_ThrowsSuddenVictoryAlreadyDecided()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(25, 20);

        var exception = Assert.Throws<DomainValidationException>(() => report.AddSuddenVictoryRound(20, 20));

        Assert.Equal(ValidationError.SuddenVictoryAlreadyDecided, exception.Error);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, 55)]
    public void AddSuddenVictoryRound_PinsOutOfRange_ThrowsSuddenVictoryPinsOutOfRange(int hostPins, int guestPins)
    {
        // 4 lanes: 2 players of the last round, 2 × 3 × 9 = 54 pins at most
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);

        var exception = Assert.Throws<DomainValidationException>(() => report.AddSuddenVictoryRound(hostPins, guestPins));

        Assert.Equal((ValidationError.SuddenVictoryPinsOutOfRange, 54), (exception.Error, (int)exception.Arguments[0]));
    }

    [Theory]
    [InlineData(6, null, 162)]
    [InlineData(6, 6, 81)]
    [InlineData(6, 4, 54)]
    [InlineData(6, 12, 162)]
    [InlineData(4, 1, 27)]
    [InlineData(6, 8, 81)]
    [InlineData(6, 10, 81)]
    [InlineData(4, 6, 54)]
    public void MaxSuddenVictoryRoundPins_LanesOfTheVenue_ThreeThrowsPerPlayerOfTheLastRound(int playersPerTeam, int? lanes, int expected)
    {
        var data = new MatchReportTestData(playersPerTeam: playersPerTeam);
        var report = data.CreateReport();
        report.LaneCount = lanes;

        Assert.Equal(expected, report.MaxSuddenVictoryRoundPins);
    }

    [Fact]
    public void ChangeSuddenVictoryRound_LastOne_Changed()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        var suddenVictory = report.AddSuddenVictoryRound(20, 20);

        report.ChangeSuddenVictoryRound(suddenVictory, 21, 20);

        Assert.Equal(MatchSide.Host, report.Score().SuddenVictoryWinner);
    }

    [Fact]
    public void ChangeSuddenVictoryRound_EarlierOneUnequal_ThrowsSuddenVictoryMustBeEqual()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        var first = report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(20, 20);

        var exception = Assert.Throws<DomainValidationException>(() => report.ChangeSuddenVictoryRound(first, 22, 20));

        Assert.Equal(ValidationError.SuddenVictoryMustBeEqual, exception.Error);
    }

    [Fact]
    public void RemoveLastSuddenVictoryRound_TwoEntered_SecondRemoved()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 20);
        report.AddSuddenVictoryRound(25, 20);

        report.RemoveLastSuddenVictoryRound();

        Assert.Equal([1], report.SuddenVictoryRounds.Select(s => s.Number));
        Assert.Null(report.Score().SuddenVictoryWinner);
    }

    [Fact]
    public void GetFinishErrors_DrawUndecided_SuddenVictoryRequired()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 20);

        Assert.Equal([ValidationError.SuddenVictoryRequired], report.GetFinishErrors());
    }

    [Fact]
    public void Finish_DecidedBySuddenVictory_WinnerStoredNoTablePoints()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 23);

        report.Finish();

        Assert.Equal((MatchSide.Guest, 3m, 3m), (report.SuddenVictoryWinner, report.HostMatchPoints, report.GuestMatchPoints));
        Assert.Equal((null, null), (report.HostTablePoints, report.GuestTablePoints));
    }

    [Fact]
    public void Reopen_DecidedBySuddenVictory_WinnerCleared()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 23);
        report.Finish();

        report.Reopen();

        Assert.Null(report.SuddenVictoryWinner);
    }

    [Fact]
    public void RemoveLastSuddenVictoryRound_Finished_ThrowsMatchReportFinished()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 23);
        report.Finish();

        var exception = Assert.Throws<DomainValidationException>(() => report.RemoveLastSuddenVictoryRound());

        Assert.Equal(ValidationError.MatchReportFinished, exception.Error);
    }

    [Fact]
    public void Find_SuddenVictoryAfterResultCorrected_SuddenVictoryNotNeeded()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.AddSuddenVictoryRound(20, 23);
        Assert.DoesNotContain(MatchReportWarnings.Find(report, MatchReportTestData.MatchDate), w => w.Code == WarningCode.SuddenVictoryNotNeeded);

        report.HostTeam.GetPosition(1).SetLaneResult(1, new LaneResult(60, 95, 1));

        Assert.Contains(MatchReportWarning.ForReport(WarningCode.SuddenVictoryNotNeeded), MatchReportWarnings.Find(report, MatchReportTestData.MatchDate));
        Assert.Null(report.Score().SuddenVictoryWinner);
    }

    [Fact]
    public void ChangeSuddenVictoryRound_ReportWithoutSuddenVictory_ThrowsSuddenVictoryNotPossible()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        var suddenVictory = report.AddSuddenVictoryRound(20, 20);
        report.SuddenVictory = false;

        var exception = Assert.Throws<DomainValidationException>(() => report.ChangeSuddenVictoryRound(suddenVictory, 30, 10));

        Assert.Equal(ValidationError.SuddenVictoryNotPossible, exception.Error);
    }

    [Fact]
    public void Find_LaneCountLoweredAfterSuddenVictory_SuddenVictoryPinsTooHigh()
    {
        var report = MatchReportTestData.CreateSuddenVictoryDraw(_data);
        report.LaneCount = null;
        report.AddSuddenVictoryRound(60, 50);
        Assert.DoesNotContain(MatchReportWarnings.Find(report, MatchReportTestData.MatchDate), w => w.Code == WarningCode.SuddenVictoryPinsTooHigh);

        report.LaneCount = 4;

        Assert.Contains(MatchReportWarning.ForReport(WarningCode.SuddenVictoryPinsTooHigh, 54), MatchReportWarnings.Find(report, MatchReportTestData.MatchDate));
    }
}
