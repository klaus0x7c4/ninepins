using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// dialog to choose the player or the substitute of a position (ADR-0020): the players with a playing right in
/// the league (or of the club if all club players are eligible), stand-ins from other teams of the club as
/// [E] / [OE] (Q31) and, after a search of at least two letters, all other players, which only gives a warning
/// (Q59). Players already in the line-up are shown but cannot be chosen. For a substitute the first throw can be
/// entered, which suggests the remark "B für A ab Wurf N." (Q88). The result is null if the user cancels.
/// </summary>
public sealed partial class PlayerSelectionViewModel : DialogViewModel<PlayerSelection?>
{
    /// <summary>
    /// letters to type before players of other clubs are shown
    /// </summary>
    public const int MinSearchLengthForOtherPlayers = 2;

    // the first throw of a substitute: not the first one of the player
    private const int MinFromThrow = 2;

    private readonly IReadOnlyList<PlayerCandidate> _candidates;

    /// <param name="heading">e.g. "Player for host 2"</param>
    /// <param name="subheading">team and league</param>
    /// <param name="eligibleLabel">label of the group <see cref="PlayerCandidateGroup.Eligible"/></param>
    /// <param name="candidates">the players to choose from, sorted as they are shown</param>
    /// <param name="replacedPlayerName">substitute only: the player who is replaced; null when choosing the
    /// player of the position</param>
    /// <param name="throwsPerPlayer">throws of a player in the game system, the highest first throw of a
    /// substitute</param>
    public PlayerSelectionViewModel(
        ILocalizable heading,
        string subheading,
        ILocalizable eligibleLabel,
        IReadOnlyList<PlayerCandidate> candidates,
        string? replacedPlayerName,
        int throwsPerPlayer)
    {
        ArgumentNullException.ThrowIfNull(heading);
        ArgumentNullException.ThrowIfNull(subheading);
        ArgumentNullException.ThrowIfNull(eligibleLabel);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentOutOfRangeException.ThrowIfLessThan(throwsPerPlayer, MinFromThrow);

        Heading = heading;
        Subheading = subheading;
        EligibleLabel = eligibleLabel;
        _candidates = candidates;
        ReplacedPlayerName = replacedPlayerName;
        MaxFromThrow = throwsPerPlayer;
        Filter();
    }

    public ILocalizable Heading { get; }

    public string Subheading { get; }

    public ILocalizable EligibleLabel { get; }

    /// <summary>
    /// the player replaced by the substitute; null when choosing the player of the position
    /// </summary>
    public string? ReplacedPlayerName { get; }

    public bool IsSubstitute => ReplacedPlayerName is not null;

    /// <summary>
    /// lowest first throw of a substitute, as decimal for the NumericUpDown control
    /// </summary>
    public static decimal MinimumFromThrow => MinFromThrow;

    /// <summary>
    /// <see cref="MaxFromThrow"/> as decimal for the NumericUpDown control
    /// </summary>
    public decimal MaximumFromThrow => MaxFromThrow;

    public int MaxFromThrow { get; }

    /// <summary>
    /// label of the check box: "… für A ab Wurf … in die Bemerkungen schreiben"
    /// </summary>
    public ILocalizable? AppendRemarkLabel => ReplacedPlayerName is null
        ? null
        : new Localized("PlayerSelectionView.AppendRemark", ReplacedPlayerName);

    /// <summary>
    /// name or pass number
    /// </summary>
    [ObservableProperty]
    public partial string? SearchText { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<PlayerCandidate> EligiblePlayers { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStandInPlayers))]
    public partial IReadOnlyList<PlayerCandidate> StandInPlayers { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasOtherPlayers))]
    public partial IReadOnlyList<PlayerCandidate> OtherPlayers { get; private set; } = [];

    public bool HasNoEligiblePlayers => EligiblePlayers.Count == 0;

    public bool HasStandInPlayers => StandInPlayers.Count > 0;

    public bool HasOtherPlayers => OtherPlayers.Count > 0;

    /// <summary>
    /// the hint that players of other clubs appear after a search
    /// </summary>
    [ObservableProperty]
    public partial bool ShowsOtherPlayersHint { get; private set; }

    /// <summary>
    /// substitute only: first throw of the substitute, optional; decimal, because the NumericUpDown control works
    /// with decimals
    /// </summary>
    [ObservableProperty]
    public partial decimal? FromThrow { get; set; }

    [ObservableProperty]
    public partial ILocalizable? FromThrowError { get; private set; }

    /// <summary>
    /// substitute only: append "B für A ab Wurf N." to the remarks if the first throw is entered (Q88)
    /// </summary>
    [ObservableProperty]
    public partial bool AppendRemark { get; set; } = true;

    partial void OnSearchTextChanged(string? value) => Filter();

    partial void OnFromThrowChanged(decimal? value) => FromThrowError = null;

    partial void OnEligiblePlayersChanged(IReadOnlyList<PlayerCandidate> value) => OnPropertyChanged(nameof(HasNoEligiblePlayers));

    [RelayCommand]
    private void Choose(PlayerCandidate candidate) => Select(candidate, null);

    /// <summary>
    /// chooses a stand-in from a lower or another team, [E]
    /// </summary>
    [RelayCommand]
    private void ChooseAsStandIn(PlayerCandidate candidate) => Select(candidate, StandInMarker.FromOtherTeam);

    /// <summary>
    /// chooses a stand-in from a higher team, [OE]
    /// </summary>
    [RelayCommand]
    private void ChooseAsHigherStandIn(PlayerCandidate candidate) => Select(candidate, StandInMarker.FromHigherTeam);

    [RelayCommand]
    private void Cancel() => Close(null);

    private void Select(PlayerCandidate candidate, StandInMarker? standIn)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (candidate.IsUsed)
        {
            return;
        }

        int? fromThrow = null;
        if (IsSubstitute && FromThrow is { } value)
        {
            if (value != decimal.Truncate(value) || value < MinFromThrow || value > MaxFromThrow)
            {
                FromThrowError = new Localized("PlayerSelectionView.FromThrowInvalid", MinFromThrow, MaxFromThrow);
                return;
            }
            fromThrow = (int)value;
        }

        Close(new PlayerSelection(candidate.Id, standIn, fromThrow, fromThrow is not null && AppendRemark));
    }

    private void Filter()
    {
        var search = SearchText?.Trim() ?? string.Empty;
        var matching = _candidates.Where(candidate => Matches(candidate, search)).ToList();
        EligiblePlayers = [.. matching.Where(candidate => candidate.Group == PlayerCandidateGroup.Eligible)];
        StandInPlayers = [.. matching.Where(candidate => candidate.Group == PlayerCandidateGroup.StandIn)];
        var searchesOthers = search.Length >= MinSearchLengthForOtherPlayers;
        OtherPlayers = searchesOthers ? [.. matching.Where(candidate => candidate.Group == PlayerCandidateGroup.Other)] : [];
        ShowsOtherPlayersHint = !searchesOthers && _candidates.Any(candidate => candidate.Group == PlayerCandidateGroup.Other);
    }

    /// <summary>
    /// the search text is found in "first last", "last first" or the pass number, ignoring case and accents
    /// </summary>
    private static bool Matches(PlayerCandidate candidate, string search)
    {
        if (search.Length == 0)
        {
            return true;
        }
        var text = $"{candidate.FirstName} {candidate.LastName} {candidate.FirstName} {candidate.PassNumber}";
        return CultureInfo.CurrentCulture.CompareInfo.IndexOf(
            text, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}
