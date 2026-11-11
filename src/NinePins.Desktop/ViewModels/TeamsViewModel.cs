using System.Globalization;
using NHibernate;
using NHibernate.Linq;
using NinePins.Contracts;
using NinePins.Contracts.MatchReports;
using NinePins.Desktop.I18n;
using NinePins.Desktop.Infrastructure;
using NinePins.NHib;

namespace NinePins.Desktop.ViewModels;

/// <summary>
/// master data category "Teams": name, club and the registrations per league with the playing rights; the
/// list shows the leagues of the current season. A team can be deleted as long as no match report belongs
/// to it; its registrations are deleted with it. A referenced team is archived instead (ADR-0015).
/// </summary>
public sealed class TeamsViewModel : MasterDataCategoryViewModel
{
    private const string SubtitleSeparator = " · ";
    private const string LeagueSeparator = ", ";

    private static readonly ILocalizable SearchPlaceholderText = new Localized("TeamForm.Search");

    private readonly TeamFormViewModel _form;
    private readonly ILocalizer _localizer;
    private readonly TimeProvider _time;

    public TeamsViewModel(Database database, IDialogService dialogs, ILocalizer localizer, TimeProvider time)
        : base(database, dialogs, time)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(time);

        _form = new TeamFormViewModel(dialogs);
        _localizer = localizer;
        _time = time;
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        var season = FindCurrentSeason(session);
        // NHibernate evaluates captured values in advance, a null check in the query would not protect season.Id;
        // without a season no registration matches
        var seasonId = season?.Id;
        var leaguesByTeam = session.Query<TeamRegistration>()
            .Where(registration => registration.League.Season.Id == seasonId)
            .Select(registration => new { TeamId = registration.Team.Id, LeagueName = registration.League.Name })
            .ToList()
            .ToLookup(registration => registration.TeamId, registration => registration.LeagueName);
        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);

        return session.Query<Team>()
            .Select(team => new { team.Id, team.Name, ClubName = team.Club.Name, team.ArchivedAt })
            .ToList()
            .Select(team => new MasterDataListItem(
                team.Id,
                team.Name,
                Subtitle(team.ClubName, leaguesByTeam[team.Id].Order(byName).ToList(), season),
                team.ArchivedAt is not null));
    }

    protected override void LoadForm(ISession session, Guid? id)
    {
        var team = id is { } existing ? session.Get<Team>(existing) : null;
        var choices = LoadChoices(session, team?.Club.Id);
        if (team is not null)
        {
            _form.Load(team, choices);
        }
        else
        {
            // several teams of one club are usually entered one after the other
            _form.Load(null, choices, _form.Club?.Id);
        }
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges() => _form.AcceptChanges();

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        Team team;
        if (id is { } existing)
        {
            team = session.Get<Team>(existing);
            _form.ApplyTo(team, leagueId => session.Get<League>(leagueId), playerId => session.Get<Player>(playerId));
        }
        else
        {
            team = _form.CreateTeam(session.Get<Club>(_form.Club!.Id), leagueId => session.Get<League>(leagueId), playerId => session.Get<Player>(playerId));
            session.Save(team);
        }

        return team.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id)
    {
        var reports = session.Query<MatchTeam>().Count(matchTeam => matchTeam.Team.Id == id);
        return reports == 0 ? null : new LocalizedPlural("TeamForm.UsedByReports", reports);
    }

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("TeamForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        // the registrations with their playing rights are deleted with the team (cascade)
        session.Delete(session.Get<Team>(id));
    }

    protected override IArchivable LoadArchivable(ISession session, Guid id) => session.Get<Team>(id);

    /// <returns>the club and the leagues of the current season, e.g. "KSV Musterstadt · Landesklasse, TKV-Pokal"</returns>
    private string Subtitle(string clubName, IReadOnlyList<string> leagueNames, Season? season)
    {
        if (season is null)
        {
            return clubName;
        }

        var leagues = leagueNames.Count > 0
            ? string.Join(LeagueSeparator, leagueNames)
            : new Localized("TeamForm.NotRegisteredShort", season.Name).Get(_localizer);
        return $"{clubName}{SubtitleSeparator}{leagues}";
    }

    /// <returns>see <see cref="Season.FindCurrent"/></returns>
    private Season? FindCurrentSeason(ISession session) =>
        Season.FindCurrent(session.Query<Season>().ToList(), _time.GetLocalToday());

    /// <param name="clubId">the club of the shown team, offered even if it is archived</param>
    private TeamFormChoices LoadChoices(ISession session, Guid? clubId)
    {
        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        var clubs = ClubChoices.Load(session, clubId);
        var seasons = session.Query<Season>()
            .OrderByDescending(season => season.StartDate)
            .Select(season => new { season.Id, season.Name })
            .ToList()
            .Select(season => new EntityChoice(season.Id, season.Name))
            .ToList();
        var leagues = session.Query<League>()
            .Select(league => new
            {
                league.Id,
                SeasonId = league.Season.Id,
                league.Name,
                league.GameSystem,
                league.PlayersPerTeam,
                league.AllClubPlayersEligible,
            })
            .ToList()
            .OrderBy(league => league.Name, byName)
            .Select(league => new LeagueInfo(league.Id, league.SeasonId, league.Name, league.GameSystem, league.PlayersPerTeam, league.AllClubPlayersEligible))
            .ToList();
        var players = session.Query<Player>()
            .Select(player => new { player.Id, player.FirstName, player.LastName, ClubId = player.Club.Id, ClubName = player.Club.Name, player.PassNumber, player.ArchivedAt })
            .ToList()
            .Select(player => new PlayerInfo(player.Id, $"{player.LastName}, {player.FirstName}", player.ClubId, player.ClubName, player.PassNumber,
                player.ArchivedAt is not null))
            .OrderBy(player => player.Name, byName)
            .ToList();

        return new TeamFormChoices(clubs, seasons, FindCurrentSeason(session)?.Id, leagues, players);
    }
}
