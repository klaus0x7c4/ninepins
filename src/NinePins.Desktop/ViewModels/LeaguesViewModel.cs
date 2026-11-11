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
/// master data category "Leagues", including cups and friendly matches (Q82): the leagues of the newest
/// season first, each with season, association, game system and players per team. A league can be
/// deleted as long as no team is registered in it and no match report belongs to it. The registered teams are
/// maintained at the league as well (Q73).
/// </summary>
public sealed class LeaguesViewModel : MasterDataCategoryViewModel
{
    private const string SubtitleSeparator = " · ";

    private static readonly ILocalizable SearchPlaceholderText = new Localized("LeagueForm.Search");

    private readonly LeagueFormViewModel _form;
    private readonly ILocalizer _localizer;
    private readonly TimeProvider _time;

    public LeaguesViewModel(Database database, IDialogService dialogs, ILocalizer localizer, TimeProvider time)
        : base(database, dialogs)
    {
        ArgumentNullException.ThrowIfNull(localizer);
        ArgumentNullException.ThrowIfNull(time);

        _form = new LeagueFormViewModel(dialogs);
        _localizer = localizer;
        _time = time;
    }

    public override ILocalizable SearchPlaceholder => SearchPlaceholderText;

    public override ViewModelBase Form => _form;

    protected override bool FormHasChanges => _form.HasChanges;

    protected override IEnumerable<MasterDataListItem> QueryItems(ISession session)
    {
        // the subtitle is searched as well, so it is a text in the current language
        var leagues = session.Query<League>()
            .Select(league => new
            {
                league.Id,
                league.Name,
                SeasonName = league.Season.Name,
                SeasonStart = league.Season.StartDate,
                AssociationName = league.Association.Name,
                AssociationAbbreviation = league.Association.Abbreviation,
                league.GameSystem,
                league.PlayersPerTeam,
            })
            .ToList();
        var byName = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        return leagues
            .OrderByDescending(league => league.SeasonStart)
            .ThenBy(league => league.Name, byName)
            .Select(league => new MasterDataListItem(
                league.Id,
                league.Name,
                new LocalizedJoin(SubtitleSeparator,
                [
                    new NotLocalized(league.SeasonName),
                    new NotLocalized(league.AssociationAbbreviation ?? league.AssociationName),
                    new Localized($"{nameof(GameSystem)}.{league.GameSystem}"),
                    new LocalizedPlural("LeagueForm.PlayersPerTeamCount", league.PlayersPerTeam),
                ]).Get(_localizer)));
    }

    /// <summary>
    /// by season, the newest first, then by name, as sorted by <see cref="QueryItems"/>
    /// </summary>
    protected override IEnumerable<MasterDataListItem> Sort(IEnumerable<MasterDataListItem> items) => items;

    protected override void LoadForm(ISession session, Guid? id)
    {
        var associations = session.Query<Association>()
            .Select(association => new { association.Id, association.Name })
            .ToList()
            .OrderBy(association => association.Name, StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true))
            .Select(association => new EntityChoice(association.Id, association.Name))
            .ToList();
        var teams = session.Query<Team>()
            .Select(team => new { team.Id, team.Name, ClubName = team.Club.Name, team.ArchivedAt })
            .ToList()
            .Select(team => new LeagueTeamInfo(team.Id, team.Name, team.ClubName, team.ArchivedAt is not null))
            .ToList();
        if (id is { } existing)
        {
            _form.Load(session.Get<League>(existing), associations, teams, LoadRegisteredTeams(session, existing, teams));
            return;
        }

        var seasons = session.Query<Season>().OrderByDescending(season => season.StartDate).ToList();
        var preselected = Season.FindCurrent(seasons, _time.GetLocalToday());
        var choices = seasons.Select(season => new EntityChoice(season.Id, season.Name)).ToList();
        _form.LoadNew(choices, preselected is null ? null : choices.Single(choice => choice.Id == preselected.Id), associations, teams);
    }

    protected override IReadOnlyList<ILocalizable> ValidateForm() => _form.Validate();

    protected override void AcceptFormChanges() => _form.AcceptChanges();

    protected override Guid SaveForm(ISession session, Guid? id)
    {
        var association = session.Get<Association>(_form.Association!.Id);
        League league;
        if (id is { } existing)
        {
            league = session.Get<League>(existing);
            _form.ApplyTo(league, association);
            _form.ApplyRegistrations(league, teamId => session.Get<Team>(teamId));
        }
        else
        {
            league = _form.CreateLeague(session.Get<Season>(_form.Season!.Id), association);
            session.Save(league);
            _form.ApplyRegistrations(league, teamId => session.Get<Team>(teamId));
        }

        return league.Id;
    }

    protected override ILocalizable? GetDeleteBlocker(ISession session, Guid id)
    {
        var teams = session.Query<TeamRegistration>().Count(registration => registration.League.Id == id);
        var reports = session.Query<MatchReport>().Count(report => report.League.Id == id);
        if (teams == 0 && reports == 0)
        {
            return null;
        }

        var lines = new LocalizedLines();
        if (teams > 0)
        {
            lines.Add(new LocalizedPlural("LeagueForm.UsedByTeams", teams));
        }
        if (reports > 0)
        {
            lines.Add(new LocalizedPlural("LeagueForm.UsedByReports", reports));
        }
        lines.Add("LeagueForm.CannotDeleteHint");
        return lines;
    }

    protected override ILocalizable GetDeleteQuestion(MasterDataListItem item) =>
        new Localized("LeagueForm.DeleteQuestion", item.Title);

    protected override void Delete(ISession session, Guid id)
    {
        session.Delete(session.Get<League>(id));
    }

    private static List<RegisteredTeamRow> LoadRegisteredTeams(ISession session, Guid leagueId, IReadOnlyList<LeagueTeamInfo> teams)
    {
        var byId = teams.ToDictionary(team => team.Id);
        return session.Query<TeamRegistration>()
            .Where(registration => registration.League.Id == leagueId)
            .Select(registration => new { TeamId = registration.Team.Id, PlayingRights = registration.PlayingRights.Count() })
            .ToList()
            .Select(registration => new RegisteredTeamRow(byId[registration.TeamId], registration.PlayingRights))
            .ToList();
    }
}
