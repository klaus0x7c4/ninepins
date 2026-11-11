using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Desktop.I18n;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// a registration of the team in a league, shown in the team form: the players with a playing right;
/// players of other clubs become guest players (Q9)
/// </summary>
public sealed partial class TeamRegistrationViewModel : ViewModelBase
{
    private readonly IReadOnlyList<PlayerInfo> _allPlayers;
    private readonly Func<PlayerInfo, bool> _isGuest;

    /// <param name="allPlayers">every player, sorted by name, including the archived ones</param>
    /// <param name="isGuest">whether a player is a guest player of the team</param>
    /// <param name="playerIds">the players with a playing right</param>
    public TeamRegistrationViewModel(LeagueInfo league, IReadOnlyList<PlayerInfo> allPlayers, Func<PlayerInfo, bool> isGuest,
        IEnumerable<Guid> playerIds)
    {
        ArgumentNullException.ThrowIfNull(league);
        ArgumentNullException.ThrowIfNull(allPlayers);
        ArgumentNullException.ThrowIfNull(isGuest);
        ArgumentNullException.ThrowIfNull(playerIds);

        League = league;
        _allPlayers = allPlayers;
        _isGuest = isGuest;
        var ids = playerIds.ToHashSet();
        foreach (var player in allPlayers.Where(player => ids.Contains(player.Id)))
        {
            PlayingRights.Add(new PlayingRightRow(player, isGuest(player)));
        }
        AvailablePlayers = FindAvailablePlayers();
    }

    public LeagueInfo League { get; }

    /// <summary>
    /// the players with a playing right, sorted by name
    /// </summary>
    public ObservableCollection<PlayingRightRow> PlayingRights { get; } = [];

    public bool HasPlayingRights => PlayingRights.Count > 0;

    /// <summary>
    /// the players without a playing right in this registration
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<PlayerInfo> AvailablePlayers { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddPlayerCommand))]
    public partial PlayerInfo? SelectedPlayer { get; set; }

    /// <summary>
    /// the season after the one of the league, into which the registration can be taken over (Q74); null if
    /// there is none
    /// </summary>
    [ObservableProperty]
    public partial EntityChoice? NextSeason { get; set; }

    /// <summary>
    /// the selection of the league for *Take over* is open
    /// </summary>
    [ObservableProperty]
    public partial bool IsTakingOver { get; set; }

    /// <summary>
    /// the leagues of <see cref="NextSeason"/> the team is not registered in
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTakeOverLeagues))]
    public partial IReadOnlyList<LeagueInfo> TakeOverLeagues { get; set; } = [];

    public bool HasTakeOverLeagues => TakeOverLeagues.Count > 0;

    /// <summary>
    /// the league of <see cref="NextSeason"/> the registration is taken over into
    /// </summary>
    [ObservableProperty]
    public partial LeagueInfo? TakeOverLeague { get; set; }

    /// <summary>
    /// "Take over 4 players"
    /// </summary>
    public ILocalizable TakeOverText => new LocalizedPlural("TeamForm.TakeOverConfirm", PlayingRights.Count);

    /// <summary>
    /// the ids of the players with a playing right, sorted, to detect changes
    /// </summary>
    public string Snapshot => $"{League.Id}:{string.Join(",", PlayingRights.Select(row => row.Player.Id).Order())}";

    /// <summary>
    /// recalculates the guest players, e.g. after the club of a new team was changed
    /// </summary>
    public void RefreshGuests()
    {
        foreach (var row in PlayingRights)
        {
            row.IsGuest = _isGuest(row.Player);
        }
    }

    /// <summary>
    /// closes the selection of the league for *Take over*
    /// </summary>
    [RelayCommand]
    private void CancelTakeOver() => IsTakingOver = false;

    private bool CanAddPlayer() => SelectedPlayer is not null;

    [RelayCommand(CanExecute = nameof(CanAddPlayer))]
    private void AddPlayer()
    {
        var player = SelectedPlayer!;
        var index = 0;
        while (index < PlayingRights.Count && string.Compare(PlayingRights[index].Player.Name, player.Name, StringComparison.CurrentCultureIgnoreCase) <= 0)
        {
            index++;
        }
        PlayingRights.Insert(index, new PlayingRightRow(player, _isGuest(player)));
        SelectedPlayer = null;
        PlayingRightsChanged();
    }

    [RelayCommand]
    private void RemovePlayer(PlayingRightRow row)
    {
        if (PlayingRights.Remove(row))
        {
            PlayingRightsChanged();
        }
    }

    private void PlayingRightsChanged()
    {
        AvailablePlayers = FindAvailablePlayers();
        OnPropertyChanged(nameof(HasPlayingRights));
        OnPropertyChanged(nameof(TakeOverText));
    }

    private List<PlayerInfo> FindAvailablePlayers()
    {
        var registered = PlayingRights.Select(row => row.Player.Id).ToHashSet();
        // archived players keep their playing rights but get no new ones (ADR-0015)
        return [.. _allPlayers.Where(player => !player.IsArchived && !registered.Contains(player.Id))];
    }
}
