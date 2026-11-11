using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// the choices of the team form, loaded from the database
/// </summary>
/// <param name="Clubs">sorted by name</param>
/// <param name="Seasons">the newest first</param>
/// <param name="CurrentSeasonId">the season shown first: the one containing today, otherwise the newest</param>
/// <param name="Leagues">the leagues of all seasons, sorted by name</param>
/// <param name="Players">every player, sorted by name, including the archived ones (they keep their playing
/// rights)</param>
public sealed record TeamFormChoices(
    IReadOnlyList<EntityChoice> Clubs,
    IReadOnlyList<EntityChoice> Seasons,
    Guid? CurrentSeasonId,
    IReadOnlyList<LeagueInfo> Leagues,
    IReadOnlyList<PlayerInfo> Players);

/// <summary>
/// form of a team: name, club (chosen for a new team only, a team does not change its club) and the
/// registrations per league with the playing rights (Q9, Q73, Q82), shown per season. The input is checked by
/// the rules of <see cref="Team"/> itself (ADR-0011).
/// </summary>
public sealed partial class TeamFormViewModel : ViewModelBase, IMasterDataForm
{
    private static readonly ILocalizable NewTitle = new Localized("TeamForm.New");
    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");
    private static readonly ILocalizable RemoveRegistrationTitle = new Localized("TeamForm.RemoveRegistrationTitle");

    private readonly IDialogService _dialogs;
    private readonly List<TeamRegistrationViewModel> _registrations = [];
    private TeamFormChoices _choices = new([], [], null, [], []);
    private FormValues? _loaded;

    /// <summary>
    /// set while <see cref="Load"/> selects the season; the registrations are shown once afterwards
    /// </summary>
    private bool _loading;

    public TeamFormViewModel(IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);

        _dialogs = dialogs;
    }

    public static int MaxNameLength => Team.MaxNameLength;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? Name { get; set; }

    /// <summary>
    /// the clubs to choose from, sorted by name
    /// </summary>
    public IReadOnlyList<EntityChoice> Clubs => _choices.Clubs;

    /// <summary>
    /// null only if there is no club yet
    /// </summary>
    [ObservableProperty]
    public partial EntityChoice? Club { get; set; }

    /// <summary>
    /// the seasons whose registrations can be shown, the newest first
    /// </summary>
    public IReadOnlyList<EntityChoice> Seasons => _choices.Seasons;

    /// <summary>
    /// the season whose registrations are shown; null if there is no season
    /// </summary>
    [ObservableProperty]
    public partial EntityChoice? Season { get; set; }

    /// <summary>
    /// the registrations in the leagues of <see cref="Season"/>
    /// </summary>
    public ObservableCollection<TeamRegistrationViewModel> SeasonRegistrations { get; } = [];

    public bool HasSeasonRegistrations => SeasonRegistrations.Count > 0;

    /// <summary>
    /// the leagues of <see cref="Season"/> the team is not registered in
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRegisterAnywhere))]
    public partial IReadOnlyList<LeagueInfo> AvailableLeagues { get; private set; } = [];

    public bool CanRegisterAnywhere => AvailableLeagues.Count > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    public partial LeagueInfo? SelectedLeague { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? ClubError { get; private set; }

    /// <summary>
    /// header of the form: the name, "New team" while none is entered
    /// </summary>
    public ILocalizable Heading => string.IsNullOrWhiteSpace(Name) ? NewTitle : new NotLocalized(Name.Trim());

    /// <summary>
    /// below the header: the hint that a new entry is saved when it is left
    /// </summary>
    public ILocalizable? SubHeading => IsNew ? NewSubtitle : null;

    /// <summary>
    /// "Season 2026/2027: not registered in any league yet."
    /// </summary>
    public ILocalizable? NoRegistrationText => Season is null ? null : new Localized("TeamForm.NotRegistered", Season.Name);

    public bool HasChanges => CurrentValues() != _loaded;

    /// <summary>
    /// shows <paramref name="team"/>; null: a new team of <paramref name="clubId"/>, which counts as unchanged
    /// until something is entered
    /// </summary>
    /// <param name="clubId">the preselected club of a new team</param>
    public void Load(Team? team, TeamFormChoices choices, Guid? clubId = null)
    {
        ArgumentNullException.ThrowIfNull(choices);

        _choices = choices;
        OnPropertyChanged(nameof(Clubs));
        OnPropertyChanged(nameof(Seasons));
        Name = team?.Name;
        var selectedClubId = team?.Club.Id ?? clubId;
        // the rows of the previously shown team are removed first, the club change would recheck their guests
        _registrations.Clear();
        Club = choices.Clubs.FirstOrDefault(club => club.Id == selectedClubId) ?? choices.Clubs.FirstOrDefault();
        var leagues = choices.Leagues.ToDictionary(league => league.Id);
        foreach (var registration in team?.Registrations ?? [])
        {
            if (leagues.TryGetValue(registration.League.Id, out var league))
            {
                _registrations.Add(CreateRegistration(league, registration.PlayingRights.Select(right => right.Player.Id)));
            }
        }
        IsNew = team is null;
        NameError = null;
        ClubError = null;
        _loading = true;
        try
        {
            // the choices are records: resetting first notifies the selection also if the season is equal to
            // the previous one, after the season list was replaced
            Season = null;
            Season = choices.Seasons.FirstOrDefault(season => season.Id == choices.CurrentSeasonId) ?? choices.Seasons.FirstOrDefault();
        }
        finally
        {
            _loading = false;
        }
        ShowSeason();
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="Team"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // a team only for checking the input; its constructor values are valid placeholders
        var probe = new Team("-", new Club("-"));
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        ClubError = Club is null ? ValidationError.TeamClubRequired.ToLocalizable() : null;
        return new[] { NameError, ClubError }.OfType<ILocalizable>().ToList();
    }

    /// <summary>
    /// a new team of <paramref name="club"/> with the input; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <param name="club">the chosen <see cref="Club"/></param>
    /// <param name="getLeague">loads a league by its id</param>
    /// <param name="getPlayer">loads a player by its id</param>
    public Team CreateTeam(Club club, Func<Guid, League> getLeague, Func<Guid, Player> getPlayer)
    {
        var team = new Team(Name!, club);
        ApplyTo(team, getLeague, getPlayer);
        return team;
    }

    /// <summary>
    /// copies the input into <paramref name="team"/>: name, added and removed registrations and playing rights;
    /// <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <param name="getLeague">loads a league by its id</param>
    /// <param name="getPlayer">loads a player by its id</param>
    public void ApplyTo(Team team, Func<Guid, League> getLeague, Func<Guid, Player> getPlayer)
    {
        ArgumentNullException.ThrowIfNull(team);
        ArgumentNullException.ThrowIfNull(getLeague);
        ArgumentNullException.ThrowIfNull(getPlayer);

        team.Name = Name!;

        var rows = _registrations.ToDictionary(row => row.League.Id);
        foreach (var removed in team.Registrations.Where(registration => !rows.ContainsKey(registration.League.Id)).ToList())
        {
            team.RemoveRegistration(removed);
        }

        foreach (var row in _registrations)
        {
            var league = getLeague(row.League.Id);
            var registration = team.GetRegistration(league) ?? team.Register(league);
            var playerIds = row.PlayingRights.Select(right => right.Player.Id).ToHashSet();
            foreach (var revoked in registration.PlayingRights.Where(right => !playerIds.Contains(right.Player.Id)).ToList())
            {
                registration.RevokePlayingRight(revoked.Player);
            }
            var granted = registration.PlayingRights.Select(right => right.Player.Id).ToHashSet();
            foreach (var playerId in playerIds.Where(id => !granted.Contains(id)))
            {
                registration.GrantPlayingRight(getPlayer(playerId));
            }
        }
    }

    /// <summary>
    /// marks the current input as saved
    /// </summary>
    public void AcceptChanges()
    {
        IsNew = false;
        _loaded = CurrentValues();
    }

    partial void OnNameChanged(string? value) => NameError = null;

    partial void OnClubChanged(EntityChoice? value)
    {
        ClubError = null;
        foreach (var registration in _registrations)
        {
            registration.RefreshGuests();
        }
    }

    partial void OnSeasonChanged(EntityChoice? value)
    {
        OnPropertyChanged(nameof(NoRegistrationText));
        if (!_loading)
        {
            ShowSeason();
        }
    }

    private bool CanRegister() => SelectedLeague is not null;

    [RelayCommand(CanExecute = nameof(CanRegister))]
    private void Register()
    {
        _registrations.Add(CreateRegistration(SelectedLeague!, []));
        ShowSeason();
    }

    /// <summary>
    /// removes the registration; asks first if players have a playing right in it
    /// </summary>
    [RelayCommand]
    private async Task RemoveRegistrationAsync(TeamRegistrationViewModel registration)
    {
        if (registration.HasPlayingRights)
        {
            var remove = new MessageBoxButton(new Localized("TeamForm.RemoveRegistration")) { IsDestructive = true };
            var cancel = new MessageBoxButton(new Localized("Common.Cancel")) { IsDefault = true, IsCancel = true };
            var question = new LocalizedPlural("TeamForm.RemoveRegistrationQuestion", registration.PlayingRights.Count, registration.League.Name);
            if (await _dialogs.ShowAsync(new MessageBoxViewModel(MessageBoxKind.Question, RemoveRegistrationTitle, question, [remove, cancel])) != remove)
            {
                return;
            }
        }

        _registrations.Remove(registration);
        ShowSeason();
    }

    /// <summary>
    /// opens the selection of the league of the next season for *Take over* (Q74); preselected is the league
    /// with the same name, otherwise the first one
    /// </summary>
    [RelayCommand]
    private void StartTakeOver(TeamRegistrationViewModel registration)
    {
        if (registration.NextSeason is not { } nextSeason)
        {
            return;
        }

        var registered = _registrations.Select(row => row.League.Id).ToHashSet();
        var leagues = _choices.Leagues.Where(league => league.SeasonId == nextSeason.Id && !registered.Contains(league.Id)).ToList();
        registration.TakeOverLeagues = leagues;
        registration.TakeOverLeague = leagues.FirstOrDefault(league => string.Equals(league.Name, registration.League.Name, StringComparison.CurrentCultureIgnoreCase))
            ?? leagues.FirstOrDefault();
        registration.IsTakingOver = true;
    }

    /// <summary>
    /// registers the team in the chosen league of the next season with the same eligible players and shows
    /// that season
    /// </summary>
    [RelayCommand]
    private void TakeOver(TeamRegistrationViewModel registration)
    {
        if (registration.TakeOverLeague is not { } league || registration.NextSeason is not { } nextSeason)
        {
            return;
        }

        _registrations.Add(CreateRegistration(league, registration.PlayingRights.Select(right => right.Player.Id)));
        registration.IsTakingOver = false;
        if (Season?.Id == nextSeason.Id)
        {
            ShowSeason();
        }
        else
        {
            Season = Seasons.First(season => season.Id == nextSeason.Id);
        }
    }

    private TeamRegistrationViewModel CreateRegistration(LeagueInfo league, IEnumerable<Guid> playerIds) =>
        new(league, _choices.Players, player => Club is { } club && player.ClubId != club.Id, playerIds);

    /// <summary>
    /// fills <see cref="SeasonRegistrations"/> and <see cref="AvailableLeagues"/> for the selected season
    /// </summary>
    private void ShowSeason()
    {
        var seasonId = Season?.Id;
        // the seasons are sorted the newest first: the next season is the one before
        var seasonIndex = Seasons.ToList().FindIndex(season => season.Id == seasonId);
        var nextSeason = seasonIndex > 0 ? Seasons[seasonIndex - 1] : null;
        SeasonRegistrations.Clear();
        foreach (var registration in _registrations.Where(row => row.League.SeasonId == seasonId).OrderBy(row => row.League.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            registration.NextSeason = nextSeason;
            registration.IsTakingOver = false;
            SeasonRegistrations.Add(registration);
        }
        OnPropertyChanged(nameof(HasSeasonRegistrations));

        var registered = _registrations.Select(row => row.League.Id).ToHashSet();
        AvailableLeagues = [.. _choices.Leagues.Where(league => league.SeasonId == seasonId && !registered.Contains(league.Id))];
        SelectedLeague = AvailableLeagues.FirstOrDefault();
    }

    /// <summary>
    /// the name is compared trimmed, as the entity stores it; the registrations as league and player ids
    /// </summary>
    private FormValues CurrentValues() => new(
        string.IsNullOrWhiteSpace(Name) ? null : Name.Trim(),
        Club?.Id,
        string.Join("|", _registrations.Select(row => row.Snapshot).Order()));

    private sealed record FormValues(string? Name, Guid? ClubId, string Registrations);
}
