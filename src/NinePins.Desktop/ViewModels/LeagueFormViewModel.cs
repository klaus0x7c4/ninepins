using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NinePins.Contracts;
using NinePins.Contracts.GameSystems;
using NinePins.Contracts.MatchReports;
using NinePins.Contracts.Validation;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// form of a league: name, season, association, category, default match type (Q86), game system with the
/// players per team, the allowed substitutions (Q108) and whether all club players are eligible (Q82), and the registered teams (Q73; their playing rights are edited at the
/// team). The season is chosen for a new league only, it cannot be
/// changed afterwards. The input is checked by the rules of <see cref="League"/> itself (ADR-0011).
/// </summary>
public sealed partial class LeagueFormViewModel : ViewModelBase, IMasterDataForm
{
    private static readonly ILocalizable NewTitle = new Localized("LeagueForm.New");
    private static readonly ILocalizable NewSubtitle = new Localized("MasterDataView.NewEntryHint");
    private static readonly ILocalizable RemoveTeamTitle = new Localized("TeamForm.RemoveRegistrationTitle");

    // defaults of a new league
    private const int DefaultPlayersPerTeam = 6;

    private readonly IDialogService _dialogs;
    private FormValues? _loaded;
    private IReadOnlyList<LeagueTeamInfo> _teams = [];
    private HashSet<Guid> _loadedTeamIds = [];

    public LeagueFormViewModel(IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(dialogs);

        _dialogs = dialogs;
    }

    public static int MaxNameLength => League.MaxNameLength;

    public static IReadOnlyList<Choice<LeagueCategory>> Categories => Choice<LeagueCategory>.Values;

    public static IReadOnlyList<Choice<GameSystem>> GameSystems => Choice<GameSystem>.Values;

    public static IReadOnlyList<Choice<MatchKind>> MatchTypes => Choice<MatchKind>.Values;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading))]
    public partial string? Name { get; set; }

    /// <summary>
    /// the seasons to choose from, the newest first
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<EntityChoice> Seasons { get; private set; } = [];

    /// <summary>
    /// null only if there is no season yet
    /// </summary>
    [ObservableProperty]
    public partial EntityChoice? Season { get; set; }

    /// <summary>
    /// the associations to choose from, sorted by name
    /// </summary>
    [ObservableProperty]
    public partial IReadOnlyList<EntityChoice> Associations { get; private set; } = [];

    /// <summary>
    /// null only if there is no association yet
    /// </summary>
    [ObservableProperty]
    public partial EntityChoice? Association { get; set; }

    [ObservableProperty]
    public partial Choice<LeagueCategory> Category { get; set; } = Choice<LeagueCategory>.For(LeagueCategory.Men);

    /// <summary>
    /// default match type of a new report of the league (Q86)
    /// </summary>
    [ObservableProperty]
    public partial Choice<MatchKind> MatchType { get; set; } = Choice<MatchKind>.For(MatchKind.LeagueMatch);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayersPerTeamChoices), nameof(CanHaveSuddenVictory))]
    public partial Choice<GameSystem> GameSystem { get; set; } = Choice<GameSystem>.For(Contracts.GameSystem.Throws120);

    [ObservableProperty]
    public partial int PlayersPerTeam { get; set; } = DefaultPlayersPerTeam;

    /// <summary>
    /// allowed substitutions per team, only for the warning (Q108); reset to the default when the players change
    /// </summary>
    [ObservableProperty]
    public partial int MaxSubstitutionsPerTeam { get; set; } = League.DefaultMaxSubstitutionsPerTeam(DefaultPlayersPerTeam);

    [ObservableProperty]
    public partial bool AllClubPlayersEligible { get; set; }

    /// <summary>
    /// a draw is decided by a Sudden Victory, e.g. in a cup (Q115); only with a game system that has one
    /// </summary>
    [ObservableProperty]
    public partial bool SuddenVictory { get; set; }

    /// <summary>
    /// the chosen game system has a Sudden Victory (120 throws)
    /// </summary>
    public bool CanHaveSuddenVictory => GameSystemRules.For(GameSystem.RequiredValue).HasSuddenVictory;

    /// <summary>
    /// the teams registered in the league, sorted by name; changes are stored with the league
    /// </summary>
    public ObservableCollection<RegisteredTeamRow> RegisteredTeams { get; } = [];

    public bool HasRegisteredTeams => RegisteredTeams.Count > 0;

    /// <summary>
    /// the teams that can be registered: not archived and not registered yet, sorted by name
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvailableTeams))]
    public partial IReadOnlyList<LeagueTeamInfo> AvailableTeams { get; private set; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterTeamCommand))]
    public partial LeagueTeamInfo? SelectedTeam { get; set; }

    public bool HasAvailableTeams => AvailableTeams.Count > 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Heading), nameof(SubHeading))]
    public partial bool IsNew { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? NameError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? SeasonError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? AssociationError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? PlayersPerTeamError { get; private set; }

    [ObservableProperty]
    public partial ILocalizable? MaxSubstitutionsPerTeamError { get; private set; }

    /// <summary>
    /// the numbers of players the chosen game system allows, e.g. only 6 with 200 throws
    /// </summary>
    public IReadOnlyList<int> PlayersPerTeamChoices => GameSystemRules.For(GameSystem.RequiredValue).SupportedPlayersPerTeam;

    /// <summary>
    /// 0 to the players per team
    /// </summary>
    public IReadOnlyList<int> SubstitutionChoices => [.. Enumerable.Range(0, PlayersPerTeam + 1)];

    /// <summary>
    /// header of the form: the name, "New league" while none is entered
    /// </summary>
    public ILocalizable Heading => string.IsNullOrWhiteSpace(Name) ? NewTitle : new NotLocalized(Name.Trim());

    /// <summary>
    /// below the header: the hint that a new entry is saved when it is left
    /// </summary>
    public ILocalizable? SubHeading => IsNew ? NewSubtitle : null;

    public bool HasChanges => CurrentValues() != _loaded;

    /// <summary>
    /// shows <paramref name="league"/>
    /// </summary>
    /// <param name="associations">the associations to choose from</param>
    /// <param name="teams">every team, including the archived ones</param>
    /// <param name="registeredTeams">the teams registered in <paramref name="league"/></param>
    public void Load(League league, IReadOnlyList<EntityChoice> associations, IReadOnlyList<LeagueTeamInfo> teams,
        IReadOnlyList<RegisteredTeamRow> registeredTeams)
    {
        ArgumentNullException.ThrowIfNull(league);
        ArgumentNullException.ThrowIfNull(associations);
        ArgumentNullException.ThrowIfNull(teams);
        ArgumentNullException.ThrowIfNull(registeredTeams);

        _teams = teams;
        ShowRegisteredTeams(registeredTeams);

        Name = league.Name;
        Seasons = [new EntityChoice(league.Season.Id, league.Season.Name)];
        Season = Seasons[0];
        Associations = associations;
        Association = associations.FirstOrDefault(choice => choice.Id == league.Association.Id);
        Category = Choice<LeagueCategory>.For(league.Category);
        MatchType = Choice<MatchKind>.For(league.MatchType);
        GameSystem = Choice<GameSystem>.For(league.GameSystem);
        PlayersPerTeam = league.PlayersPerTeam;
        MaxSubstitutionsPerTeam = league.MaxSubstitutionsPerTeam;
        AllClubPlayersEligible = league.AllClubPlayersEligible;
        SuddenVictory = league.SuddenVictory;
        IsNew = false;
        ClearErrors();
        _loadedTeamIds = RegisteredTeams.Select(row => row.Team.Id).ToHashSet();
        _loaded = CurrentValues();
    }

    /// <summary>
    /// shows a new league with defaults: <paramref name="season"/>, the first association, men, league match,
    /// 120 throws with 6 players; it counts as unchanged until something is entered (an untouched new entry is not saved)
    /// </summary>
    /// <param name="seasons">the seasons to choose from</param>
    /// <param name="season">the preselected season; null if there is no season</param>
    /// <param name="associations">the associations to choose from</param>
    /// <param name="teams">every team, including the archived ones</param>
    public void LoadNew(IReadOnlyList<EntityChoice> seasons, EntityChoice? season, IReadOnlyList<EntityChoice> associations,
        IReadOnlyList<LeagueTeamInfo> teams)
    {
        ArgumentNullException.ThrowIfNull(seasons);
        ArgumentNullException.ThrowIfNull(associations);
        ArgumentNullException.ThrowIfNull(teams);

        _teams = teams;
        ShowRegisteredTeams([]);

        Name = null;
        Seasons = seasons;
        Season = season;
        Associations = associations;
        Association = associations.FirstOrDefault();
        Category = Choice<LeagueCategory>.For(LeagueCategory.Men);
        MatchType = Choice<MatchKind>.For(MatchKind.LeagueMatch);
        GameSystem = Choice<GameSystem>.For(Contracts.GameSystem.Throws120);
        PlayersPerTeam = DefaultPlayersPerTeam;
        MaxSubstitutionsPerTeam = League.DefaultMaxSubstitutionsPerTeam(DefaultPlayersPerTeam);
        AllClubPlayersEligible = false;
        SuddenVictory = false;
        IsNew = true;
        ClearErrors();
        _loadedTeamIds = RegisteredTeams.Select(row => row.Team.Id).ToHashSet();
        _loaded = CurrentValues();
    }

    /// <summary>
    /// checks the input with the rules of <see cref="League"/> and shows the errors at the fields
    /// </summary>
    /// <returns>the errors in the order of the fields; empty if the input is valid</returns>
    public IReadOnlyList<ILocalizable> Validate()
    {
        // a league only for checking the input; its constructor values are valid placeholders
        var probe = new League(
            "-",
            Contracts.Season.CreateSportsYear(Contracts.Season.MinSportsYear),
            new Association("-"),
            LeagueCategory.Mixed,
            Contracts.GameSystem.Throws120,
            DefaultPlayersPerTeam);
        NameError = ValidationTexts.Check(() => probe.Name = Name!);
        SeasonError = Season is null ? ValidationError.LeagueSeasonRequired.ToLocalizable() : null;
        AssociationError = Association is null ? ValidationError.LeagueAssociationRequired.ToLocalizable() : null;
        PlayersPerTeamError = ValidationTexts.Check(() => probe.SetGameSystem(GameSystem.RequiredValue, PlayersPerTeam));
        // checked against the players per team of the probe, so only if they were valid
        MaxSubstitutionsPerTeamError = PlayersPerTeamError is null
            ? ValidationTexts.Check(() => probe.MaxSubstitutionsPerTeam = MaxSubstitutionsPerTeam)
            : null;

        return new[] { NameError, SeasonError, AssociationError, PlayersPerTeamError, MaxSubstitutionsPerTeamError }
            .OfType<ILocalizable>().ToList();
    }

    /// <summary>
    /// a new league with the input in <paramref name="season"/>; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <param name="season">the chosen <see cref="Season"/></param>
    /// <param name="association">the chosen <see cref="Association"/></param>
    public League CreateLeague(Season season, Association association)
    {
        return new League(Name!, season, association, Category.RequiredValue, GameSystem.RequiredValue, PlayersPerTeam)
        {
            AllClubPlayersEligible = AllClubPlayersEligible,
            MatchType = MatchType.RequiredValue,
            MaxSubstitutionsPerTeam = MaxSubstitutionsPerTeam,
            SuddenVictory = SuddenVictory,
        };
    }

    /// <summary>
    /// copies the input into <paramref name="league"/>; <see cref="Validate"/> must have succeeded
    /// </summary>
    /// <param name="association">the chosen <see cref="Association"/></param>
    public void ApplyTo(League league, Association association)
    {
        ArgumentNullException.ThrowIfNull(league);

        league.Name = Name!;
        league.Association = association;
        league.Category = Category.RequiredValue;
        league.MatchType = MatchType.RequiredValue;
        league.SetGameSystem(GameSystem.RequiredValue, PlayersPerTeam);
        league.MaxSubstitutionsPerTeam = MaxSubstitutionsPerTeam;
        league.AllClubPlayersEligible = AllClubPlayersEligible;
        league.SuddenVictory = SuddenVictory;
    }

    /// <summary>
    /// registers the added teams in <paramref name="league"/> and removes the registrations of the removed ones
    /// with their playing rights; the league must be stored or saved in the same session
    /// </summary>
    /// <param name="getTeam">loads a team by its id</param>
    public void ApplyRegistrations(League league, Func<Guid, Team> getTeam)
    {
        ArgumentNullException.ThrowIfNull(league);
        ArgumentNullException.ThrowIfNull(getTeam);

        var current = RegisteredTeams.Select(row => row.Team.Id).ToHashSet();
        var loaded = _loadedTeamIds;
        foreach (var removedId in loaded.Where(id => !current.Contains(id)))
        {
            var team = getTeam(removedId);
            if (team.GetRegistration(league) is { } registration)
            {
                team.RemoveRegistration(registration);
            }
        }
        foreach (var addedId in current.Where(id => !loaded.Contains(id)))
        {
            var team = getTeam(addedId);
            if (team.GetRegistration(league) is null)
            {
                team.Register(league);
            }
        }
    }

    /// <summary>
    /// marks the current input as saved
    /// </summary>
    public void AcceptChanges()
    {
        IsNew = false;
        _loadedTeamIds = RegisteredTeams.Select(row => row.Team.Id).ToHashSet();
        _loaded = CurrentValues();
    }

    partial void OnNameChanged(string? value) => NameError = null;

    partial void OnSeasonChanged(EntityChoice? value) => SeasonError = null;

    partial void OnAssociationChanged(EntityChoice? value) => AssociationError = null;

    partial void OnPlayersPerTeamChanged(int value)
    {
        PlayersPerTeamError = null;
        // choices first, then the selection: a ComboBox may clear its selection when its items are replaced
        OnPropertyChanged(nameof(SubstitutionChoices));
        MaxSubstitutionsPerTeam = League.DefaultMaxSubstitutionsPerTeam(value);
        OnPropertyChanged(nameof(MaxSubstitutionsPerTeam));
    }

    partial void OnMaxSubstitutionsPerTeamChanged(int value) => MaxSubstitutionsPerTeamError = null;

    partial void OnGameSystemChanging(Choice<GameSystem> value)
    {
        // keep the number of players if the new game system allows it, e.g. 4 from 120 to 100 throws;
        // set before the choices change, so the selection of the list stays valid
        var supported = GameSystemRules.For(value.RequiredValue).SupportedPlayersPerTeam;
        if (!supported.Contains(PlayersPerTeam))
        {
            PlayersPerTeam = supported[^1];
        }
        if (!GameSystemRules.For(value.RequiredValue).HasSuddenVictory)
        {
            SuddenVictory = false;
        }
    }

    private bool CanRegisterTeam() => SelectedTeam is not null;

    [RelayCommand(CanExecute = nameof(CanRegisterTeam))]
    private void RegisterTeam()
    {
        RegisteredTeams.Add(new RegisteredTeamRow(SelectedTeam!, 0));
        ShowRegisteredTeams(RegisteredTeams.ToList());
    }

    /// <summary>
    /// removes the registration of the team; asks first if players have a playing right in it
    /// </summary>
    [RelayCommand]
    private async Task RemoveTeamAsync(RegisteredTeamRow row)
    {
        if (row.PlayingRightCount > 0)
        {
            var remove = new MessageBoxButton(new Localized("TeamForm.RemoveRegistration")) { IsDestructive = true };
            var cancel = new MessageBoxButton(new Localized("Common.Cancel")) { IsDefault = true, IsCancel = true };
            var question = new LocalizedPlural("LeagueForm.RemoveTeamQuestion", row.PlayingRightCount, row.Team.Name);
            if (await _dialogs.ShowAsync(new MessageBoxViewModel(MessageBoxKind.Question, RemoveTeamTitle, question, [remove, cancel])) != remove)
            {
                return;
            }
        }

        RegisteredTeams.Remove(row);
        ShowRegisteredTeams(RegisteredTeams.ToList());
    }

    /// <summary>
    /// shows <paramref name="rows"/> sorted by name and offers the other active teams for a registration
    /// </summary>
    private void ShowRegisteredTeams(IReadOnlyList<RegisteredTeamRow> rows)
    {
        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        var sorted = rows.OrderBy(row => row.Team.Name, byName).ThenBy(row => row.Team.ClubName, byName).ToList();
        RegisteredTeams.Clear();
        foreach (var row in sorted)
        {
            RegisteredTeams.Add(row);
        }

        var registered = sorted.Select(row => row.Team.Id).ToHashSet();
        AvailableTeams = _teams
            .Where(team => !team.IsArchived && !registered.Contains(team.Id))
            .OrderBy(team => team.Name, byName)
            .ThenBy(team => team.ClubName, byName)
            .ToList();
        SelectedTeam = null;
        OnPropertyChanged(nameof(HasRegisteredTeams));
    }

    private void ClearErrors()
    {
        NameError = null;
        SeasonError = null;
        AssociationError = null;
        PlayersPerTeamError = null;
        MaxSubstitutionsPerTeamError = null;
    }

    /// <summary>
    /// the name is compared trimmed, as the entity stores it
    /// </summary>
    private FormValues CurrentValues() => new(
        string.IsNullOrWhiteSpace(Name) ? null : Name.Trim(),
        Season?.Id,
        Association?.Id,
        Category.Value,
        MatchType.Value,
        GameSystem.Value,
        PlayersPerTeam,
        MaxSubstitutionsPerTeam,
        AllClubPlayersEligible,
        SuddenVictory,
        string.Join(",", RegisteredTeams.Select(row => row.Team.Id).Order()));

    private sealed record FormValues(
        string? Name,
        Guid? SeasonId,
        Guid? AssociationId,
        LeagueCategory? Category,
        MatchKind? MatchType,
        GameSystem? GameSystem,
        int PlayersPerTeam,
        int MaxSubstitutionsPerTeam,
        bool AllClubPlayersEligible,
        bool SuddenVictory,
        string TeamIds);
}
