using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// card of one duel (120 throws) or pairing (100/200 throws) in the result entry: host left, guest right
/// (ADR-0020)
/// </summary>
public sealed partial class ResultDuel : ObservableObject
{
    public ResultDuel(int number, ILocalizable title, ResultSide host, ResultSide guest)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(guest);

        Number = number;
        Title = title;
        Host = host;
        Guest = guest;
    }

    public int Number { get; }

    /// <summary>
    /// "Duell 1" or "Paarung 1"
    /// </summary>
    public ILocalizable Title { get; }

    public ResultSide Host { get; }

    public ResultSide Guest { get; }

    /// <summary>
    /// pin difference of the lanes entered on both sides, e.g. "+ 12 Kegel −"; null if none
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Difference { get; set; }

    /// <summary>
    /// match points of a decided duel (120 throws), e.g. "MP 1 : 0"; null otherwise
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? MatchPoints { get; set; }
}

/// <summary>
/// one side of a duel: the player of a position (with the substitute) and the lanes
/// </summary>
public sealed partial class ResultSide : ObservableObject
{
    public ResultSide(
        MatchSide side,
        int position,
        ILocalizable tag,
        ILocalizable laneHeader,
        bool hasSetPoints,
        IReadOnlyList<ResultLaneRow> lanes,
        ILocalizable didNotPlayText,
        IRelayCommand<ResultSide> didNotPlay,
        IRelayCommand showLineUp)
    {
        ArgumentNullException.ThrowIfNull(tag);
        ArgumentNullException.ThrowIfNull(laneHeader);
        ArgumentNullException.ThrowIfNull(lanes);
        ArgumentNullException.ThrowIfNull(didNotPlayText);
        ArgumentNullException.ThrowIfNull(didNotPlay);
        ArgumentNullException.ThrowIfNull(showLineUp);

        Side = side;
        Position = position;
        Tag = tag;
        LaneHeader = laneHeader;
        HasSetPoints = hasSetPoints;
        Lanes = lanes;
        DidNotPlayText = didNotPlayText;
        DidNotPlayCommand = didNotPlay;
        ShowLineUpCommand = showLineUp;
    }

    public MatchSide Side { get; }

    /// <summary>
    /// header of the lane column, "Satz" or "Bahn" (Q93); on the side, so the template needs no binding to the
    /// parent view, which fails while a card is rebuilt
    /// </summary>
    public ILocalizable LaneHeader { get; }

    /// <summary>
    /// the game system has set points (120 throws): the column is shown
    /// </summary>
    public bool HasSetPoints { get; }

    public int Position { get; }

    /// <summary>
    /// e.g. "Heim 1"
    /// </summary>
    public ILocalizable Tag { get; }

    /// <summary>
    /// player and substitute in one line, "A / B", so the lanes of both sides stay on the same height; null for an
    /// empty position; updated with every change of the line-up or the copied master data
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(HasPlayer))]
    public partial string? Names { get; set; }

    [ObservableProperty]
    public partial ILocalizable? Info { get; set; }

    public bool IsEmpty => Names is null;

    public bool HasPlayer => Names is not null;

    public IReadOnlyList<ResultLaneRow> Lanes { get; }

    /// <summary>
    /// "Did not play (0 / 0 / 0 in every set)"
    /// </summary>
    public ILocalizable DidNotPlayText { get; }

    public IRelayCommand<ResultSide> DidNotPlayCommand { get; }

    /// <summary>
    /// switches to the line-up, for an empty position
    /// </summary>
    public IRelayCommand ShowLineUpCommand { get; }

    /// <summary>
    /// e.g. "Platz 2" once all results of the team are entered
    /// </summary>
    [ObservableProperty]
    public partial ILocalizable? Placement { get; set; }

    // sums of the entered lanes

    [ObservableProperty]
    public partial ILocalizable? TotalFullPins { get; set; }

    [ObservableProperty]
    public partial ILocalizable? TotalTotalPins { get; set; }

    [ObservableProperty]
    public partial ILocalizable? TotalMisses { get; set; }

    [ObservableProperty]
    public partial ILocalizable? TotalClearingPins { get; set; }

    [ObservableProperty]
    public partial ILocalizable? TotalSetPoints { get; set; }

    /// <summary>
    /// errors and unusual values of the lanes, below the table
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<ResultMessage> Messages { get; set; } = [];

    /// <summary>
    /// a named player without any entered value: "did not play" enters 0 / 0 / 0 on every lane (Q57)
    /// </summary>
    [ObservableProperty]
    public partial bool CanSetDidNotPlay { get; set; }

    [ObservableProperty]
    public partial bool CanShowLineUp { get; set; }
}

/// <summary>
/// a message below the lanes of a side: an error (red), an unusual value (yellow) or an incomplete lane
/// </summary>
public sealed record ResultMessage(ILocalizable Text, bool IsError, bool IsWarning)
{
    public bool IsHint => !IsError && !IsWarning;
}
