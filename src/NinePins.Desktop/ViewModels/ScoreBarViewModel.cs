using CommunityToolkit.Mvvm.ComponentModel;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// score bar above the areas of the report page (ADR-0020, Q84): the team names, in the middle the match points
/// large (100/200 throws: the total pins), per team the total pins and set points, and the pin difference of the
/// lanes entered on both sides. No green/red coloring.
/// </summary>
public sealed partial class ScoreBarViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string? HostTeamName { get; private set; }

    [ObservableProperty]
    public partial string? GuestTeamName { get; private set; }

    /// <summary>
    /// the game system has set points and match points (120 throws); otherwise the pins are the score
    /// </summary>
    [ObservableProperty]
    public partial bool HasSetPoints { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? HostScore { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GuestScore { get; private set; }

    /// <summary>
    /// below the score: "Intermediate MP" or "Final score · TP 2 : 0"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? ScoreLabel { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? HostPins { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GuestPins { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? HostSetPoints { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GuestSetPoints { get; private set; }

    /// <summary>
    /// the additional match points for the team total pins once all results are entered (120 throws), e.g. "+2"
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? HostAdditionalMatchPoints { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? GuestAdditionalMatchPoints { get; private set; }

    /// <summary>
    /// "+ 45 Kegel −" with the plus on the side of the leading team; null while no lane is entered on both sides
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Difference { get; private set; }

    public void Show(MatchReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var score = report.Score();
        HostTeamName = report.HostTeam.TeamName;
        GuestTeamName = report.GuestTeam.TeamName;
        HasSetPoints = score.Host.SetPoints is not null;

        if (HasSetPoints)
        {
            HostScore = Points(score.IsComplete ? score.Host.MatchPoints : score.Host.DuelMatchPoints);
            GuestScore = Points(score.IsComplete ? score.Guest.MatchPoints : score.Guest.DuelMatchPoints);
        }
        else
        {
            HostScore = Pins(score.Host.Totals.TotalPins);
            GuestScore = Pins(score.Guest.Totals.TotalPins);
        }
        // aborted: the score at the abort, not a final score (Q94)
        ScoreLabel = report.IsAborted ? new Localized("ScoreBar.AbortedScore")
            : SuddenVictoryResult(report, score) is { } suddenVictory
                ? score.SuddenVictoryWinner is null ? suddenVictory : new Localized("ScoreBar.SuddenVictoryScore", suddenVictory)
            : WinnerText(report, score) is { } winner ? new Localized("ScoreBar.WinnerScore", winner)
            : score is { IsComplete: true, Host.TablePoints: { } hostTablePoints, Guest.TablePoints: { } guestTablePoints }
                ? new Localized("ScoreBar.FinalScore", hostTablePoints, guestTablePoints)
                : new Localized(HasSetPoints ? "ScoreBar.IntermediateMatchPoints" : "ScoreBar.IntermediatePins");

        HostPins = Pins(score.Host.Totals.TotalPins);
        GuestPins = Pins(score.Guest.Totals.TotalPins);
        HostSetPoints = Points(score.Host.SetPoints);
        GuestSetPoints = Points(score.Guest.SetPoints);
        HostAdditionalMatchPoints = AdditionalPoints(score.Host.AdditionalMatchPoints);
        GuestAdditionalMatchPoints = AdditionalPoints(score.Guest.AdditionalMatchPoints);
        Difference = ResultsViewModel.DifferenceText(PinDifference.ForTeams(report.HostTeam.GetLaneResults(), report.GuestTeam.GetLaneResults()));
    }

    /// <summary>
    /// a draw decided by Sudden Victory (Q118): "Sudden Victory 25 : 22 · Winner: KSV Musterstadt I" (the pins of all
    /// rounds), "Sudden Victory open" while undecided; null for any other score. Also used by the live score
    /// window.
    /// </summary>
    internal static ILocalizable? SuddenVictoryResult(MatchReport report, MatchScore score)
    {
        if (!score.IsSuddenVictoryDraw)
        {
            return null;
        }
        return score.SuddenVictoryWinner is { } winner && report.SuddenVictoryPins is { } pins
            ? new Localized("MatchReportView.SuddenVictoryResult", pins.Host, pins.Guest, report.GetTeam(winner).TeamName)
            : new Localized("MatchReportView.SuddenVictoryOpen");
    }

    /// <summary>
    /// "Winner by set points: KSV Musterstadt I" of a match with Sudden Victory (Q129); null for any other match and
    /// while undecided
    /// </summary>
    internal static ILocalizable? WinnerText(MatchReport report, MatchScore score) => score.Winner is { } winner
        ? new Localized($"WinCriterion.{winner.Criterion}", report.GetTeam(winner.Side).TeamName)
        : null;

    private static ILocalizable Pins(int pins) => new Localized("MatchReportView.PinsValue", pins);

    private static ILocalizable? Points(decimal? points) =>
        points is { } value ? new Localized("MatchReportView.PointsValue", value) : null;

    private static ILocalizable? AdditionalPoints(decimal? points) =>
        points is { } value ? new Localized("ScoreBar.AdditionalMatchPoints", value) : null;
}
